using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to any GameObject (e.g. your Exit button), then hook LoadScene
// up to the button's OnClick event and type the scene name in the Inspector.
public class SceneLoader : MonoBehaviour
{
    [Tooltip("Exact name of the scene to load, as shown in Build Settings")]
    public string sceneName = "PrologueDungeon";

    // Called from the button's OnClick with the sceneName field above
    public void LoadScene()
    {
        SceneManager.LoadScene(sceneName);
    }

    // Optional: call this from OnClick if you'd rather type the name there
    public void LoadSceneByName(string name)
    {
        SceneManager.LoadScene(name);
    }
}