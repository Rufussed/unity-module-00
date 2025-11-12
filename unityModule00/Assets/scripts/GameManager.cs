using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Centralizes win/lose handling and scene reloads.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private float restartDelay = 2f;
    [SerializeField] private float levelCompleteDelay = 4f;

    private Coroutine restartRoutine;
    private int deathCount;
    private int reloadCount;

    private void Awake()
    {
        // Singleton pattern - only one GameManager persists across scenes
        // this means PlayerController script can use a hard reference like GameManager.Instance.TriggerGameOver()
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // Persist across scene reloads
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void TriggerGameOver()
    {
        deathCount++;
        Debug.Log($"Game Over (death #{deathCount})");
        ScheduleRestart(restartDelay);
    }

    public void TriggerLevelComplete()
    {
        Debug.Log("You made it!");
        ResetRunCounters();
        ScheduleRestart(levelCompleteDelay);
    }

    private void ScheduleRestart(float delay)
    {
        if (restartRoutine != null)
        {
            StopCoroutine(restartRoutine);
        }
        restartRoutine = StartCoroutine(RestartAfterDelay(delay)); // ensure only one restart timer runs
    }

    private IEnumerator RestartAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        reloadCount++;
        Debug.Log($"Play! (retry #{reloadCount})");
        ReloadCurrentScene();
        restartRoutine = null;
    }

    private void ReloadCurrentScene()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    private void ResetRunCounters()
    {
        deathCount = 0;
        reloadCount = 0;
    }
}
