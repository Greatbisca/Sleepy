using UnityEngine;

// Put this on the elevator (it needs a collider). Press E to leave.
// In the normal morning it works once the "Go to work" task has appeared (every other task is done),
// and it ends the game. In the nightmare, it can be used at any time, and the player ends up in the office instead.
public class LeaveHouse : MonoBehaviour, IInteractable
{
    [Tooltip("Plays the ending (normal morning).")]
    [SerializeField] EndingSequence ending;
    [Tooltip("The jump to the office (nightmare). Set its Delay After Trigger low, like 0.3.")]
    [SerializeField] SpaceSwap nightmareJump;
    [Tooltip("Starts another morning when the player leaves before the nightmare has happened. " +
             "Leave empty to go straight to the ending.")]
    [SerializeField] NewDay newDay;
    [Tooltip("The 'Go to work' task: an empty object with a RoutineTask (no collider) and the highest Stage. " +
             "It appears in the list when everything else is done, and it is ticked off when the player uses the elevator. " +
             "Leave empty to just require every task to be done.")]
    [SerializeField] RoutineTask goToWork;

    bool Nightmare => GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

    public bool CanInteract
    {
        get
        {
            if (Nightmare) return true;
            if (goToWork != null) return !goToWork.IsDone && !goToWork.IsLocked;
            return TaskList.Instance == null || TaskList.Instance.Pending == 0;
        }
    }

    public void Interact()
    {
        if (Nightmare)
        {
            if (nightmareJump != null) nightmareJump.Run();
        }
        else if (ending != null || newDay != null)
        {
            if (goToWork != null) goToWork.Interact();   // crosses "Go to work" out

            // Before the nightmare: just another day. After it: the real ending.
            bool anotherDay = newDay != null && GameFlow.Instance != null && !GameFlow.Instance.NightmareHappened;
            if (anotherDay) newDay.Run();
            else if (ending != null) ending.Run();
        }
    }
}