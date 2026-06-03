using UnityEngine;
using UnityEngine.AI; // ← NavMesh namespace!

public class Nurse : MonoBehaviour
{
    // ===== NURSE STATES =====
    public enum NurseState
    {
        Idle,
        Responding,
        Treating,
        Returning
    }

    // ===== PUBLIC VARIABLES =====
    public NurseState currentState =
        NurseState.Idle;
    public int nurseID = 0;
    public float moveSpeed = 5.0f;
    public bool isBackup = false;

    // ===== PRIVATE VARIABLES =====
    private Vector3 idlePosition;
    private GameObject targetPatient;
    private float stateTimer = 0f;
    private Renderer nurseRenderer;

    // ===== NAVMESH AGENT =====
    // This replaces MoveTowards!
    private NavMeshAgent agent;

    // ===== START =====
    void Start()
    {
        nurseRenderer = GetComponent<Renderer>();

        // Remember idle position
        idlePosition = transform.position;

        // Get or add NavMeshAgent component
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = gameObject
                .AddComponent<NavMeshAgent>();
        }

        // Configure NavMeshAgent
        agent.speed = moveSpeed;
        agent.radius = 0.3f;
        agent.height = 1.8f;
        agent.stoppingDistance = 1.0f;

        UpdateColor();

        Debug.Log("Nurse-" + nurseID
            + " on duty with NavMesh!");
    }

    // ===== UPDATE =====
    void Update()
    {
        stateTimer += Time.deltaTime;
        HandleStateLogic();
    }

    // ===== STATE MACHINE =====
    void HandleStateLogic()
    {
        switch (currentState)
        {
            // IDLE — stay at station
            case NurseState.Idle:
                // Move to idle position
                // using NavMesh!
                if (agent != null &&
                    agent.isOnNavMesh)
                {
                    float dist =
                        Vector3.Distance(
                            transform.position,
                            idlePosition);

                    if (dist > 0.5f)
                    {
                        agent.SetDestination(
                            idlePosition);
                    }
                    else
                    {
                        agent.ResetPath();
                    }
                }
                break;

            // RESPONDING — go to patient
            case NurseState.Responding:
                if (targetPatient != null)
                {
                    // Update destination every frame
                    if (agent != null &&
                        agent.isOnNavMesh)
                    {
                        agent.SetDestination(
                            targetPatient
                            .transform.position);
                    }

                    // Check if close enough
                    float dist =
                        Vector3.Distance(
                            transform.position,
                            targetPatient
                            .transform.position);

                    if (dist < 1.5f)
                    {
                        ChangeState(
                            NurseState.Treating);
                    }
                }
                else
                {
                    ChangeState(NurseState.Returning);
                }
                break;

            // TREATING — help patient
            case NurseState.Treating:
                // Stop moving while treating
                if (agent != null &&
                    agent.isOnNavMesh)
                {
                    agent.ResetPath();
                }

                if (targetPatient != null)
                {
                    // Face the patient
                    Vector3 dir =
                        targetPatient.transform
                        .position - transform.position;
                    if (dir != Vector3.zero)
                    {
                        transform.rotation =
                            Quaternion.LookRotation(dir);
                    }

                    // Treat for 3 seconds
                    if (stateTimer > 3f)
                    {
                        Patient ps = targetPatient
                            .GetComponent<Patient>();
                        if (ps != null)
                        {
                            ps.hasAlert = false;
                            Debug.Log("Nurse-"
                                + nurseID
                                + " treated Patient-"
                                + ps.patientID);
                        }
                        // After: ps.hasAlert = false;
                        // ADD:
                        if (PerformanceManager.Instance != null)
                            PerformanceManager.Instance
                                .RecordAlertResolved();
                        targetPatient = null;
                        ChangeState(
                            NurseState.Returning);
                    }
                }
                else
                {
                    ChangeState(NurseState.Returning);
                }
                break;

            // RETURNING — go back to idle
            case NurseState.Returning:
                if (agent != null &&
                    agent.isOnNavMesh)
                {
                    agent.SetDestination(
                        idlePosition);
                }

                float returnDist =
                    Vector3.Distance(
                        transform.position,
                        idlePosition);

                if (returnDist < 0.8f)
                {
                    if (agent != null)
                        agent.ResetPath();
                    ChangeState(NurseState.Idle);
                }
                break;
        }
    }

    // ===== RESPOND TO ALERT =====
    public void RespondToAlert(
        GameObject patient)
    {
        targetPatient = patient;
        ChangeState(NurseState.Responding);

        Debug.Log("Nurse-" + nurseID
            + " NavMesh responding to alert!");
    }

    // ===== IS IDLE? =====
    public bool IsIdle()
    {
        return currentState == NurseState.Idle;
    }

    // ===== CHANGE STATE =====
    public void ChangeState(NurseState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        UpdateColor();

        Debug.Log("Nurse-" + nurseID
            + " → " + newState);
    }

    // ===== UPDATE COLOR =====
    void UpdateColor()
    {
        if (nurseRenderer == null) return;

        switch (currentState)
        {
            case NurseState.Idle:
                // White = standard, Magenta = backup
                nurseRenderer.material.color =
                    isBackup ?
                    new Color(1f, 0f, 1f) :
                    Color.white;
                break;

            case NurseState.Responding:
                // Orange = rushing to patient!
                nurseRenderer.material.color =
                    new Color(1f, 0.5f, 0f);
                break;

            case NurseState.Treating:
                // Green = treating
                nurseRenderer.material.color =
                    new Color(0.2f, 1f, 0.2f);
                break;

            case NurseState.Returning:
                // Light blue = returning
                nurseRenderer.material.color =
                    new Color(0.5f, 0.8f, 1f);
                break;
        }
    }
}