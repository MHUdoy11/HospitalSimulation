using UnityEngine;
using System.Collections.Generic;

public class PatientManager : MonoBehaviour
{
    public GameObject patientPrefab;
    public float spawnInterval = 4f;
    public int maxPatients = 20;
    public GameObject[] backupBedObjects;
    private bool backupBedsActive = false;

    public int totalFastTracks = 0;
    public int totalAdmitted = 0;
    public int totalDischarged = 0;
    public int bedsOccupied = 0;
    public int activeAlerts = 0;

    private int nextPatientID = 1;
    private float spawnTimer = 0f;
    private float alertTimer = 0f;
    private List<GameObject> activePatients = new List<GameObject>();

    private Vector3[] bedPositions = new Vector3[]
    {
        new Vector3( 5f, 1f, 8f), new Vector3( 9f, 1f, 8f), new Vector3(13f, 1f, 8f), new Vector3(17f, 1f, 8f), new Vector3(21f, 1f, 8f),
        new Vector3( 5f, 1f, 4f), new Vector3( 9f, 1f, 4f), new Vector3(13f, 1f, 4f), new Vector3(17f, 1f, 4f), new Vector3(21f, 1f, 4f),
        new Vector3( 5f, 1f, 0f), new Vector3( 9f, 1f, 0f), new Vector3(13f, 1f, 0f), new Vector3(17f, 1f, 0f), new Vector3(21f, 1f, 0f)
    };
    private bool[] bedOccupied = new bool[15];

    void Start()
    {
        Debug.Log("PatientManager Start() is running!");
        for (int i = 0; i < bedOccupied.Length; i++) bedOccupied[i] = false;
        ActivateBackupBeds(false);
    }

    void Update()
    {
        activePatients.RemoveAll(p => p == null);
        totalDischarged = totalAdmitted - activePatients.Count;

        bedsOccupied = 0;
        activeAlerts = 0;
        foreach (GameObject p in activePatients)
        {
            if (p == null) continue;
            Patient ps = p.GetComponent<Patient>();
            if (ps == null) continue;
            if (ps.hasBed) bedsOccupied++;
            if (ps.hasAlert) activeAlerts++;
        }

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval && activePatients.Count < maxPatients)
        {
            SpawnPatient();
            spawnTimer = 0f;
        }

        alertTimer += Time.deltaTime;
        if (alertTimer >= 8f)
        {
            TriggerRandomAlert();
            alertTimer = 0f;
        }
    }

    void SpawnPatient()
    {
        if (patientPrefab == null) return;
        Vector3 spawnPos = new Vector3(-18f, 1f, 14f);
        GameObject newPatient = Instantiate(patientPrefab, spawnPos, Quaternion.identity);
        Patient ps = newPatient.GetComponent<Patient>();
        if (ps != null)
        {
            ps.patientID = nextPatientID;
            ps.isMinor = (Random.value < 0.35f);
        }

        int freeBedIndex = FindFreeBedPublic();
        if (freeBedIndex >= 0)
        {
            ps.AssignBed(bedPositions[freeBedIndex], freeBedIndex);
            bedOccupied[freeBedIndex] = true;
        }
        newPatient.name = "Patient_" + nextPatientID;
        activePatients.Add(newPatient);
        totalAdmitted++;
        nextPatientID++;
    }

    void TriggerRandomAlert()
    {
        if (activePatients.Count == 0) return;
        int idx = Random.Range(0, activePatients.Count);
        GameObject pat = activePatients[idx];
        Patient ps = pat.GetComponent<Patient>();
        if (ps != null && !ps.hasAlert) ps.TriggerAlert();
    }

    public int FindFreeBedPublic()
    {
        int limit = backupBedsActive ? 15 : 10;
        for (int i = 0; i < limit; i++)
        {
            if (!bedOccupied[i]) return i;
        }
        return -1;
    }

    public Vector3 GetBedPosition(int index)
    {
        if (index >= 0 && index < bedPositions.Length) return bedPositions[index];
        return Vector3.zero;
    }

    public void OccupyBed(int index) { if (index >= 0 && index < bedOccupied.Length) bedOccupied[index] = true; }
    public void FreeBed(int index) { if (index >= 0 && index < bedOccupied.Length) bedOccupied[index] = false; }
    public List<GameObject> GetActivePatients() { return activePatients; }

    public int GetActiveCount() { return activePatients.Count; }

    public void IncrementFastTrack()
    {
        totalFastTracks++;
        Debug.Log("Fast-tracks today: " + totalFastTracks);
    }

    public void ActivateBackupBeds(bool activate)
    {
        backupBedsActive = activate;
        if (backupBedObjects != null)
        {
            foreach (GameObject bed in backupBedObjects)
            {
                if (bed != null) bed.SetActive(activate);
            }
        }
        if (!activate) for (int i = 10; i < 15; i++) bedOccupied[i] = false;
    }
}