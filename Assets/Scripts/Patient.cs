using UnityEngine;

public class Patient : MonoBehaviour
{
    // ===== STATES =====
    public enum PatientState
    {
        Inactive,
        Triage,
        Waiting,
        Admitted,
        Discharging
    }

    // ===== PUBLIC VARIABLES =====
    public PatientState currentState =
        PatientState.Triage;
    public int patientID = 0;
    public bool isMinor = false;
    public bool hasAlert = false;
    public bool hasBed = false;
    public int assignedBedIndex = -1;
    public float moveSpeed = 4.0f;

    // ===== FAST TRACK =====
    // Like MATLAB's isMinor fast-track!
    private float fastTrackTimer = 0f;
    private float fastTrackTime = 30f;
    private bool fastTrackActive = false;

    // ===== PRIVATE VARIABLES =====
    private Vector3 targetPosition;
    private bool isMoving = false;
    private float stateTimer = 0f;
    private float entryTime = 0f;

    // Zone positions
    private Vector3 triagePos =
        new Vector3(-15f, 1f, 10f);
    private Vector3 waitingPos =
        new Vector3(-15f, 1f, -2f);
    private Vector3 bedPosition =
        new Vector3(2f, 1f, 10f);
    private Vector3 dischargePos =
        new Vector3(10f, 1f, -8f);

    // References
    private PatientManager patientManager;
    private Renderer patientRenderer;

    // ===== START =====
    void Start()
    {
        patientRenderer = GetComponent<Renderer>();
        targetPosition = triagePos;
        entryTime = Time.time;

        patientManager =
            FindFirstObjectByType<PatientManager>();

        UpdateColor();

        if (DataLogger.Instance != null)
        {
            DataLogger.Instance.LogEvent(
                "REGISTERED",
                "Patient-" + patientID,
                "Zone_A",
                "Patient entered hospital",
                "IsMinor:" + isMinor);
        }

        Debug.Log("Patient-" + patientID
            + " START | Minor=" + isMinor);
    }

    // ===== UPDATE =====
    void Update()
    {
        MoveToTarget();
        stateTimer += Time.deltaTime;
        HandleStateLogic();

        // Fast track logic for minors!
        if (isMinor &&
            currentState == PatientState.Waiting)
        {
            HandleFastTrack();
        }
    }

    // ===== FAST TRACK LOGIC =====
    // Like MATLAB's minor fast-track!
    void HandleFastTrack()
    {
        // Find nearest nurse distance
        NurseManager nm =
            FindFirstObjectByType<NurseManager>();

        if (nm == null) return;

        float nearestDist = nm
            .GetNearestNurseDistance(
                transform.position);

        // Nurse is close!
        if (nearestDist < 2.0f)
        {
            fastTrackActive = true;
            fastTrackTimer += Time.deltaTime;

            // Show fast-track color
            // Like MATLAB's [0.5 1 0.5] color
            if (patientRenderer != null)
            {
                patientRenderer.material.color =
                    new Color(0.5f, 1f, 0.5f);
            }

            // Fast-track complete!
            if (fastTrackTimer >= fastTrackTime)
            {
                FastTrackDischarge();
            }
        }
        else
        {
            // Nurse moved away — pause timer
            fastTrackActive = false;
            UpdateColor(); // back to cyan
        }
    }

    // ===== FAST TRACK DISCHARGE =====
    void FastTrackDischarge()
    {
        // Calculate stay time
        float staySeconds =
            Time.time - entryTime;
        int mins = Mathf.FloorToInt(
            staySeconds / 60f);
        int secs = Mathf.FloorToInt(
            staySeconds % 60f);
        string stayStr = mins + "min "
            + secs + "sec";

        Debug.Log("Patient-" + patientID
            + " FAST-TRACK discharged! Stay:"
            + stayStr);

        // Log to CSV
        if (DataLogger.Instance != null)
        {
            DataLogger.Instance.LogEvent(
                "FAST_TRACK",
                "Patient-" + patientID,
                "Zone_B",
                "Minor fast-track discharged",
                "StayTime:" + stayStr);
        }

        // Log to management panel
        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "WARD",
                "Patient-" + patientID
                + " FAST-TRACK discharged! ("
                + stayStr + ")",
                "green");
        }

        // Tell PatientManager to count it
        if (patientManager != null)
        {
            patientManager.IncrementFastTrack();
        }

        Destroy(gameObject);
    }

    // ===== MOVEMENT =====
    void MoveToTarget()
    {
        float dist = Vector3.Distance(
            transform.position, targetPosition);

        if (dist > 0.2f)
        {
            transform.position =
                Vector3.MoveTowards(
                    transform.position,
                    targetPosition,
                    moveSpeed * Time.deltaTime);
            isMoving = true;
        }
        else
        {
            isMoving = false;
        }
    }

    // ===== STATE MACHINE =====
    void HandleStateLogic()
    {
        switch (currentState)
        {
            case PatientState.Triage:
                targetPosition = triagePos;
                if (stateTimer > 4f)
                    ChangeState(PatientState.Waiting);
                break;

            case PatientState.Waiting:
                targetPosition = waitingPos;

                // Minor patients handled by
                // HandleFastTrack() above!
                // Non-minor patients get beds
                if (!isMinor && stateTimer > 5f)
                {
                    if (hasBed)
                    {
                        ChangeState(
                            PatientState.Admitted);
                    }
                    else
                    {
                        TryGetBed();
                        stateTimer = 0f;
                    }
                }
                break;

            case PatientState.Admitted:
                targetPosition = bedPosition;
                if (stateTimer > 10f)
                    ChangeState(
                        PatientState.Discharging);
                break;

            case PatientState.Discharging:
                targetPosition = dischargePos;

                if (hasBed && assignedBedIndex >= 0)
                {
                    if (patientManager != null)
                        patientManager.FreeBed(
                            assignedBedIndex);
                    hasBed = false;
                    assignedBedIndex = -1;
                }

                if (!isMoving && stateTimer > 2f)
                {
                    float staySeconds =
                        Time.time - entryTime;
                    int mins = Mathf.FloorToInt(
                        staySeconds / 60f);
                    int secs = Mathf.FloorToInt(
                        staySeconds % 60f);
                    string stayStr = mins
                        + "min " + secs + "sec";

                    if (DataLogger.Instance != null)
                    {
                        DataLogger.Instance.LogEvent(
                            "DISCHARGED",
                            "Patient-" + patientID,
                            "Zone_D",
                            "Patient left hospital",
                            "StayTime:" + stayStr);
                    }

                    if (LogManager.Instance != null)
                    {
                        LogManager.Instance.AddLog(
                            "WARD",
                            "Patient-" + patientID
                            + " discharged. Stay:"
                            + stayStr,
                            "white");
                    }

                    Debug.Log("Patient-" + patientID
                        + " DISCHARGED!");
                    Destroy(gameObject);
                }
                break;
        }
    }

    // ===== TRY GET BED =====
    void TryGetBed()
    {
        if (patientManager == null) return;
        int bedIdx =
            patientManager.FindFreeBedPublic();
        if (bedIdx >= 0)
        {
            Vector3 bedPos =
                patientManager.GetBedPosition(bedIdx);
            AssignBed(bedPos, bedIdx);
            patientManager.OccupyBed(bedIdx);
        }
    }

    // ===== ASSIGN BED =====
    public void AssignBed(
        Vector3 bedPos, int bedIdx)
    {
        bedPosition = bedPos;
        hasBed = true;
        assignedBedIndex = bedIdx;
    }

    // ===== TRIGGER ALERT =====
    public void TriggerAlert()
    {
        hasAlert = true;
        if (patientRenderer != null)
            patientRenderer.material.color =
                new Color(1f, 0f, 1f);

        if (DataLogger.Instance != null)
        {
            DataLogger.Instance.LogEvent(
                "ALERT",
                "Patient-" + patientID,
                "Ward",
                "Critical alert triggered",
                "NeedsNurse:True");
        }

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "ALERT",
                "!!! Patient-" + patientID
                + " CRITICAL ALERT !!!",
                "red");
        }

        Debug.Log("!!! ALERT: Patient-"
            + patientID);
    }

    // ===== CHANGE STATE =====
    public void ChangeState(PatientState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        UpdateColor();

        if (DataLogger.Instance != null)
        {
            string zone = "Unknown";
            switch (newState)
            {
                case PatientState.Triage:
                    zone = "Zone_A"; break;
                case PatientState.Waiting:
                    zone = "Zone_B"; break;
                case PatientState.Admitted:
                    zone = "Zone_C"; break;
                case PatientState.Discharging:
                    zone = "Zone_D"; break;
            }
            DataLogger.Instance.LogEvent(
                newState.ToString().ToUpper(),
                "Patient-" + patientID,
                zone,
                "State changed",
                "BedIndex:" + assignedBedIndex);
        }

        if (LogManager.Instance != null)
        {
            string msg = "Patient-" + patientID
                + " → " + newState.ToString();
            string col = "white";
            if (newState == PatientState.Admitted)
                col = "cyan";
            LogManager.Instance.AddLog(
                "WARD", msg, col);
        }

        Debug.Log("Patient-" + patientID
            + " → " + newState);
    }

    // ===== UPDATE COLOR =====
    void UpdateColor()
    {
        if (patientRenderer == null) return;

        // Minor patients = WHITE
        // Like MATLAB's white dots!
        if (isMinor &&
            currentState == PatientState.Waiting
            && !fastTrackActive)
        {
            patientRenderer.material.color =
                Color.white;
            return;
        }

        switch (currentState)
        {
            case PatientState.Triage:
                patientRenderer.material.color =
                    new Color(0f, 1f, 0.3f);
                break;
            case PatientState.Waiting:
                patientRenderer.material.color =
                    new Color(0f, 0.9f, 1f);
                break;
            case PatientState.Admitted:
                patientRenderer.material.color =
                    new Color(1f, 0.2f, 0.2f);
                break;
            case PatientState.Discharging:
                patientRenderer.material.color =
                    new Color(1f, 1f, 0f);
                break;
        }
    }
}