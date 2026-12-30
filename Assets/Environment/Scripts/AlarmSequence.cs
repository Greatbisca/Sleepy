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

    public bool AllOff { get; private set; }
    public event Action AllAlarmsOff;

    void Awake()
    {
        // A second sequence (the nightmare alarms) must not replace the main one.
        if (Instance == null || !Instance.isActiveAndEnabled) Instance = this;
    }

    bool started;

    void Start()
    {
        started = true;
        AllOff = false;

        if (alarms == null || alarms.Length == 0)
        {
            Debug.LogWarning("AlarmSequence: no alarms assigned.");
            AllOff = true;   // nothing to wait for, so nothing should stay locked
            return;
        }

        StartCoroutine(Run());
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
    }

    IEnumerator Run()
    {
        for (int i = 0; i < alarms.Length; i++)
        {
            alarms[i].StartRinging();

            // Wait until the player finds it and turns it off.
            while (alarms[i].IsRinging) yield return null;

            if (i < alarms.Length - 1)
                yield return new WaitForSeconds(secondsBetweenAlarms);
        }

        AllOff = true;
        AllAlarmsOff?.Invoke();
    }
}