using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Header("Выберите действие")]
    public string sceneToLoad;
    public bool loadNextScene = false;
    public bool quitGame = false;

    public void DoAction()
    {
        if (quitGame)
        {
            Debug.Log("Выход из игры...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(); // закроет игру при сборке
#endif
            return;
        }

        if (loadNextScene)
        {
            int currentIndex = SceneManager.GetActiveScene().buildIndex;
            SceneManager.LoadScene(currentIndex + 1);
            return;
        }

        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            SceneManager.LoadScene(sceneToLoad);
        }
        else
        {
            Debug.LogWarning("Имя сцены не указано для " + gameObject.name);
        }
    }
}