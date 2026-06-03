using UnityEngine;

public class RFIDReaderManager : MonoBehaviour
{
    // ===== REFERENCES =====
    public GameObject[] readers;
    public GameObject pulseRingPrefab;

    // ===== SETTINGS =====
    public float pulseInterval = 2f;
    public float maxPulseRadius = 12f;
    public float pulseSpeed = 4f;

    // ===== PRIVATE =====
    private float[] pulseTimers;
    private GameObject[] pulseRings;

    // ===== START =====
    void Start()
    {
        if (readers == null ||
            readers.Length == 0)
        {
            Debug.LogWarning(
                "No readers assigned!");
            return;
        }

        pulseTimers = new float[readers.Length];
        pulseRings = new GameObject[readers.Length];

        // Stagger pulse timers so they
        // don't all pulse at same time!
        // Like MATLAB's staggered animation!
        for (int i = 0; i < readers.Length; i++)
        {
            pulseTimers[i] = i *
                (pulseInterval / readers.Length);
        }

        Debug.Log("RFIDReaderManager ready! "
            + readers.Length + " readers active.");
    }

    // ===== UPDATE =====
    void Update()
    {
        if (readers == null) return;

        for (int i = 0; i < readers.Length; i++)
        {
            if (readers[i] == null) continue;

            // Count down timer
            pulseTimers[i] -= Time.deltaTime;

            // Time to pulse!
            if (pulseTimers[i] <= 0f)
            {
                TriggerPulse(i);
                pulseTimers[i] = pulseInterval;
            }
        }
    }

    // ===== TRIGGER PULSE =====
    void TriggerPulse(int readerIndex)
    {
        if (pulseRingPrefab == null) return;

        Vector3 pos = readers[readerIndex]
            .transform.position;
        pos.y = 0.2f;

        // Create new pulse ring
        GameObject ring = Instantiate(
            pulseRingPrefab,
            pos,
            Quaternion.identity);

        // Set pulse settings
        RFIDPulse pulse =
            ring.GetComponent<RFIDPulse>();
        if (pulse != null)
        {
            pulse.maxRadius = maxPulseRadius;
            pulse.pulseSpeed = pulseSpeed;
        }

        // Auto destroy after pulse completes
        float lifetime = maxPulseRadius
            / pulseSpeed + 0.5f;
        Destroy(ring, lifetime);
    }
}