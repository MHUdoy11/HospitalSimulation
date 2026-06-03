using UnityEngine;
using TMPro;

public class ZoneLabelManager : MonoBehaviour
{
    // Zone label objects
    private GameObject[] labels;

    void Start()
    {
        // ===== ZONE LABELS =====
        CreateLabel("ZONE A\nTriage",
            new Vector3(-17f, 2f, 12f),
            new Color(0f, 1f, 0f));

        CreateLabel("ZONE B\nWaiting",
            new Vector3(-17f, 2f, -3f),
            new Color(0f, 1f, 1f));

        CreateLabel("ZONE C\nWard",
            new Vector3(10f, 2f, 8f),
            new Color(1f, 0.4f, 0.4f));

        CreateLabel("ZONE D\nDischarge",
            new Vector3(10f, 2f, -10f),
            new Color(1f, 1f, 0f));

        // ===== RFID READER LABELS (NEW FOR STEP 8) =====
        CreateLabel("READER",
            new Vector3(-13f, 1.5f, 10f),
            new Color(0.4f, 0.8f, 1f));

        CreateLabel("READER",
            new Vector3(-13f, 1.5f, -3f),
            new Color(0.4f, 0.8f, 1f));

        CreateLabel("READER",
            new Vector3(5f, 1.5f, 10f),
            new Color(0.4f, 0.8f, 1f));

        CreateLabel("READER",
            new Vector3(5f, 1.5f, 0f),
            new Color(0.4f, 0.8f, 1f));

        CreateLabel("READER",
            new Vector3(15f, 1.5f, 10f),
            new Color(0.4f, 0.8f, 1f));

        CreateLabel("READER",
            new Vector3(15f, 1.5f, 0f),
            new Color(0.4f, 0.8f, 1f));

        Debug.Log("Zone and Reader labels created!");
    }

    void CreateLabel(
        string text,
        Vector3 position,
        Color color)
    {
        // Create empty object
        GameObject labelObj =
            new GameObject("Label_" + text);
        labelObj.transform.position = position;
        labelObj.transform.parent =
            this.transform;

        // Add TextMeshPro 3D component
        TextMeshPro tmp =
            labelObj.AddComponent<TextMeshPro>();

        tmp.text = text;
        tmp.fontSize = 4f;
        tmp.color = color;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment =
            TextAlignmentOptions.Center;

        // Face upward
        labelObj.transform.rotation =
            Quaternion.Euler(90f, 0f, 0f);
    }
}