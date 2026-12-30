using UnityEngine;

// Put this on the elevator (it needs a collider). Press E to leave.
// In the normal morning, it only works once every task is done, and it ends the game.
// In the nightmare, it can be used at any time, and the player ends up in the office instead.
public class LeaveHouse : MonoBehaviour, IInteractable
{
    [Tooltip("Plays the ending (normal morning).")]
    [SerializeField] EndingSequence ending;
    [Tooltip("The jump to the office (nightmare). Set its Delay After Trigger low, like 0.3.")]
    [SerializeField] SpaceSwap nightmareJump;

    bool Nightmare => GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

    public bool CanInteract
    {
        get
        {
            if (Nightmare) return true;
            return TaskList.Instance == null || TaskList.Instance.Pending == 0;
        }
    }

    public void Interact()
    {
        if (Nightmare)
        {
            if (nightmareJump != null) nightmareJump.Run();
        }
        else if (ending != null)
        {
            ending.Run();
        }
    }
}