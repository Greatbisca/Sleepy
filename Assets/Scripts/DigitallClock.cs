
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class DigitalClock : MonoBehaviour
{
    public ClockManager clockManager;
    public TextMeshPro timeText;

    public GameObject alarmOverlay;
    public int checkpointInterval = 30;
    public float animationDuration = 10f;
   

    public TextMeshPro checkpointText;

    private int previousMinuteOfDay = -1;

    private float overlayTimer = 0f;

    private bool overlayActive = false;
    private bool isTextLocked = false;
    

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
        UpdateOverlay();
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
        if (checkpointInterval <= 0)
            return;

        int currentMinuteOfDay =
            clockManager.CurrentHour * 60 +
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
                RecordCheckpoint();
                ShowOverlay();
            }
        }
    }

    private void RecordCheckpoint()
    {
        if (checkpointText == null)
            return;

        if (isTextLocked)
            return;

        string currentTime = string.Format(
            "{0:00}:{1:00}",
            clockManager.CurrentHour,
            clockManager.CurrentMinute
        );

        checkpointText.text += currentTime + "\n";
    }
    
    private void ShowOverlay()
    {
        if (alarmOverlay != null)
        {
            alarmOverlay.SetActive(true);
            overlayActive = true;
            overlayTimer = 0f;
            LockCurrentText();
        }

    }

    private void UpdateOverlay()
    {
        if (!overlayActive)
            return;

        overlayTimer += Time.deltaTime;

        if (overlayTimer >= animationDuration)
            HideOverlay();
    }

    private void HideOverlay()
    {
        if (alarmOverlay != null)
            alarmOverlay.SetActive(false);

        overlayActive = false;
        overlayTimer = 0f;
        UnlockText();
    }
    
    
    public void LockCurrentText()
    {
        isTextLocked = true;
    }

    public void UnlockText()
    {
        isTextLocked = false;
    }
    public void ClearCheckpoints()
    {
        if (checkpointText != null)
            checkpointText.text = "";

        isTextLocked = false;
    }

    public void ResetAlarm()
    {
        HideOverlay();
    }
}
