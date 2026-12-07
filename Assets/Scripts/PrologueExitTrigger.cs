using UnityEngine;

public class PrologueExitTrigger : MonoBehaviour
{
    [SerializeField] PrologueStoryController storyController;
    [SerializeField] bool returnToFoodShop;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out SideScrollerPlayerController _))
            return;

        if (returnToFoodShop)
            storyController.TryReturnToFoodShop();
        else
            storyController.TryLeaveChapter();
    }
}
