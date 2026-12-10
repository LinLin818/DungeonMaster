using UnityEngine;


public class MainMenuController : MonoBehaviour
{
    [SerializeField] string gameSceneName = "Main";

    // START button: pick a save profile first (ProfileMenu then continues it or starts a new game).
    public void StartGame() => ProfileMenu.Open(gameSceneName);
}
