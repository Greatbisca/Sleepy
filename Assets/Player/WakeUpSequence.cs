using System.Collections;
using System.Reflection;
using StarterAssets;
using UnityEngine;

// Put this on PlayerCapsule.
// The game starts with the player lying in bed, eyes shut and the alarm ringing.
// Eyes open slowly, then (when the player tries to move, or after a while) the
// player sits up, stands, and gets control.
public class WakeUpSequence : MonoBehaviour
{
    [Header("Where the head starts")]
    [Tooltip("Empty object on the pillow. Its blue forward arrow should point at the ceiling.")]
    [SerializeField] Transform lyingPose;

    [Header("Timing (seconds)")]
    [SerializeField] float eyesClosedTime = 1.5f;
    [SerializeField] float eyesOpenTime = 4f;
    [SerializeField] float maxLieTime = 12f;     // gets up by itself after this long
    [SerializeField] float getUpTime = 3f;       // pillow to standing, in one move
    [SerializeField, Range(0f, 1f)] float blurWhileLying = 0.7f;  // blur left while lying in bed (1 = max)
    [SerializeField] float blurSettleTime = 2f;  // how long it takes to ease down to that level

    [Header("Message")]
    [Tooltip("Text shown on the black screen before the eyes open (also when waking up again after the pull to bed).")]
    [SerializeField] IntroMessage introMessage;
    [Tooltip("Optional: a different message for each morning. Element 0 = the first morning, element 1 = the second... " +
             "After the last one, the last one repeats. Empty = the message already on the Intro Message object.")]
    [SerializeField] string[] messagesByDay;
    [Tooltip("Shown every time he wakes up in the nightmare. Empty = the normal message.")]
    [SerializeField] string nightmareMessage = "";
    [Tooltip("Big title shown as you wake up (the name comes from the space you start in).")]
    [SerializeField] AreaTitle areaTitle;

    [Header("Sound")]
    [SerializeField] AudioClip getUpSound;       // sheets rustling, a sigh... played as the player gets up
    [SerializeField, Range(0f, 1f)] float getUpVolume = 0.8f;

    // The controller remembers how far up or down the player was looking and snaps the camera back to it
    // on the first mouse move. After waking up it must start level, so we reset that memory.
    static readonly FieldInfo pitchField =
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", BindingFlags.Instance | BindingFlags.NonPublic);

    FirstPersonController controller;
    StarterAssetsInputs inputs;
    SleepCamera sleepCamera;
    EyeBlink eyes;
    Sleepiness sleepiness;
    SleepEffects effects;
    Transform head;
    Vector3 standLocalPos;

    void Awake()
    {
        controller = GetComponent<FirstPersonController>();
        inputs = GetComponent<StarterAssetsInputs>();
        sleepCamera = GetComponent<SleepCamera>();
        eyes = GetComponent<EyeBlink>();
        sleepiness = GetComponent<Sleepiness>();
        effects = GetComponent<SleepEffects>();

        head = controller.CinemachineCameraTarget.transform;
        standLocalPos = head.localPosition;

        // No walking or looking until the player has gotten up.
        controller.enabled = false;

        // Sleepiness only starts rising once the player has control.
        if (sleepiness != null) sleepiness.Paused = true;
    }

    void Start()
    {
        if (lyingPose == null)
        {
            Debug.LogWarning("WakeUpSequence: no Lying Pose assigned, skipping the intro.");
            controller.enabled = true;
            if (sleepiness != null) sleepiness.Paused = false;
            if (TaskList.Instance != null) TaskList.Instance.Show();
            return;
        }

        StartCoroutine(Run());
    }

    void PlayGetUpSound()
    {
        var src = GetComponent<AudioSource>();
        if (getUpSound == null || src == null) return;

        src.pitch = 1f;
        src.PlayOneShot(getUpSound, getUpVolume);
    }

    // Plays the intro again: back in bed, eyes shut, sleepiness reset.
    // Fired every time he wakes up in bed again (new day, or after falling asleep): lights off, TV restarts...
    public static event System.Action WokeInBed;

    public void Replay()
    {
        WokeInBed?.Invoke();
        StopAllCoroutines();
        controller.enabled = false;

        if (sleepiness != null)
        {
            sleepiness.SetTo(0f);
            sleepiness.Paused = true;
        }

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // SleepCamera also moves the head, so pause it during the intro.
        if (sleepCamera != null) sleepCamera.enabled = false;

        head.SetPositionAndRotation(lyingPose.position, lyingPose.rotation);
        eyes.Hold(1f);
        if (effects != null) effects.ExtraBlur = 1f;   // everything is a blur when the eyes first open
        if (introMessage != null)
        {
            string text = null;
            if (GameFlow.Instance != null && GameFlow.Instance.IsNightmare) text = nightmareMessage;
            else if (messagesByDay != null && messagesByDay.Length > 0)
                text = messagesByDay[Mathf.Clamp(NewDay.Day - 1, 0, messagesByDay.Length - 1)];

            if (string.IsNullOrEmpty(text)) yield return introMessage.Show();
            else yield return introMessage.Show(text);
        }
        yield return new WaitForSeconds(eyesClosedTime);

        // The area title pops up as you wake.
        if (areaTitle != null && GameSpace.Current != null && !string.IsNullOrEmpty(GameSpace.Current.AreaName))
            areaTitle.Show(GameSpace.Current.AreaName);

        // Eyes open slowly, with one heavy blink on the way.
        yield return eyes.FadeTo(0.6f, eyesOpenTime * 0.35f);
        yield return eyes.FadeTo(0.92f, eyesOpenTime * 0.15f);
        yield return eyes.FadeTo(0f, eyesOpenTime * 0.5f);
        eyes.Release();
        Coroutine settle = effects != null ? StartCoroutine(SettleBlur()) : null;

        // Lie there (breathing) until the player tries to move, or time runs out.
        float waited = 0f;
        while (waited < maxLieTime && inputs.move.sqrMagnitude < 0.01f)
        {
            waited += Time.deltaTime;
            Vector3 breath = Vector3.up * Mathf.Sin(Time.time * 1.3f) * 0.006f;
            head.SetPositionAndRotation(lyingPose.position + breath, lyingPose.rotation);
            yield return null;
        }

        // Get up: one smooth move from the pillow to the standing view.
        // The blur clears during this move and hits zero when control returns.
        if (settle != null) StopCoroutine(settle);
        PlayGetUpSound();
        Vector3 startPos = lyingPose.position;
        Quaternion startRot = lyingPose.rotation;

        Vector3 standPos = transform.TransformPoint(standLocalPos);
        Quaternion standRot = transform.rotation;

        yield return MoveHead(startPos, startRot, standPos, standRot, getUpTime);

        // Hand everything back to the normal controls.
        head.localPosition = standLocalPos;
        head.localRotation = Quaternion.identity;
        ResetLookPitch();
        controller.enabled = true;
        if (sleepCamera != null) sleepCamera.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;
        if (TaskList.Instance != null) TaskList.Instance.Show();
    }

    void ResetLookPitch()
    {
        if (pitchField != null) pitchField.SetValue(controller, 0f);
        else Debug.LogWarning("WakeUpSequence: couldn't reset the look angle (the controller has no _cinemachineTargetPitch).");
    }

    // Max blur when the eyes first open, easing down a little while still lying in bed.
    IEnumerator SettleBlur()
    {
        for (float t = 0f; t < blurSettleTime; t += Time.deltaTime)
        {
            effects.ExtraBlur = Mathf.Lerp(1f, blurWhileLying, Mathf.SmoothStep(0f, 1f, t / blurSettleTime));
            yield return null;
        }

        effects.ExtraBlur = blurWhileLying;
    }

    IEnumerator MoveHead(Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot, float seconds)
    {
        float blurFrom = effects != null ? effects.ExtraBlur : 0f;

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            head.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
            if (effects != null) effects.ExtraBlur = Mathf.Lerp(blurFrom, 0f, k);
            yield return null;
        }

        head.SetPositionAndRotation(toPos, toRot);
        if (effects != null) effects.ExtraBlur = 0f;
    }

    // Shows the starting view in the Scene when PlayerCapsule is selected.
    void OnDrawGizmosSelected()
    {
        if (lyingPose == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(lyingPose.position, 0.12f);
        Gizmos.DrawRay(lyingPose.position, lyingPose.forward * 0.6f);
    }
}