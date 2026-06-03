using UnityEngine;

public class SurgeManager : MonoBehaviour
{
    public float normalSpawnInterval = 4f;
    public float surgeSpawnInterval = 1.5f;
    public float surgeDuration = 30f;
    public float timeBetweenSurges = 60f;

    public bool isSurgeActive = false;
    public int totalSurges = 0;

    private float surgeTimer = 0f;
    private float nextSurgeTime = 45f;
    private PatientManager patientManager;

    void Start()
    {
        patientManager = FindFirstObjectByType<PatientManager>();
    }

    void Update()
    {
        surgeTimer += Time.deltaTime;
        if (!isSurgeActive)
        {
            if (surgeTimer >= nextSurgeTime) StartSurge();
        }
        else
        {
            if (surgeTimer >= surgeDuration) EndSurge();
        }
    }

    void StartSurge()
    {
        isSurgeActive = true;
        surgeTimer = 0f;
        totalSurges++;

        if (patientManager != null)
        {
            patientManager.spawnInterval = surgeSpawnInterval;
            patientManager.ActivateBackupBeds(true);
        }

        // --- STEP 5: CONNECT LOG MANAGER ---
        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog("ADMIN", "!!! EMERGENCY SURGE #" + totalSurges + " STARTED !!!", "orange");
        }
    }

    void EndSurge()
    {
        isSurgeActive = false;
        surgeTimer = 0f;

        if (patientManager != null)
        {
            patientManager.spawnInterval = normalSpawnInterval;
            patientManager.ActivateBackupBeds(false);
        }

        // --- STEP 5: CONNECT LOG MANAGER ---
        if (LogManager.Instance != null)
        {
            LogManager.Instance.AddLog("ADMIN", "Surge contained. Normal ops resumed.", "cyan");
        }

        nextSurgeTime = Random.Range(timeBetweenSurges * 0.8f, timeBetweenSurges * 1.2f);
    }
}