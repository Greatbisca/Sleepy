
using TMPro;
using UnityEngine;

public class ClockTime : MonoBehaviour
{
    [Header("Clock References")]
    public ClockManager clockManager;
    public TextMeshPro timeText;
    public Transform hourHand;
    public Transform minuteHand;

    [Header("Alarm Settings")]
    public GameObject alarmOverlay;
    public TextMeshPro overlayTimeText;
    public int checkpointInterval = 30;
    public float overlayDuration = 5f;

    [Header("Checkpoint Text")]
    public TextMeshPro checkpointText;
    public bool enableTextLock = false;

    [Header("Checkpoint Animator")]
    public Animator checkpointAnimator;
    public float animationSpeed = 1f;

    [Header("Clock Hand Rotation")]
    public float angleY = 0f;
    public float angleZ = 0f;

    private Quaternion hourBaseRotation;
    private Quaternion minuteBaseRotation;

    private int previousMinuteOfDay = -1;

    private float overlayTimer = 0f;

    private bool overlayActive = false;
    private bool isTextLocked = false;

    private bool rotateRight = true;

    private void Start()
    {
        if (hourHand != null)
            hourBaseRotation = hourHand.localRotation;

        if (minuteHand != null)
            minuteBaseRotation = minuteHand.localRotation;

        if (alarmOverlay != null)
            alarmOverlay.SetActive(false);
    }

    private void Update()
    {
        if (clockManager == null)
            return;

        UpdateDisplay();
        UpdateClockHands();
        UpdateCheckpoints();
        UpdateOverlay();
    }

    // Updates the main clock text.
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

    // Updates the clock hands.
    private void UpdateClockHands()
    {
        if (hourHand == null || minuteHand == null)
            return;

        float minuteProgress = clockManager.GetMinuteProgress();
        float totalMinutes = clockManager.CurrentMinute + minuteProgress;

        float minuteAngle = totalMinutes * 6f;

        float hourAngle =
            (clockManager.CurrentHour % 12) * 30f
            + totalMinutes * 0.5f;

        minuteHand.localRotation =
            hourBaseRotation *
            Quaternion.Euler(angleY, -minuteAngle, angleZ);

        hourHand.localRotation =
            hourBaseRotation *
            Quaternion.Euler(angleY, -hourAngle, angleZ);
    }

    // Checks whether a checkpoint has been reached.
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

    // Records the current in-game time.
    private void RecordCheckpoint()
    {
        if (checkpointText == null)
            return;

        if (enableTextLock && isTextLocked)
            return;

        string currentTime = string.Format(
            "{0:00}:{1:00}",
            clockManager.CurrentHour,
            clockManager.CurrentMinute
        );

        checkpointText.text += currentTime + "\n";
    }

    // Shows the overlay and freezes its displayed time.
    private void ShowOverlay()
    {
        if (overlayTimeText != null)
        {
            overlayTimeText.text = string.Format(
                "{0:00}:{1:00}",
                clockManager.CurrentHour,
                clockManager.CurrentMinute
            );
        }

        if (alarmOverlay != null)
        {
            alarmOverlay.SetActive(true);
            overlayActive = true;
            overlayTimer = 0f;
        }

        StartCheckpointAnimation();
    }

    // Hides the overlay after the configured duration.
    private void UpdateOverlay()
    {
        if (!overlayActive)
            return;

        overlayTimer += Time.deltaTime;

        if (overlayTimer >= overlayDuration)
            HideOverlay();
    }

    private void HideOverlay()
    {
        if (alarmOverlay != null)
            alarmOverlay.SetActive(false);

        overlayActive = false;
        overlayTimer = 0f;
    }

    // Alternates between the two Animator triggers.
    private void StartCheckpointAnimation()
    {
        if (checkpointAnimator == null)
            return;

        // Control animation playback speed
        checkpointAnimator.speed = animationSpeed;

        // Play only when a checkpoint is reached
        if (rotateRight)
            checkpointAnimator.SetTrigger("RotateRight");
        else
            checkpointAnimator.SetTrigger("RotateLeft");

        rotateRight = !rotateRight;
    }

    // Locks future checkpoint recording.
    public void LockCurrentText()
    {
        if (!enableTextLock)
            return;

        isTextLocked = true;
    }

    // Allows checkpoint recording again.
    public void UnlockText()
    {
        isTextLocked = false;
    }

    // Clears all recorded checkpoints.
    public void ClearCheckpoints()
    {
        if (checkpointText != null)
            checkpointText.text = "";

        isTextLocked = false;
    }

    // Manually resets the alarm.
    public void ResetAlarm()
    {
        HideOverlay();
    }
}
