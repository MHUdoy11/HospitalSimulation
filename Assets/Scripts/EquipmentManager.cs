using UnityEngine;
using System.Collections.Generic;

public class EquipmentManager : MonoBehaviour
{
    // ===== EQUIPMENT STATES =====
    // Like MATLAB's equipState array!
    public enum EquipState
    {
        Available,    // 0 - at storage
        Assigned,     // 1 - moving to bed
        InUse,        // 2 - at bed with patient
        Returning,    // 3 - moving back
        Maintenance   // 4 - offline for service
    }

    // ===== REFERENCES =====
    public GameObject[] standardEquipment;
    public GameObject[] backupEquipment;

    // ===== PRIVATE =====
    private EquipState[] equipStates;
    private Vector3[] equipTargets;
    private float[] equipTimers;
    private float moveSpeed = 3f;

    // Storage positions
    private Vector3[] storagePositions =
        new Vector3[]
    {
        new Vector3(22f, 0.5f, 14f),
        new Vector3(22f, 0.5f, 12f),
        new Vector3(22f, 0.5f, 10f),
        new Vector3(22f, 0.5f,  8f),
        new Vector3(22f, 0.5f,  6f),
        new Vector3(22f, 0.5f,  4f),
    };

    private SurgeManager surgeManager;
    private bool backupEquipActive = false;

    // Maintenance timer
    private float maintCheckTimer = 0f;

    // ===== START =====
    void Start()
    {
        surgeManager =
            FindFirstObjectByType<SurgeManager>();

        int total = standardEquipment != null ?
            standardEquipment.Length : 0;

        equipStates = new EquipState[total];
        equipTargets = new Vector3[total];
        equipTimers = new float[total];

        // All start as available
        for (int i = 0; i < total; i++)
        {
            equipStates[i] = EquipState.Available;
            if (standardEquipment[i] != null)
                equipTargets[i] =
                    standardEquipment[i]
                    .transform.position;
        }

        Debug.Log("EquipmentManager ready! "
            + total + " standard equipment.");
    }

    // ===== UPDATE =====
    void Update()
    {
        bool isSurge = surgeManager != null &&
                       surgeManager.isSurgeActive;

        // Show/hide backup equipment
        if (isSurge && !backupEquipActive)
        {
            ActivateBackupEquipment(true);
        }
        else if (!isSurge && backupEquipActive)
        {
            ActivateBackupEquipment(false);
        }

        // Move equipment toward targets
        MoveEquipment();

        // Random maintenance check
        // Like MATLAB's equipMaintActive!
        maintCheckTimer += Time.deltaTime;
        if (maintCheckTimer >= 30f && !isSurge)
        {
            TryMaintenance();
            maintCheckTimer = 0f;
        }
    }

    // ===== MOVE EQUIPMENT =====
    void MoveEquipment()
    {
        if (standardEquipment == null) return;

        for (int i = 0;
             i < standardEquipment.Length; i++)
        {
            if (standardEquipment[i] == null)
                continue;

            // Count down timers (InUse state)
            if (equipStates[i] == EquipState.InUse)
            {
                equipTimers[i] -= Time.deltaTime;
                if (equipTimers[i] <= 0)
                {
                    // Done! Return to storage
                    equipStates[i] =
                        EquipState.Returning;
                    equipTargets[i] =
                        storagePositions[i];
                    Debug.Log("Equip-" + (i + 1)
                        + " returning to storage");
                }
                continue;
            }

            // Skip maintenance equipment
            if (equipStates[i] ==
                EquipState.Maintenance) continue;

            // Move toward target
            float dist = Vector3.Distance(
                standardEquipment[i].transform.position,
                equipTargets[i]);

            if (dist > 0.2f)
            {
                standardEquipment[i].transform.position =
                    Vector3.MoveTowards(
                        standardEquipment[i]
                            .transform.position,
                        equipTargets[i],
                        moveSpeed * Time.deltaTime);
            }
            else
            {
                // Reached target
                if (equipStates[i] ==
                    EquipState.Assigned)
                {
                    equipStates[i] =
                        EquipState.InUse;
                    equipTimers[i] = Random.Range(
                        8f, 15f); // use for 8-15s
                    Debug.Log("Equip-" + (i + 1)
                        + " now IN USE at bed");
                }
                else if (equipStates[i] ==
                    EquipState.Returning)
                {
                    equipStates[i] =
                        EquipState.Available;
                    Debug.Log("Equip-" + (i + 1)
                        + " back at storage");
                }
            }
        }
    }

    // ===== ASSIGN EQUIPMENT TO BED =====
    // Called when patient admitted to bed!
    public void AssignEquipmentToBed(
        Vector3 bedPosition)
    {
        if (standardEquipment == null) return;

        for (int i = 0;
             i < standardEquipment.Length; i++)
        {
            if (equipStates[i] ==
                EquipState.Available)
            {
                equipStates[i] =
                    EquipState.Assigned;
                equipTargets[i] =
                    bedPosition +
                    new Vector3(1.5f, 0f, 0f);

                Debug.Log("Equip-" + (i + 1)
                    + " assigned to bed at "
                    + bedPosition);
                return;
            }
        }

        Debug.Log("No equipment available!");
    }

    // ===== MAINTENANCE =====
    void TryMaintenance()
    {
        if (standardEquipment == null) return;

        // Random chance of maintenance
        if (Random.value > 0.3f) return;

        for (int i = 0;
             i < standardEquipment.Length; i++)
        {
            if (equipStates[i] ==
                EquipState.Available)
            {
                equipStates[i] =
                    EquipState.Maintenance;

                // Grey color during maintenance
                Renderer r = standardEquipment[i]
                    .GetComponent<Renderer>();
                if (r != null)
                    r.material.color =
                        new Color(0.5f, 0.5f, 0.5f);

                Debug.Log("Equip-" + (i + 1)
                    + " pulled for maintenance!");

                if (DataLogger.Instance != null)
                {
                    DataLogger.Instance.LogSystem(
                        "EQUIP_MAINTENANCE",
                        "Equip-" + (i + 1)
                        + " offline for service"
                    );
                }

                // Return after 20 seconds
                Invoke("ReturnFromMaintenance_" + i,
                    20f);
                return;
            }
        }
    }

    // ===== RETURN FROM MAINTENANCE =====
    // We use a simple approach here
    public void ReturnEquipFromMaintenance(int idx)
    {
        if (idx >= standardEquipment.Length) return;
        if (standardEquipment[idx] == null) return;

        equipStates[idx] = EquipState.Available;

        // Restore yellow color
        Renderer r = standardEquipment[idx]
            .GetComponent<Renderer>();
        if (r != null)
            r.material.color =
                new Color(1f, 0.86f, 0f);

        Debug.Log("Equip-" + (idx + 1)
            + " returned from maintenance!");
    }

    // ===== ACTIVATE BACKUP EQUIPMENT =====
    void ActivateBackupEquipment(bool activate)
    {
        backupEquipActive = activate;

        if (backupEquipment == null) return;

        for (int i = 0;
             i < backupEquipment.Length; i++)
        {
            if (backupEquipment[i] == null) continue;

            backupEquipment[i].SetActive(activate);

            if (activate)
            {
                // Position near storage area
                backupEquipment[i].transform.position =
                    new Vector3(22f, 0.5f,
                        2f - (i * 2f));
            }
        }

        if (activate)
            Debug.Log("4 Backup equipment UNLOCKED!");
        else
            Debug.Log("Backup equipment hidden.");
    }

    // ===== PUBLIC GETTER =====
    public int GetAvailableCount()
    {
        int count = 0;
        if (equipStates == null) return 0;
        foreach (var s in equipStates)
            if (s == EquipState.Available)
                count++;
        return count;
    }
}