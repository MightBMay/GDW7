using UnityEngine;

public class FindSceneManager : MonoBehaviour
{
    public void LoadSceneName(string sceneName)
    {
        if (SceneManagement.instance != null && sceneName != null)
        {
            SceneManagement.instance.LoadByString(sceneName);
        }
    }

    public void LoadSceneIndex(int sceneIndex)
    {
        if (SceneManagement.instance != null)
        {
            SceneManagement.instance.LoadByIndex(sceneIndex);
        }
    }

    public void FindAndQuit()
    {
        if (SceneManagement.instance != null)
        {
            SceneManagement.instance.QuitGame();
        }
    }
}
