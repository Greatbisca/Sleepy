using UnityEngine;

public class AnalogClock : MonoBehaviour
{
    public ClockManager clockManager; 
    public NewAlarmClock alarmClock;
    public Transform hourHand;
    public Transform minuteHand;
 //   public int checkpointInterval = 30;
 //   public float animationDuration = 10f;
    public Animator alarmAnimator;
    public float animationSpeed = 1f;
    
    private Quaternion hourBaseRotation;
    private Quaternion minuteBaseRotation;
    // int previousMinuteOfDay = -1;
    private const string idleStateName = "Idle";
   
    private void Start()        
    {
        if (hourHand != null) hourBaseRotation = hourHand.localRotation;
        if (minuteHand != null) minuteBaseRotation = minuteHand.localRotation;
    }
    
    private void Update()
    {
        if (clockManager == null) return;
        UpdateClockHands();
        UpdateCheckpoints();
    }
    private void UpdateClockHands()
    {
        if (hourHand == null || minuteHand == null)
            return;

        float minuteProgress = clockManager.GetMinuteProgress();
        float totalMinutes = clockManager.CurrentMinute + minuteProgress;

        float minuteAngle = totalMinutes * 6f;

        float hourAngle = (clockManager.CurrentHour % 12) * 30f + totalMinutes * 0.5f;

        minuteHand.localRotation = hourBaseRotation * Quaternion.Euler(0f, 0f, minuteAngle);

        hourHand.localRotation = hourBaseRotation * Quaternion.Euler(0f, 0f, hourAngle);
    }
    
    private void UpdateCheckpoints()
    {   if (alarmClock.IsRinging)
        {
            StartAlarmAnimation();
        }
        else
        {
            StopAlarmAnimation();
        }
        /*if (checkpointInterval <= 0) return;

        int currentMinuteOfDay = clockManager.CurrentHour * 60 + 
                                 clockManager.CurrentMinute;

        if (previousMinuteOfDay == -1)
        {
            previousMinuteOfDay = currentMinuteOfDay;
            return;
        }

        if (currentMinuteOfDay != previousMinuteOfDay)
        {
            previousMinuteOfDay = currentMinuteOfDay;
            if (currentMinuteOfDay % checkpointInterval == 0)
            {
                StartAlarmAnimation();
            }
            else
            {
                StopAlarmAnimation();
            }
        }*/ 
    }
    
    private void StartAlarmAnimation()
    {
        if (alarmAnimator == null) return;
        alarmAnimator.speed = animationSpeed;

       alarmAnimator.CrossFade("Alarm", 0.25f);
    }
    
    private void StopAlarmAnimation()
    {
        if (alarmAnimator == null)
            return;
        alarmAnimator.CrossFade(idleStateName, 0.25f);
    }
}
