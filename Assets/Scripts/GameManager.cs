using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [Header("Prefabs")]
    public GameObject numberPrefab;     // prefab that contains NumberPickup
    public GameObject obstaclePrefab;   // prefab that contains Obstacle
    public GameObject finishPrefab;

    [Header("Spawn layout")]
    public Transform spawnParent;       // optional parent for spawned objects
    public Transform playerTransform;   // optional reference to player to spawn relative to
    public float startOffsetZ = 10f;    // distance in front of player (or world origin) to start spawning
    public int itemCount = 30;          // total number of numbers+obstacles
    public float spacing = 4f;          // distance between spawn rows along forward (Z)
    public float pathWidth = 4f;        // total horizontal width where items can spawn
    public float spawnY = 0.5f;         // Y position for spawned objects

    [Header("Probability & values")]
    [Range(0f, 1f)]
    public float obstacleProbability = 0.25f; // chance a spawn is an obstacle
    public int numberMin = 2;
    public int numberMax = 8;
    public int obstacleMin = 1;         // obstacle will remove between obstacleMin..obstacleMax segments
    public int obstacleMax = 3;

    [Header("Tuning")]
    public float finishExtraOffset = 6f; // extra gap before finish point

    public GameObject LevelCompletePanel; // assign in inspector

    // New flag to indicate level finished
    [HideInInspector]
    public bool levelComplete = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    void Start()
    {
        SpawnLevel();
    }

    public void SpawnLevel()
    {
        if (numberPrefab == null || obstaclePrefab == null || finishPrefab == null)
        {
            Debug.LogError("GameManager: one or more prefabs are not assigned.");
            return;
        }

        float baseZ = 0f;
        if (playerTransform != null)
            baseZ = playerTransform.position.z;

        float startZ = baseZ + startOffsetZ;

        // Clean up existing children under spawnParent if requested
        if (spawnParent != null)
        {
            // optional: clear existing children to avoid duplicate spawns when re-running
            for (int i = spawnParent.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(spawnParent.GetChild(i).gameObject);
            }
        }

        float halfWidth = pathWidth * 0.5f;
        float currentZ = startZ;

        for (int i = 0; i < itemCount; i++)
        {
            // choose X within path width (free movement, not lane-snapped)
            float x = Random.Range(-halfWidth, halfWidth);
            Vector3 pos = new Vector3(x, spawnY, currentZ);

            // decide spawn type
            bool spawnObstacle = Random.value < obstacleProbability;

            if (spawnObstacle)
            {
                GameObject go = Instantiate(obstaclePrefab, pos, Quaternion.identity, spawnParent);
                // assign random removeCount if Obstacle component exists
                Obstacle obs = go.GetComponent<Obstacle>();
                if (obs != null)
                {
                    obs.removeCount = Random.Range(obstacleMin, obstacleMax + 1);
                    if (obs.text != null)
                        obs.text.text = "-" + obs.removeCount.ToString();
                }
            }
            else
            {
                GameObject go = Instantiate(numberPrefab, pos, Quaternion.identity, spawnParent);
                // assign random number value if NumberPickup component exists
                NumberPickup np = go.GetComponent<NumberPickup>();
                if (np != null)
                {
                    np.value = Random.Range(numberMin, numberMax + 1);
                    // ensure displayed text updates immediately (NumberPickup sets text in Start)
                    if (np.text != null)
                        np.text.text = np.value.ToString();
                }
            }

            currentZ += spacing;
        }

        // spawn finish point after all items
        Vector3 finishPos = new Vector3(0f, spawnY, currentZ + finishExtraOffset);
        GameObject finish = Instantiate(finishPrefab, finishPos, Quaternion.identity, spawnParent);
    }

    public void OnLevelComplete()
    {
        if (levelComplete) return; // already completed
        levelComplete = true;

        // Show level complete UI
        if (LevelCompletePanel != null)
        {
            LevelCompletePanel.SetActive(true);
        }

        // stop time so gameplay halts; UI still responds to clicks
        Time.timeScale = 0f;
    }

    // Hook this to your "Next Level" button (Button onClick)
    public void NextLevel()
    {
        // restore time and reset flag before reloading scene
        Time.timeScale = 1f;
        levelComplete = false;

        // reload current scene to spawn new random level
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}