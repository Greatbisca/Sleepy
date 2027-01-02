using System;
using System.Collections;
using UnityEngine;

// Put this on an empty object (e.g. "Alarms") and drag the alarm clocks in, in order.
// The first alarm rings at the start. Each next one rings a set time after the
// previous one has been turned off.
// Don't put the flying clock in this list: the breakfast scene starts that one.
public class AlarmSequence : MonoBehaviour
{
    public static AlarmSequence Instance { get; private set; }

    [SerializeField] AlarmClock[] alarms;
    [SerializeField] float secondsBetweenAlarms = 25f;
    [Tooltip("Tick this on the NIGHTMARE alarms. The tasks that need the alarms off then wait for these in the nightmare, and the normal alarms stop when the nightmare starts.")]
    [SerializeField] bool nightmareAlarms;

    // While true no NEW alarm starts ringing (e.g. while he watches TV). Waiting alarms start after.
    public static bool Suspended;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Suspended = false;

    public bool AllOff { get; private set; }
    public event Action AllAlarmsOff;

    // The nightmare alarms take over when they appear; otherwise the first active sequence is the main one.
    void OnEnable()
    {
        if (nightmareAlarms || Instance == null || !Instance.isActiveAndEnabled) Instance = this;
    }

    void OnDestroy()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    // The normal alarms are over once the nightmare starts (even if they were still ringing).
    void OnPhaseChanged(GameFlow.Phase phase)
    {
        if (phase == GameFlow.Phase.Nightmare && !nightmareAlarms) Stop();
    }

    // If this sequence was the main one, hand over to another active sequence.
    void HandOver()
    {
        if (Instance != this) return;
        foreach (AlarmSequence other in FindObjectsByType<AlarmSequence>(FindObjectsSortMode.None))
            if (other != this && other.isActiveAndEnabled) { Instance = other; return; }
    }

    bool started;

    void Start()
    {
        started = true;
        AllOff = false;
        if (GameFlow.Instance != null && !nightmareAlarms) GameFlow.Instance.PhaseChanged += OnPhaseChanged;

        if (alarms == null || alarms.Length == 0)
        {
            Debug.LogWarning("AlarmSequence: no alarms assigned.");
            AllOff = true;   // nothing to wait for, so nothing should stay locked
            return;
        }

        StartCoroutine(Run());
    }

    // Stops everything for good: no alarm rings now, and none will ring later (the player has left).
    public void Stop()
    {
        StopAllCoroutines();

        if (alarms != null)
            foreach (AlarmClock a in alarms)
                if (a != null) a.ResetAlarm();

        AllOff = true;
        HandOver();
    }

    // A new day: everything stops, and the alarms start again from the first one.
    public void Restart()
    {
        StopAllCoroutines();

        if (alarms != null)
            foreach (AlarmClock a in alarms)
                if (a != null) a.ResetAlarm();

        AllOff = false;
        started = true;
        StartCoroutine(Run());
    }

    // Switched off before it finished (the nightmare takes over, or the other way round):
    // there is nothing left to wait for, so the tasks that need the alarms off don't stay locked.
    void OnDisable()
    {
        if (started && !AllOff) AllOff = true;
        HandOver();
    }

    IEnumerator Run()
    {
        for (int i = 0; i < alarms.Length; i++)
        {
            while (Suspended) yield return null;
            alarms[i].StartRinging();

            // Wait until the player finds it and turns it off.
            while (alarms[i].IsRinging) yield return null;

            if (i < alarms.Length - 1)
            {
                for (float t = 0f; t < secondsBetweenAlarms; )
                {
                    if (!Suspended) t += Time.deltaTime;   // the countdown waits while he watches TV
                    yield return null;
                }
            }
        }

        AllOff = true;
        AllAlarmsOff?.Invoke();
    }
}