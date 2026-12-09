using UnityEngine;

public class PrologueExitTrigger : MonoBehaviour
{
    [SerializeField] PrologueStoryController storyController;
    [SerializeField] bool returnToFoodShop;

    // Ignore the player right after the scene loads, so arriving inside this exit
    // doesn't send them straight back out. Walk out and back in to use it.
    const float ArrivalGrace = 0.75f;
    float readyTime;

    void Start() => readyTime = Time.time + ArrivalGrace;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time < readyTime || !other.TryGetComponent(out SideScrollerPlayerController _))
            return;

        if (returnToFoodShop)
            storyController.TryReturnToFoodShop();
        else
            storyController.TryLeaveChapter();
    }
}