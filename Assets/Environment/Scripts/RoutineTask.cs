using UnityEngine;

// Put this on any object the player has to hold E on to finish a morning task
// (toothbrush, coffee machine, keys...). It needs a collider.
public class RoutineTask : MonoBehaviour, IHoldInteractable
{
    [SerializeField] string title = "Brush teeth";
    [SerializeField] float holdSeconds = 4f;
    [Tooltip("The sleepier you are, the longer it takes. 0.5 = up to 50% longer when fully asleep.")]
    [SerializeField] float slowerWhenSleepy = 0.5f;
    [SerializeField, Range(0f, 1f)] float sleepinessRelief = 0.15f;

    [Header("Unlocking")]
    [Tooltip("0 = available from the start. 1 = unlocks once every stage 0 task is done, 2 = once stages 0 and 1 are done, and so on. Locked tasks stay hidden from the list.")]
    [SerializeField, Min(0)] int stage;
    [Tooltip("Also stay locked until every alarm in the AlarmSequence has been turned off.")]
    [SerializeField] bool needsAlarmsOff;

    public string Title => title;
    public int Stage => stage;
    public bool IsDone { get; private set; }

    // Other scripts can react when the task is finished (e.g. the breakfast scene).
    public event System.Action Completed;

    // Fired when the task is made new again (the nightmare starts or ends), so props can go back to how they were.
    public event System.Action TaskReset;

    // Fired every frame the player looks at the task: hold progress 0-1, and whether E is down.
    public event System.Action<float, bool> HoldChanged;

    // Another script can hold this task back (e.g. 'Go to work' waits until breakfast is completely over).
    public bool HeldBack { get; set; }

    public bool IsLocked
    {
        get
        {
            if (HeldBack) return true;
            if (TaskList.Instance != null && !TaskList.Instance.EarlierStagesDone(stage)) return true;
            if (needsAlarmsOff && AlarmSequence.Instance != null && !AlarmSequence.Instance.AllOff) return true;
            return false;
        }
    }

    public bool CanInteract => !IsDone && !IsLocked;

    public void HoldProgress(float progress, bool pressing) => HoldChanged?.Invoke(progress, pressing);

    public float HoldSeconds
    {
        get
        {
            float sleepy = Sleepiness.Instance != null ? Sleepiness.Instance.Value : 0f;
            return holdSeconds * (1f + slowerWhenSleepy * sleepy);
        }
    }

    void Start()
    {
        if (TaskList.Instance != null) TaskList.Instance.Register(this);
    }

    // Makes the task new again: not done, available to do once more.
    public void ResetTask()
    {
        IsDone = false;
        TaskReset?.Invoke();
    }

    // Called by the Interactor when the hold bar is full.
    public void Interact()
    {
        if (IsDone) return;
        IsDone = true;

        if (TaskList.Instance != null) TaskList.Instance.Complete(this);
        if (Sleepiness.Instance != null) Sleepiness.Instance.Reduce(sleepinessRelief);

        Completed?.Invoke();
    }
}