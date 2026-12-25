using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartButton : MonoBehaviour
{
    [Header("Сцена для перезапуска")]
    public string restartSceneName = "Beginning";

    public void RestartGame()
    {
        SceneManager.LoadScene(restartSceneName);
    }
}