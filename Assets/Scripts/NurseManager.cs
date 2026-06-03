using UnityEngine;
using System.Collections.Generic;

public class NurseManager : MonoBehaviour
{
    // ===== SETTINGS =====
    public GameObject nursePrefab;
    public int numberOfStandardNurses = 5;
    public int numberOfBackupNurses = 4;

    // ===== TRACKING =====
    public int totalAlertsResponded = 0;
    public int activeNurseCount = 0;

    private List<GameObject> standardNurses =
        new List<GameObject>();
    private List<GameObject> backupNurses =
        new List<GameObject>();

    // ===== SURGE =====
    private bool backupDeployed = false;

    // ===== ABSENT NURSE =====
    // Like MATLAB's absentNurseIdx!
    private int absentNurseIndex = -1;
    private bool absentNurseSet = false;

    // ===== FLOAT POOL =====
    // Like MATLAB's floatPoolActive!
    private bool floatPoolActive = false;
    private float floatPoolTimer = 0f;
    private float floatPoolDuration = 0f;
    private List<int> floatNurseIndices =
        new List<int>();
    private float floatCheckTimer = 0f;

    // ===== TURNOVER =====
    private bool turnoverActive = false;
    private float turnoverTimer = 0f;
    private int turningOverNurseIdx = -1;
    private int nurseIDCounter = 100;

    // Standard nurse idle positions
    private Vector3[] standardIdlePositions =
        new Vector3[]
    {
        new Vector3(-16f, 1f,  8f),
        new Vector3(-16f, 1f,  4f),
        new Vector3(-16f, 1f,  0f),
        new Vector3(-16f, 1f, -4f),
        new Vector3(-16f, 1f, -8f),
    };

    // Backup nurse idle positions
    private Vector3[] backupIdlePositions =
        new Vector3[]
    {
        new Vector3(-16f, 1f, 12f),
        new Vector3(-16f, 1f, 14f),
        new Vector3(-16f, 1f, 16f),
        new Vector3(-16f, 1f, 18f),
    };

    // Alert check
    private float alertCheckTimer = 0f;
    private float alertCheckInterval = 2f;

    // References
    private PatientManager patientManager;
    private SurgeManager surgeManager;

    // ===== START =====
    void Start()
    {
        patientManager =
            FindFirstObjectByType<PatientManager>();
        surgeManager =
            FindFirstObjectByType<SurgeManager>();

        if (nursePrefab == null)
        {
            Debug.LogError("Nurse Prefab missing!");
            return;
        }

        SpawnStandardNurses();
        SpawnBackupNurses();
        SetAbsentNurse();

        Debug.Log("NurseManager ready!");
    }

    // ===== UPDATE =====
    void Update()
    {
        bool isSurge = surgeManager != null &&
                       surgeManager.isSurgeActive;

        // Backup nurse deployment
        if (isSurge && !backupDeployed)
            DeployBackupNurses();
        else if (!isSurge && backupDeployed)
            RecallBackupNurses();

        // Float pool system
        floatCheckTimer += Time.deltaTime;
        if (floatCheckTimer >= 5f)
        {
            HandleFloatPool(isSurge);
            floatCheckTimer = 0f;
        }

        // Float pool timer
        if (floatPoolActive)
        {
            floatPoolTimer -= Time.deltaTime;
            if (floatPoolTimer <= 0f || isSurge)
                RecallFloatPool();
        }

        // Turnover timer
        if (turnoverActive)
        {
            turnoverTimer -= Time.deltaTime;
            if (turnoverTimer <= 0f)
                CompleteTurnover();
        }

        // Alert checking
        alertCheckTimer += Time.deltaTime;
        if (alertCheckTimer >= alertCheckInterval)
        {
            CheckForAlerts();
            alertCheckTimer = 0f;
        }

        // Update active count
        CountActiveNurses();
    }

    // ===== SPAWN STANDARD NURSES =====
    void SpawnStandardNurses()
    {
        for (int i = 0;
             i < numberOfStandardNurses; i++)
        {
            Vector3 pos = standardIdlePositions[i];
            GameObject n = Instantiate(
                nursePrefab, pos,
                Quaternion.identity);

            Nurse ns = n.GetComponent<Nurse>();
            if (ns != null)
            {
                ns.nurseID = nurseIDCounter++;
                Renderer r =
                    n.GetComponent<Renderer>();
                if (r != null)
                    r.material.color = Color.white;
            }

            n.name = "Nurse_" + (i + 1);
            standardNurses.Add(n);
        }

        Debug.Log(numberOfStandardNurses
            + " standard nurses deployed.");
    }

    // ===== SPAWN BACKUP NURSES =====
    void SpawnBackupNurses()
    {
        for (int i = 0;
             i < numberOfBackupNurses; i++)
        {
            GameObject n = Instantiate(
                nursePrefab,
                new Vector3(50f, 1f, 50f),
                Quaternion.identity);

            Nurse ns = n.GetComponent<Nurse>();
            if (ns != null)
            {
                ns.nurseID = 200 + i;
                ns.isBackup = true;
            }

            n.SetActive(false);
            n.name = "BackupNurse_" + (i + 1);
            backupNurses.Add(n);
        }

        Debug.Log("4 backup nurses on standby.");
    }

    // ===== SET ABSENT NURSE =====
    // Like MATLAB's absentNurseIdx!
    void SetAbsentNurse()
    {
        if (standardNurses.Count == 0) return;

        absentNurseIndex = Random.Range(
            0, standardNurses.Count);

        GameObject absentNurse =
            standardNurses[absentNurseIndex];

        // Hide the absent nurse
        if (absentNurse != null)
        {
            absentNurse.SetActive(false);
            absentNurseSet = true;

            Nurse ns = absentNurse
                .GetComponent<Nurse>();
            int nurseID = ns != null ?
                ns.nurseID : absentNurseIndex;

            Debug.Log("Nurse-" + nurseID
                + " called in sick today!");

            if (LogManager.Instance != null)
            {
                LogManager.Instance.AddLog(
                    "STAFF",
                    "Nurse-" + nurseID
                    + " called in sick!"
                    + " Short-staffed in ward.",
                    "magenta");
            }

            if (DataLogger.Instance != null)
            {
                DataLogger.Instance.LogSystem(
                    "NURSE_ABSENT",
                    "Nurse-" + nurseID
                    + " absent. Short-staffed.");
            }
        }
    }

    // ===== HANDLE FLOAT POOL =====
    // Like MATLAB's floatPoolActive system!
    void HandleFloatPool(bool isSurge)
    {
        if (floatPoolActive) return;
        if (isSurge) return;

        // Only send to float pool when quiet
        if (patientManager == null) return;
        int activePatients =
            patientManager.GetActiveCount();

        // Ward is quiet — send nurses away
        if (activePatients < 3 &&
            Random.value < 0.15f)
        {
            StartFloatPool();
        }
    }

    // ===== START FLOAT POOL =====
    void StartFloatPool()
    {
        floatNurseIndices.Clear();

        // Find 2 idle nurses to send away
        for (int i = 0;
             i < standardNurses.Count; i++)
        {
            if (standardNurses[i] == null)
                continue;
            if (i == absentNurseIndex) continue;
            if (!standardNurses[i].activeSelf)
                continue;

            Nurse ns = standardNurses[i]
                .GetComponent<Nurse>();
            if (ns != null && ns.IsIdle())
            {
                floatNurseIndices.Add(i);
                if (floatNurseIndices.Count >= 2)
                    break;
            }
        }

        if (floatNurseIndices.Count < 2) return;

        floatPoolActive = true;
        floatPoolDuration = Random.Range(
            20f, 40f);
        floatPoolTimer = floatPoolDuration;

        // Hide the float pool nurses temporarily
        string names = "";
        foreach (int idx in floatNurseIndices)
        {
            if (standardNurses[idx] != null)
            {
                Nurse ns = standardNurses[idx]
                    .GetComponent<Nurse>();
                names += "Nurse-"
                    + (ns != null ? ns.nurseID
                        .ToString() : idx.ToString())
                    + " ";
                standardNurses[idx]
                    .SetActive(false);
            }
        }

        Debug.Log("Float pool: " + names.Trim()
            + " sent to ICU temporarily.");

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Ward quiet. " + names.Trim()
                + " reassigned to ICU.",
                "magenta");
        }

        if (DataLogger.Instance != null)
        {
            DataLogger.Instance.LogSystem(
                "FLOAT_POOL_START",
                names.Trim()
                + " sent to float pool.");
        }
    }

    // ===== RECALL FLOAT POOL =====
    void RecallFloatPool()
    {
        floatPoolActive = false;

        foreach (int idx in floatNurseIndices)
        {
            if (standardNurses[idx] != null)
            {
                standardNurses[idx]
                    .SetActive(true);
            }
        }

        Debug.Log("Float pool nurses recalled!");

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Recalling float nurses back"
                + " to ward.",
                "magenta");
        }

        if (DataLogger.Instance != null)
        {
            DataLogger.Instance.LogSystem(
                "FLOAT_POOL_END",
                "Float nurses returned to ward.");
        }

        floatNurseIndices.Clear();
    }

    // ===== NURSE TURNOVER =====
    // Like MATLAB's turnoverActive!
    void StartTurnover(int nurseIdx)
    {
        if (turnoverActive) return;
        if (standardNurses[nurseIdx] == null)
            return;

        turnoverActive = true;
        turningOverNurseIdx = nurseIdx;
        turnoverTimer = Random.Range(15f, 25f);

        Nurse ns = standardNurses[nurseIdx]
            .GetComponent<Nurse>();
        string[] depts = {
            "ICU", "Surgical Ward",
            "Pediatrics", "Radiology"};
        string dept = depts[Random.Range(
            0, depts.Length)];

        standardNurses[nurseIdx].SetActive(false);

        Debug.Log("Nurse-"
            + (ns != null ? ns.nurseID
                .ToString() : nurseIdx.ToString())
            + " reassigned to " + dept);

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Nurse-"
                + (ns != null ?
                    ns.nurseID.ToString() :
                    nurseIdx.ToString())
                + " reassigned to " + dept
                + ". Float en route.",
                "magenta");
        }
    }

    // ===== COMPLETE TURNOVER =====
    void CompleteTurnover()
    {
        turnoverActive = false;

        if (turningOverNurseIdx < 0) return;
        if (standardNurses[turningOverNurseIdx]
            == null) return;

        // Reactivate with new ID
        standardNurses[turningOverNurseIdx]
            .SetActive(true);

        Nurse ns = standardNurses[
            turningOverNurseIdx]
            .GetComponent<Nurse>();

        int newID = nurseIDCounter++;
        if (ns != null) ns.nurseID = newID;

        Debug.Log("Replacement Nurse-" + newID
            + " arrived from float pool!");

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Replacement Nurse-" + newID
                + " arrived from float pool!",
                "green");
        }

        turningOverNurseIdx = -1;
    }

    // ===== DEPLOY BACKUP NURSES =====
    void DeployBackupNurses()
    {
        backupDeployed = true;
        int deployCount = Random.Range(
            1, numberOfBackupNurses + 1);

        for (int i = 0;
             i < backupNurses.Count; i++)
        {
            if (i < deployCount)
            {
                backupNurses[i].SetActive(true);
                backupNurses[i].transform
                    .position =
                    backupIdlePositions[i];

                Renderer r = backupNurses[i]
                    .GetComponent<Renderer>();
                if (r != null)
                    r.material.color =
                        new Color(1f, 0f, 1f);
            }
        }

        Debug.Log("Deploying " + deployCount
            + " backup nurses!");

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Deploying " + deployCount
                + " backup nurses to ward!",
                "magenta");
        }
    }

    // ===== RECALL BACKUP NURSES =====
    void RecallBackupNurses()
    {
        backupDeployed = false;
        foreach (GameObject n in backupNurses)
            if (n != null) n.SetActive(false);

        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog(
                "STAFF",
                "Surge ended. Backup nurses"
                + " recalled.",
                "cyan");
        }
    }

    // ===== CHECK FOR ALERTS =====
    void CheckForAlerts()
    {
        if (patientManager == null) return;

        // Random nurse turnover check
        if (!turnoverActive &&
            Random.value < 0.005f)
        {
            int idx = Random.Range(
                0, standardNurses.Count);
            if (idx != absentNurseIndex)
                StartTurnover(idx);
        }

        List<GameObject> patients =
            patientManager.GetActivePatients();

        foreach (GameObject patObj in patients)
        {
            if (patObj == null) continue;
            Patient ps = patObj
                .GetComponent<Patient>();
            if (ps == null) continue;

            if (ps.hasAlert)
            {
                GameObject nearest =
                    FindNearestIdleNurse(
                        patObj.transform.position);

                if (nearest != null)
                {
                    Nurse ns = nearest
                        .GetComponent<Nurse>();
                    ns.RespondToAlert(patObj);
                    totalAlertsResponded++;

                    if (PerformanceManager
                        .Instance != null)
                        PerformanceManager.Instance
                            .RecordAlertStart();

                    if (LogManager.Instance != null)
                    {
                        LogManager.Instance.AddLog(
                            "STAFF",
                            "Nurse-" + ns.nurseID
                            + " → Patient-"
                            + ps.patientID,
                            "magenta");
                    }
                }
            }
        }
    }

    // ===== FIND NEAREST IDLE NURSE =====
    GameObject FindNearestIdleNurse(
        Vector3 position)
    {
        GameObject nearest = null;
        float minDist = float.MaxValue;

        List<GameObject> all =
            new List<GameObject>();
        all.AddRange(standardNurses);
        all.AddRange(backupNurses);

        foreach (GameObject n in all)
        {
            if (n == null) continue;
            if (!n.activeSelf) continue;

            Nurse ns = n.GetComponent<Nurse>();
            if (ns == null) continue;
            if (!ns.IsIdle()) continue;

            float dist = Vector3.Distance(
                n.transform.position, position);

            if (dist < minDist)
            {
                minDist = dist;
                nearest = n;
            }
        }

        return nearest;
    }

    // ===== GET NEAREST NURSE DISTANCE =====
    public float GetNearestNurseDistance(
        Vector3 position)
    {
        float minDist = float.MaxValue;

        foreach (GameObject n in standardNurses)
        {
            if (n == null) continue;
            if (!n.activeSelf) continue;

            float dist = Vector3.Distance(
                n.transform.position, position);

            if (dist < minDist)
                minDist = dist;
        }

        return minDist;
    }

    // ===== COUNT ACTIVE NURSES =====
    void CountActiveNurses()
    {
        int count = 0;
        foreach (GameObject n in standardNurses)
            if (n != null && n.activeSelf)
                count++;
        foreach (GameObject n in backupNurses)
            if (n != null && n.activeSelf)
                count++;
        activeNurseCount = count;
    }
}