
using UnityEngine;

// Put this on each alarm clock (needs an Audio Source on it, with Play On Awake turned OFF).
[RequireComponent(typeof(AudioSource))]
public class NewAlarmClock : MonoBehaviour, IInteractable
{
    static int ringingCount;
    public static bool AnyRinging => ringingCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => ringingCount = 0;

    [Header("Sleepiness Settings")]
    [SerializeField] float sleepinessStartDelay = 15f; // 1 minute
    [SerializeField] float sleepinessFullTime = 60f;  // 3 minutes

    public bool IsRinging { get; private set; }
    public float TimeRinging { get; private set; }

    public bool CanInteract => IsRinging;

    public event System.Action TurnedOff;

    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
    }

    void Start()
    {
        // Safety net in case Play On Awake was left on.
        if (!IsRinging && source.isPlaying)
            source.Stop();
    }

    void Update()
    {
        if (!IsRinging) return;

        TimeRinging += Time.deltaTime;

        // Only start increasing sleepiness after 1 minute.
        if (TimeRinging >= sleepinessStartDelay)
        {
            if (Sleepiness.Instance != null)
            {
                float sleepiness = Mathf.InverseLerp(
                    sleepinessStartDelay,
                    sleepinessFullTime,
                    TimeRinging
                );

                Sleepiness.Instance.SetTo(sleepiness);
            }
        }
    }

    void OnDisable()
    {
        if (!IsRinging) return;

        IsRinging = false;
        ringingCount--;

        if (source != null)
            source.Stop();
    }

    // Stops ringing without player interaction effects.
    public void ResetAlarm()
    {
        if (!IsRinging) return;

        IsRinging = false;
        ringingCount--;

        if (source != null)
            source.Stop();
    }

    public void StartRinging()
    {
        if (IsRinging) return;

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

        // Reset sleepiness when the player turns off the alarm.
        if (Sleepiness.Instance != null)
        {
            Sleepiness.Instance.SetTo(0f);
        }

        TurnedOff?.Invoke();
    }
}
