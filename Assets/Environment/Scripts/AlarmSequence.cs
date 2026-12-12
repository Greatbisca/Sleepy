using System;
using System.Collections;
using UnityEngine;

// Put this on an empty object (e.g. "Alarms") and drag the alarm clocks in, in order.
// The first alarm rings at the start. Each next one rings a set time after the
// previous one has been turned off.
public class AlarmSequence : MonoBehaviour
{
    [SerializeField] AlarmClock[] alarms;
    [SerializeField] float secondsBetweenAlarms = 25f;

    public bool AllOff { get; private set; }
    public event Action AllAlarmsOff;

    void Start()
    {
        if (alarms == null || alarms.Length == 0)
        {
            Debug.LogWarning("AlarmSequence: no alarms assigned.");
            return;
        }

        StartCoroutine(Run());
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