using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.Video;

// Put this on the sofa trigger, next to a RoutineTask (e.g. "Watch TV").
// When the task is done the player sits down, the video plays on the TV, and when it ends
// (or the time is up) the player stands up again.
[RequireComponent(typeof(RoutineTask))]
public class WatchTvScene : MonoBehaviour
{
    [Tooltip("Empty object at the seat: eye height, blue arrow looking at the TV.")]
    [SerializeField] Transform seatPose;
    [SerializeField] VideoPlayer video;
    [Tooltip("Optional: the video that loops on the TV the rest of the time. Its sound is muted while the news plays.")]
    [SerializeField] VideoPlayer loopVideo;
    [Tooltip("The Quad in front of the TV screen that shows the video. It is hidden when nothing is playing.")]
    [SerializeField] Renderer screen;
    [Tooltip("Optional: a light in front of the TV that glows while the video plays. Untick it in the Inspector so it starts off.")]
    [SerializeField] Light tvGlow;

    [Header("Timing (seconds)")]
    [Tooltip("0 = until the video ends. Otherwise stop after this long.")]
    [SerializeField] float watchSeconds;
    [SerializeField] float sitDownTime = 2f;
    [SerializeField] float standUpTime = 2f;

    RoutineTask task;
    FirstPersonController controller;
    SleepCamera sleepCamera;
    Sleepiness sleepiness;
    Transform head;
    bool running;
    bool ended;
    float glowIntensity;

    void Start()
    {
        task = GetComponent<RoutineTask>();
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || seatPose == null || video == null)
        {
            Debug.LogWarning("WatchTvScene: needs a player in the scene, a Seat Pose and a Video Player assigned.");
            return;
        }

        sleepCamera = controller.GetComponent<SleepCamera>();
        sleepiness = controller.GetComponent<Sleepiness>();
        head = controller.CinemachineCameraTarget.transform;

        video.playOnAwake = false;
        video.isLooping = false;
        video.loopPointReached += OnVideoEnded;
        video.Prepare();   // load it now, so it starts without a hitch

        if (screen != null) screen.enabled = false;
        if (tvGlow != null)
        {
            glowIntensity = tvGlow.intensity;
            tvGlow.enabled = false;
        }

        task.Completed += OnTaskCompleted;
    }

    void OnDestroy()
    {
        if (task != null) task.Completed -= OnTaskCompleted;
        if (video != null) video.loopPointReached -= OnVideoEnded;
    }

    void OnVideoEnded(VideoPlayer vp)
    {
        ended = true;
    }

    void OnTaskCompleted()
    {
        if (!running) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        running = true;

        // No walking or looking while seated.
        controller.enabled = false;
        if (sleepCamera != null) sleepCamera.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;

        // Remember how the head was, so we can stand back up to the same height and pitch.
        Vector3 startLocalPos = head.localPosition;
        Quaternion startLocalRot = head.localRotation;

        yield return MoveHead(head.position, head.rotation, seatPose.position, seatPose.rotation, sitDownTime);

        // Make sure the video is ready (it normally is already).
        for (float wait = 0f; !video.isPrepared && wait < 5f; wait += Time.deltaTime) yield return null;

        if (video.isPrepared)
        {
            ended = false;
            if (screen != null) screen.enabled = true;
            if (tvGlow != null) tvGlow.enabled = true;
            SetLoopSound(false);   // the loop's sound is muted while the news plays
            video.Play();

            float limit = watchSeconds > 0f ? watchSeconds : float.MaxValue;
            for (float t = 0f; !ended && t < limit; t += Time.deltaTime)
            {
                SeatSway();
                AnimateGlow();
                yield return null;
            }

            video.Stop();
            video.Prepare();   // ready again for next time
        }
        else
        {
            Debug.LogWarning("WatchTvScene: the video could not be prepared. Check the clip on the Video Player.");
        }

        if (screen != null) screen.enabled = false;
        if (tvGlow != null) tvGlow.enabled = false;
        SetLoopSound(true);

        // Stand back up.
        Transform body = controller.transform;
        Vector3 standPos = body.TransformPoint(startLocalPos);
        Quaternion standRot = body.rotation * startLocalRot;
        yield return MoveHead(head.position, head.rotation, standPos, standRot, standUpTime);

        // Hand everything back to the normal controls.
        head.localPosition = startLocalPos;
        head.localRotation = startLocalRot;
        controller.enabled = true;
        if (sleepCamera != null) sleepCamera.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;

        running = false;
    }

    void SetLoopSound(bool on)
    {
        if (loopVideo == null) return;

        AudioSource a = loopVideo.GetTargetAudioSource(0);
        if (a != null) a.mute = !on;
    }

    // The TV's glow flickers a little, like real screen light.
    void AnimateGlow()
    {
        if (tvGlow == null) return;
        tvGlow.intensity = glowIntensity * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 6f, 0f));
    }

    void SeatSway()
    {
        float sway = Mathf.Sin(Time.time * 1.1f);
        float bob = Mathf.Sin(Time.time * 2.2f) * 0.006f;
        Quaternion rot = seatPose.rotation * Quaternion.Euler(sway * 1f, 0f, sway * 0.6f);
        head.SetPositionAndRotation(seatPose.position + Vector3.up * bob, rot);
    }

    IEnumerator MoveHead(Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            head.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
            yield return null;
        }

        head.SetPositionAndRotation(toPos, toRot);
    }

    // Shows the seated view in the Scene when this object is selected.
    void OnDrawGizmosSelected()
    {
        if (seatPose == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(seatPose.position, 0.12f);
        Gizmos.DrawRay(seatPose.position, seatPose.forward * 0.8f);
    }
}