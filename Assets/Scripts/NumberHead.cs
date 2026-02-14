using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class NumberHead : MonoBehaviour
{
    public int currentValue = 1;
    public TMP_Text numberText;
    public GameObject trailPrefab;
    public Transform trailParent;

    public float followSpacing = 0.15f;

    private List<Transform> trail = new List<Transform>();
    private List<Vector3> positionHistory = new List<Vector3>();

    void Start()
    {
        UpdateVisual();
    }

    void Update()
    {
        // stop trail updates when level complete
        if (GameManager.Instance != null && GameManager.Instance.levelComplete)
            return;

        // record head position
        positionHistory.Insert(0, transform.position);

        // derive spacing in history samples (tuning constant 60 for approx frames)
        float spacingFactor = Mathf.Max(1f, followSpacing * 60f);
        int spacingFrames = Mathf.Max(1, Mathf.RoundToInt(spacingFactor));

        // keep enough history for all trail segments but avoid unlimited growth
        int requiredHistory = (trail.Count + 3) * spacingFrames;
        if (positionHistory.Count > requiredHistory)
            positionHistory.RemoveRange(requiredHistory, positionHistory.Count - requiredHistory);

        // move each trail element to a delayed position; use (i+1) so first element is behind head
        for (int i = 0; i < trail.Count; i++)
        {
            int index = Mathf.Min((i + 1) * spacingFrames, positionHistory.Count - 1);
            trail[i].position = Vector3.Lerp(
                trail[i].position,
                positionHistory[index],
                Time.deltaTime * 15f
            );
        }
    }

    public void AddNumber(int value)
    {
        currentValue += value;
        UpdateVisual();
        RebuildChain();
    }

    void RebuildChain()
    {
        // Clear old
        foreach (Transform t in trail)
            Destroy(t.gameObject);

        trail.Clear();

        // Pre-fill positionHistory so trail starts behind head (samples going backward along forward)
        positionHistory.Clear();
        float spacingFactor = Mathf.Max(1f, followSpacing * 60f);
        int spacingFrames = Mathf.Max(1, Mathf.RoundToInt(spacingFactor));
        int historyCount = Mathf.Max(1, (currentValue + 3) * spacingFrames);

        for (int j = 0; j < historyCount; j++)
        {
            // approximate past positions by moving backwards along forward vector
            positionHistory.Add(transform.position - transform.forward * followSpacing * j);
        }

        // Create chain: head-1 down to 1
        // Add in order so trail[0] is the one closest behind the head
        for (int n = currentValue - 1; n >= 1; n--)
        {
            GameObject go = Instantiate(trailPrefab, trailParent);
            go.GetComponent<TrailNumber>().SetValue(n);

            // initialize position to corresponding history sample so it starts behind the head
            int idx = trail.Count; // new element will be at this index after adding
            int historyIndex = Mathf.Min((idx + 1) * spacingFrames, positionHistory.Count - 1);
            go.transform.position = positionHistory[historyIndex];

            trail.Add(go.transform);
        }
    }

    void UpdateVisual()
    {
        numberText.text = currentValue.ToString();
    }

    public void RemoveTail(int count)
    {
        // clamp to available trail elements
        int remove = Mathf.Min(count, trail.Count);

        // reduce value but never below 1 (head must remain at least 1)
        currentValue = Mathf.Max(1, currentValue - remove);

        // Rebuild the chain to ensure trail count and displayed values match head value.
        // RebuildChain clears existing trail GameObjects and recreates them with correct values
        // and initialized positions, avoiding label mismatches.
        RebuildChain();

        UpdateVisual();
    }
}
