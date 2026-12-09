using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] string gameSceneName = "Main";

    public void StartGame()
    {
        ProloguePurse.NewRun();
        SceneManager.LoadScene(gameSceneName);
    }
}
