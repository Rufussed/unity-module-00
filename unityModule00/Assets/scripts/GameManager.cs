using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        QueueRestart(restartDelay);
    }

    public void TriggerLevelComplete()
    {
        Debug.Log("You made it!");
        //reset counters
        deathCount = 0;
        reloadCount = 0;
        QueueRestart(levelCompleteDelay);
    }

    private void QueueRestart(float delay)
    {
        if (restartRoutine != null)
        {
            StopCoroutine(restartRoutine);
        }
        restartRoutine = StartCoroutine(RestartAfterDelay(delay));
    }

    private IEnumerator RestartAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        reloadCount++;
        Debug.Log($"Play! (retry #{reloadCount})");
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
        restartRoutine = null;
    }
}
