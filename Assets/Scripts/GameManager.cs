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
    [Header("UI Panels")]
    public GameObject StartGamePanel;   // assign in inspector
    public GameObject LevelCompletePanel; // assign in inspector
    public GameObject LevelFailedPanel;   // assign in inspector

    // New flag to indicate level finished (success or fail)
    [HideInInspector]
    public bool levelComplete = false;

    // Add this flag
    [HideInInspector]
    public bool gameStarted = false;

    // When true, the next scene load should skip showing the start panel and not pause time.
    private static bool skipStartPanelOnLoad = false;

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

        // Only pause the game if there is a start panel to show and we are not skipping it.
        if (skipStartPanelOnLoad)
        {
            // previous request asked to skip showing the start UI on the next load:
            gameStarted = true;
            if (StartGamePanel != null)
                StartGamePanel.SetActive(false);
            Time.timeScale = 1f;
            skipStartPanelOnLoad = false;
        }
        else if (StartGamePanel != null)
        {
            // Show the start UI and pause gameplay until the player presses Start.
            StartGamePanel.SetActive(true);
            gameStarted = false;
            Time.timeScale = 0f;
        }
        else
        {
            // No start panel assigned — do not change Time.timeScale here.
            gameStarted = true;
        }
    }

    // Call this from your Start button's OnClick event
    public void StartGame()
    {
        gameStarted = true;
        if (StartGamePanel != null)
            StartGamePanel.SetActive(false);

        // Resume gameplay if it was paused for the start panel.
        Time.timeScale = 1f;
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
        if (levelComplete) return; // already completed/failed
        levelComplete = true;

        // Show level complete UI
        if (LevelCompletePanel != null)
        {
            LevelCompletePanel.SetActive(true);
        }

        // pause only because we are showing a result UI
        Time.timeScale = 0f;
    }

    // Called when player fails (currentValue dropped below 1)
    public void OnLevelFail()
    {
        if (levelComplete) return; // already finished
        levelComplete = true;

        if (LevelFailedPanel != null)
        {
            LevelFailedPanel.SetActive(true);
        }

        // pause only because we are showing a result UI
        Time.timeScale = 0f;
    }

    // Hook this to your "Next Level" or "Retry" button (Button onClick)
    public void NextLevel()
    {
        // Request that the next scene load skip the start panel and not pause on Start.
        skipStartPanelOnLoad = true;

        // restore time and reset flag before reloading scene
        Time.timeScale = 1f;
        levelComplete = false;

        // reload current scene to spawn new random level
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}