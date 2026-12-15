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

    [Tooltip("Tick for 'Leave house and go to work': hidden and locked until every other task is done.")]
    [SerializeField] bool finalTask;

    public string Title => title;
    public bool IsFinal => finalTask;
    public bool IsDone { get; private set; }

    // Other scripts can react when the task is finished (e.g. the breakfast scene).
    public event System.Action Completed;

    public bool CanInteract =>
        !IsDone && (!finalTask || TaskList.Instance == null || TaskList.Instance.Pending <= 1);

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