using UnityEngine;

// Put this on the elevator (it needs a collider). Press E to leave.
// In the normal morning it works once the "Go to work" task has appeared (every other task is done),
// and it starts another morning ("Just another day."). In the nightmare, it can be used at any time,
// and the player ends up in the office instead.
public class LeaveHouse : MonoBehaviour, IInteractable
{
    [Tooltip("Only used if New Day is empty: plays the ending at the end of a normal morning.")]
    [SerializeField] EndingSequence ending;
    [Tooltip("The jump to the office (nightmare). Set its Delay After Trigger low, like 0.3.")]
    [SerializeField] SpaceSwap nightmareJump;
    [Tooltip("Starts another morning every time the player leaves in the normal morning.")]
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

            // Every normal morning ends with another one, until the player falls asleep and the nightmare starts.
            // (The game itself ends when the player is caught in the office.)
            if (newDay != null) newDay.Run();
            else if (ending != null) ending.Run();
        }
    }
}