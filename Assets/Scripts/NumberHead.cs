using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;

public class NumberHead : MonoBehaviour
{
    public int currentValue = 1;
    public TMP_Text numberText;
    public GameObject trailPrefab;
    public Transform trailParent;
    public ParticleSystem hitEffect;
    [Tooltip("Larger value = more space between segments")]
    public float followSpacing = 0.15f;

    [Tooltip("Max pooled trail objects kept (avoid unbounded growth)")]
    public int maxPoolSize = 500;

    [Header("Hit scale effect")]
    [Tooltip("Scale multiplier applied briefly on pickups / obstacle hit")]
    public float hitScale = 1.2f;
    [Tooltip("Total duration of the scale-up + scale-down animation (seconds). Uses unscaled time so it runs even if Time.timeScale==0).")]
    public float hitScaleDuration = 0.18f;

    private List<Transform> trail = new List<Transform>();
    private List<Vector3> positionHistory = new List<Vector3>();

    // simple pool of inactive trail GameObjects
    private Stack<GameObject> pool = new Stack<GameObject>();

    // coroutine handle for scaling so we can restart smoothly
    private Coroutine scaleRoutine;

    void Start()
    {
        UpdateVisual();
        // ensure at least minimal history so trail doesn't overlap on spawn
        EnsureHistory(Mathf.Max(1, Mathf.RoundToInt(followSpacing * 60f) * (currentValue + 3)));
        RebuildChain(); // create initial trail
    }

    void Update()
    {
        // stop trail updates when level complete or failed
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

        // play hit / pickup scale effect
        PlayHitScale();
        if (hitEffect != null)
        {
            hitEffect.transform.gameObject.SetActive(true);
            hitEffect.Play();
        }

    }

    void RebuildChain()
    {
        // desired number of trail elements (head-1 .. 1)
        int desiredCount = Mathf.Max(0, currentValue - 1);

        // ensure we have enough history for the desired trail count
        float spacingFactor = Mathf.Max(1f, followSpacing * 60f);
        int spacingFrames = Mathf.Max(1, Mathf.RoundToInt(spacingFactor));
        int historyNeeded = Mathf.Max(1, (desiredCount + 3) * spacingFrames);
        EnsureHistory(historyNeeded);

        // If we have fewer trail objects than needed, create/borrow from pool
        if (desiredCount > trail.Count)
        {
            for (int i = trail.Count; i < desiredCount; i++)
            {
                GameObject go = GetFromPool();
                TrailNumber tn = go.GetComponent<TrailNumber>();
                if (tn != null)
                {
                    int value = currentValue - (i + 1); // trail[0] = head-1, trail[1] = head-2, ...
                    tn.SetValue(Mathf.Max(0, value));
                }

                // initialize position to corresponding history sample so it starts behind the head
                int historyIndex = Mathf.Min((i + 1) * spacingFrames, positionHistory.Count - 1);
                go.transform.position = positionHistory[historyIndex];

                trail.Add(go.transform);
            }
        }
        // If we have more trail objects than needed, return extras to pool
        else if (desiredCount < trail.Count)
        {
            for (int i = trail.Count - 1; i >= desiredCount; i--)
            {
                ReturnToPool(trail[i].gameObject);
                trail.RemoveAt(i);
            }
        }

        // Update values for all trail elements (value could change after pickups)
        for (int i = 0; i < trail.Count; i++)
        {
            TrailNumber tn = trail[i].GetComponent<TrailNumber>();
            if (tn != null)
            {
                int value = currentValue - (i + 1);
                tn.SetValue(Mathf.Max(0, value));
            }
        }
    }

    void EnsureHistory(int count)
    {
        if (positionHistory.Count >= count) return;

        // If history is empty, approximate past positions along -forward
        if (positionHistory.Count == 0)
        {
            for (int j = 0; j < count; j++)
            {
                positionHistory.Add(transform.position - transform.forward * followSpacing * j);
            }
        }
        else
        {
            // extend existing history by repeating the last known position
            Vector3 last = positionHistory[positionHistory.Count - 1];
            while (positionHistory.Count < count)
                positionHistory.Add(last);
        }
    }

    GameObject GetFromPool()
    {
        GameObject go;
        if (pool.Count > 0)
        {
            go = pool.Pop();
            go.SetActive(true);
            go.transform.SetParent(trailParent, false);
        }
        else
        {
            go = Instantiate(trailPrefab, trailParent);
        }
        return go;
    }

    void ReturnToPool(GameObject go)
    {
        if (pool.Count < maxPoolSize)
        {
            go.SetActive(false);
            go.transform.SetParent(trailParent, false);
            pool.Push(go);
        }
        else
        {
            // too many pooled objects: destroy to keep memory bounded
            Destroy(go);
        }
    }

    void UpdateVisual()
    {
        // show 0 if value drops below zero to avoid negative display
        numberText.text = Mathf.Max(0, currentValue).ToString();
    }

    public void RemoveTail(int count)
    {
        if (count <= 0) return;

        // decrease head value by full count (obstacle reduces value even if not enough tail segments exist)
        currentValue -= count;

        // play hit / obstacle scale effect
        PlayHitScale();
        if (hitEffect != null)
        {
            hitEffect.transform.gameObject.SetActive(true);
            hitEffect.Play();
        }
        // visually remove up to available trail GameObjects
        int remove = Mathf.Min(count, trail.Count);
        for (int i = 0; i < remove; i++)
        {
            int last = trail.Count - 1;
            ReturnToPool(trail[last].gameObject);
            trail.RemoveAt(last);
        }

        // rebuild/update chain values (light operation now using pool)
        RebuildChain();
        UpdateVisual();

        // If head value dropped below 1 -> level failed
        if (currentValue < 1)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnLevelFail();
            else
                Time.timeScale = 0f; // fallback
        }
    }

    void PlayHitScale()
    {
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(HitScaleRoutine());
    }

    IEnumerator HitScaleRoutine()
    {
        Vector3 original = transform.localScale;
        Vector3 target = original * hitScale;

        float half = hitScaleDuration * 0.5f;
        if (half <= 0f)
        {
            transform.localScale = original;
            yield break;
        }

        float t = 0f;
        // scale up (use unscaled time so effect runs if timescale is 0)
        while (t < half)
        {
            transform.localScale = Vector3.Lerp(original, target, t / half);
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        transform.localScale = target;

        // scale down
        t = 0f;
        float down = hitScaleDuration - half;
        if (down <= 0f)
        {
            transform.localScale = original;
            yield break;
        }
        while (t < down)
        {
            transform.localScale = Vector3.Lerp(target, original, t / down);
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        transform.localScale = original;
        scaleRoutine = null;
    }
}
