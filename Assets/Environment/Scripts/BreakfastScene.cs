using System.Collections;
using StarterAssets;
using UnityEngine;

// Put this on the breakfast chair, next to a RoutineTask (e.g. "Make breakfast and eat it").
// When that task is done, the player sits down and eats. As they finish, the flying
// clock starts ringing (and taking off) while they stand back up.
[RequireComponent(typeof(RoutineTask))]
public class BreakfastScene : MonoBehaviour
{
    [Tooltip("Empty object at the seat: eye height, blue arrow looking at the table.")]
    [SerializeField] Transform seatPose;
    [Tooltip("The alarm that starts ringing (and flying) when breakfast is over.")]
    [SerializeField] AlarmClock flyingClock;

    [Header("Timing (seconds)")]
    [SerializeField] float sitDownTime = 2f;
    [SerializeField] float eatTime = 10f;
    [SerializeField] float standUpTime = 2f;

    [Header("Sound")]
    [SerializeField] AudioClip eatingSound;
    [SerializeField, Range(0f, 1f)] float eatingVolume = 0.6f;

    RoutineTask task;
    FirstPersonController controller;
    SleepCamera sleepCamera;
    Sleepiness sleepiness;
    AudioSource audioSource;
    Transform head;
    bool running;

    void Start()
    {
        task = GetComponent<RoutineTask>();
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || seatPose == null)
        {
            Debug.LogWarning("BreakfastScene: needs a player in the scene and a Seat Pose assigned.");
            return;
        }

        sleepCamera = controller.GetComponent<SleepCamera>();
        sleepiness = controller.GetComponent<Sleepiness>();
        audioSource = controller.GetComponent<AudioSource>();
        head = controller.CinemachineCameraTarget.transform;

        task.Completed += OnTaskCompleted;
    }

    void OnDestroy()
    {
        if (task != null) task.Completed -= OnTaskCompleted;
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

        // Remember where the head was, so we can stand back up to exactly there.
        Vector3 startLocalPos = head.localPosition;
        Quaternion startLocalRot = head.localRotation;

        yield return MoveHead(head.position, head.rotation, seatPose.position, seatPose.rotation, sitDownTime);

        if (eatingSound != null && audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(eatingSound, eatingVolume);
        }

        // Eating: stay in the seat with a slow, gentle movement.
        for (float t = 0f; t < eatTime; t += Time.deltaTime)
        {
            float sway = Mathf.Sin(t * 1.2f);
            Vector3 pos = seatPose.position + Vector3.up * (Mathf.Sin(t * 2.4f) * 0.008f);
            Quaternion rot = seatPose.rotation * Quaternion.Euler(sway * 1.5f, 0f, sway * 0.8f);
            head.SetPositionAndRotation(pos, rot);
            yield return null;
        }

        // The clock starts as you finish, so you hear it take off while standing up.
        if (flyingClock != null) flyingClock.StartRinging();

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

    // Shows the seated view in the Scene when the chair is selected.
    void OnDrawGizmosSelected()
    {
        if (seatPose == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(seatPose.position, 0.12f);
        Gizmos.DrawRay(seatPose.position, seatPose.forward * 0.6f);
    }
}