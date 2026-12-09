using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on any GameObject in your CardGame scene.
// Call OnBattleWon() from your game logic when the player wins,
// and OnBattleLost() when they lose.
public class BattleEndHandler : MonoBehaviour
{
    [Tooltip("Scene that holds your level map (must be in the Scene List)")]
    public string mapSceneName = "PrologueDungeon";

    public void OnBattleWon()
    {
        LevelProgress.CompleteCurrentLevel(); // unlocks the next level
        BackToMap();
    }

    // Use this for losing, and for your Exit button too
    public void OnBattleLost()
    {
        BackToMap(); // nothing unlocked
    }

    void BackToMap()
    {
        LevelProgress.ReturningFromBattle = true; // map opens automatically
        SceneManager.LoadScene(mapSceneName);
    }
}
