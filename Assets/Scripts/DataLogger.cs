using UnityEngine;
using System.IO;
using System;

public class DataLogger : MonoBehaviour
{
    // ===== FILE SETTINGS =====
    private string filePath = "";
    private string fileName = "";

    // ===== STATISTICS =====
    public int totalEvents = 0;

    // ===== SINGLETON =====
    public static DataLogger Instance;

    // ===== AWAKE =====
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    // ===== START =====
    void Start()
    {
        // Create filename with timestamp
        string timestamp = DateTime.Now.ToString(
            "yyyyMMdd_HHmmss");
        fileName = "HospitalLog_"
            + timestamp + ".csv";

        // ===== YOUR CUSTOM SAVE PATH =====
        string saveFolder =
            @"C:\Users\mhudo\Desktop\Unity VR";

        // Create folder if it doesn't exist
        if (!Directory.Exists(saveFolder))
        {
            Directory.CreateDirectory(saveFolder);
            Debug.Log("Created folder: " + saveFolder);
        }

        filePath = Path.Combine(
            saveFolder, fileName);

        // Create file with headers
        string header =
            "Timestamp,Event_Type,Patient_ID," +
            "Location,Details,Extra\n";

        File.WriteAllText(filePath, header);

        Debug.Log("DataLogger started!");
        Debug.Log("CSV saved to: " + filePath);
    }

    // ===== LOG EVENT =====
    public void LogEvent(
        string eventType,
        string patientID,
        string location,
        string details,
        string extra = "-")
    {
        if (filePath == "") return;

        string timestamp =
            DateTime.Now.ToString("HH:mm:ss");

        string line =
            timestamp + "," +
            eventType + "," +
            patientID + "," +
            location + "," +
            details + "," +
            extra + "\n";

        File.AppendAllText(filePath, line);

        totalEvents++;

        Debug.Log("[LOG] " + eventType
            + " | " + patientID
            + " | " + location
            + " | " + details);
    }

    // ===== LOG SYSTEM EVENT =====
    public void LogSystem(
        string eventType,
        string details)
    {
        LogEvent(eventType, "SYSTEM",
                 "Hospital", details);
    }
}