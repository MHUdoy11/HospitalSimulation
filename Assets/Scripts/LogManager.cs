using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class LogManager : MonoBehaviour
{
    // ===== UI REFERENCE =====
    public TextMeshProUGUI logText;

    // ===== SETTINGS =====
    public int maxMessages = 15;

    // ===== SINGLETON =====
    // Like DataLogger — any script can
    // call LogManager.Instance.AddLog()
    public static LogManager Instance;

    // ===== PRIVATE =====
    private List<string> messages =
        new List<string>();

    // ===== AWAKE =====
    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    // ===== START =====
    void Start()
    {
        // Morning startup messages
        // Exactly like MATLAB's morningLogs!
        AddLog("SYS",
            "Booting RFID Engine V1.0...",
            "white");

        AddLog("ADMIN",
            "System initialized. Ward online.",
            "cyan");

        AddLog("RESOURCE",
            "Equipment Check: All units ready.",
            "yellow");

        AddLog("STAFF",
            "Morning Roll Call: 5/5 nurses present.",
            "magenta");

        Debug.Log("LogManager ready!");
    }

    // ===== ADD LOG MESSAGE =====
    public void AddLog(
        string category,
        string message,
        string color = "white")
    {
        // Get current time
        string time =
            System.DateTime.Now
            .ToString("HH:mm:ss");

        // Format with color tag
        // Like MATLAB's \color{cyan} tags!
        string colorTag = GetColorTag(color);
        string colorEnd = "</color>";

        string formatted =
            colorTag + "["
            + time + "] ["
            + category.ToUpper() + "] "
            + message
            + colorEnd;

        // Add to top of list (newest first)
        messages.Insert(0, formatted);

        // Keep max messages only
        if (messages.Count > maxMessages)
        {
            messages.RemoveAt(
                messages.Count - 1);
        }

        // Update display
        UpdateDisplay();
    }

    // ===== UPDATE DISPLAY =====
    void UpdateDisplay()
    {
        if (logText == null) return;

        // Join all messages with newline
        logText.text = string.Join(
            "\n", messages);
    }

    // ===== GET COLOR TAG =====
    string GetColorTag(string color)
    {
        switch (color.ToLower())
        {
            case "cyan":
                return "<color=#00FFFF>";
            case "yellow":
                return "<color=#FFFF00>";
            case "magenta":
                return "<color=#FF00FF>";
            case "red":
                return "<color=#FF4444>";
            case "green":
                return "<color=#00FF88>";
            case "orange":
                return "<color=#FF8800>";
            default:
                return "<color=#FFFFFF>";
        }
    }
}