using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class DigitalClock : MonoBehaviour
{
    public ClockManager clockManager;
    public NewAlarmClock alarmClock;
    public TextMeshPro timeText;

    public GameObject alarmOverlay;
    public TextMeshPro checkpointText;
    

    private void Start()
    {
        if (alarmOverlay != null)
            alarmOverlay.SetActive(false);
    }

    private void Update()
    {
        if (clockManager == null)
            return;

        UpdateDisplay();
        UpdateCheckpoints();
    }

    private void UpdateDisplay()
    {
        if (timeText == null)
            return;

        timeText.text = string.Format(
            "{0:00}:{1:00}",
            clockManager.CurrentHour,
            clockManager.CurrentMinute
        );
    }

    private void UpdateCheckpoints()
    {
        if (alarmClock.IsRinging)
        {
            ShowAlarm();
        }
        else
        {
            HideAlarm();
        }
    }


    private void ShowAlarm()
    {      
        if (alarmOverlay.activeSelf)
            return;
        
        if (checkpointText == null)
            return;

        string currentTime = string.Format(
            "{0:00}:{1:00}",
            clockManager.CurrentHour,
            clockManager.CurrentMinute
        );
        checkpointText.text = currentTime;
        if (alarmOverlay != null)
        {
            alarmOverlay.SetActive(true);
        }
    }

    private void HideAlarm()
    {
        if (alarmOverlay != null)
            alarmOverlay.SetActive(false);
    }
}