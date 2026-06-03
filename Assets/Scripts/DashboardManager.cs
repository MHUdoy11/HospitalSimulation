// Already finds other managers,
// PerformanceManager updates itself
// so no extra connection needed! ✅

using UnityEngine;
using TMPro;

public class DashboardManager : MonoBehaviour
{
    // ===== UI REFERENCES =====
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI titleText;

    // ===== MANAGER REFERENCES =====
    private PatientManager patientManager;
    private NurseManager nurseManager;
    private SurgeManager surgeManager;

    // Update timer
    private float updateTimer = 0f;
    private float updateInterval = 0.5f;

    // ===== START =====
    void Start()
    {
        // Find LogManager
        LogManager logManager =
            FindFirstObjectByType<LogManager>();
        if (logManager != null)
            Debug.Log("Dashboard connected to log!");

        patientManager =
            FindFirstObjectByType<PatientManager>();
        nurseManager =
            FindFirstObjectByType<NurseManager>();
        surgeManager =
            FindFirstObjectByType<SurgeManager>();

        Debug.Log("Dashboard activated!");
    }

    // ===== UPDATE =====
    void Update()
    {
        updateTimer += Time.deltaTime;
        if (updateTimer >= updateInterval)
        {
            UpdateDashboard();
            updateTimer = 0f;
        }
    }

    // ===== UPDATE DASHBOARD =====
    void UpdateDashboard()
    {
        if (patientManager == null) return;

        // Check surge
        bool isSurge = surgeManager != null &&
                       surgeManager.isSurgeActive;

        // Build stats string
        string stats =
    "Active Patients:   " +
    patientManager.GetActiveCount() + "\n" +
    "Active Nurses:     " +
(nurseManager != null ?
nurseManager.activeNurseCount
.ToString() : "0") + "\n" +
    "Total Admitted:    " +
    patientManager.totalAdmitted + "\n" +
    "Total Discharged:  " +
    patientManager.totalDischarged + "\n" +
    // ← ADD THIS LINE:
    "Fast-Tracks:       " +
    patientManager.totalFastTracks + "\n" +
    "Beds Occupied:     " +
    patientManager.bedsOccupied + "/10\n" +
    "Active Alerts:     " +
    patientManager.activeAlerts + "\n" +
    "Alerts Responded:  " +
    (nurseManager != null ?
    nurseManager.totalAlertsResponded
    .ToString() : "0") + "\n" +
    "Total Surges:      " +
    (surgeManager != null ?
    surgeManager.totalSurges
    .ToString() : "0") + "\n" +
    "Events Logged:     " +
    (DataLogger.Instance != null ?
    DataLogger.Instance.totalEvents
    .ToString() : "0");

        if (statsText != null)
            statsText.text = stats;

        // Update status
        if (statusText != null)
        {
            if (isSurge)
            {
                statusText.text =
                    "EMERGENCY SURGE ACTIVE!";
                statusText.color =
                    new Color(1f, 0f, 0f);
            }
            else
            {
                statusText.text =
                    "STATUS: NORMAL";
                statusText.color =
                    new Color(0f, 1f, 0f);
            }
        }

        // Update title color
        if (titleText != null)
        {
            titleText.color = isSurge ?
                new Color(1f, 0.3f, 0f) :
                new Color(0f, 1f, 1f);
        }
    }
}