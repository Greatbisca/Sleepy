using UnityEngine;
using System;

public class ClockManager : MonoBehaviour
{
    public int speed = 1;
    public int startingHour = 7;
    public int startingMinute = 0;
    public float secondsPerGameMinute = 1f;

    public int CurrentHour { get; private set; }
    public int CurrentMinute { get; private set; }

    private float timer;

    private void Start()
    {
        CurrentHour = startingHour;
        CurrentMinute = startingMinute;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer >= secondsPerGameMinute)
        {
            timer -= secondsPerGameMinute;
            AdvanceMinute();
        }
    }

    private void AdvanceMinute()
    {
        CurrentMinute++;

        if (CurrentMinute >= 60)
        {
            CurrentMinute = 0;
            CurrentHour++;

            if (CurrentHour >= 24)
                CurrentHour = 0;
        }
    }
    
    
    public float GetMinuteProgress()
    {
        return timer / secondsPerGameMinute;
    }

}