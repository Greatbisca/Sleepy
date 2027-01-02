using UnityEngine;

// Put this on each alarm clock (needs an Audio Source on it, with Play On Awake turned OFF).
// Alarms don't ring by themselves: the AlarmSequence tells each one when to start.
[RequireComponent(typeof(AudioSource))]
public class AlarmClock : MonoBehaviour, IInteractable
{
    static int ringingCount;
    public static bool AnyRinging => ringingCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => ringingCount = 0;

    [SerializeField, Range(0f, 1f)] float sleepinessAfterTurnOff = 0f;   // 0 = fully awake again

    [Header("Visibility (for the nightmare alarms)")]
    [Tooltip("The clock can't be seen until it starts ringing, then it appears.")]
    [SerializeField] bool hiddenUntilRinging;
    [Tooltip("Off = the clock stays visible after it has been turned off. On = it disappears again.")]
    [SerializeField] bool hideWhenTurnedOff;

    Renderer[] renderers;

    void SetVisible(bool visible)
    {
        if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
            if (r != null) r.enabled = visible;
    }

    public bool IsRinging { get; private set; }
    public float TimeRinging { get; private set; }

    // The "E" prompt only shows while this alarm is ringing.
    public bool CanInteract => IsRinging;

    // Other scripts can react when the player turns this alarm off (e.g. the swap to the office).
    public event System.Action TurnedOff;

    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
    }

    void Start()
    {
        if (hiddenUntilRinging && !IsRinging) SetVisible(false);

        // Safety net in case Play On Awake was left on.
        if (!IsRinging && source.isPlaying) source.Stop();
    }

    void Update()
    {
        if (IsRinging) TimeRinging += Time.deltaTime;
    }

    // Switched off while ringing (the nightmare takes over): stop cleanly,
    // so nothing stays "ringing" and the sleepiness doesn't keep doubling.
    void OnDisable()
    {
        if (!IsRinging) return;

        IsRinging = false;
        ringingCount--;
        if (source != null) source.Stop();
    }

    // Stops ringing without any of the "player turned it off" effects (used when a new day starts).
    public void ResetAlarm()
    {
        if (hiddenUntilRinging) SetVisible(false);
        if (!IsRinging) return;

        IsRinging = false;
        ringingCount--;
        if (source != null) source.Stop();
    }

    public void StartRinging()
    {
        if (IsRinging) return;

        if (hiddenUntilRinging) SetVisible(true);

        IsRinging = true;
        TimeRinging = 0f;
        ringingCount++;
        source.Play();
    }

    public void Interact()
    {
        if (!IsRinging) return;

        IsRinging = false;
        ringingCount--;
        source.Stop();

        if (Sleepiness.Instance != null)
            Sleepiness.Instance.SetTo(sleepinessAfterTurnOff);

        if (hiddenUntilRinging && hideWhenTurnedOff) SetVisible(false);

        TurnedOff?.Invoke();
    }
}