using System.Collections;
using StarterAssets;
using UnityEngine;

// Put this on the breakfast chair, next to a RoutineTask (e.g. "Eat Breakfast").
// When that task is done the player sits down and eats.
//
// NORMAL MORNING: just breakfast. After eating, the player stands up and gets control back.
//
// NIGHTMARE: after eating, the flying clock starts ringing and takes off. Once it has passed
// over the player's head, the camera follows it along its path. When it starts circling, the
// player stands up facing the way it went and gets control back.
[RequireComponent(typeof(RoutineTask))]
public class BreakfastScene : MonoBehaviour
{
    [Tooltip("Empty object at the seat: eye height, blue arrow looking at the table.")]
    [SerializeField] Transform seatPose;
    [Tooltip("The alarm that starts ringing (and flying) after breakfast, in the nightmare only. Keep it out of the AlarmSequence list.")]
    [SerializeField] AlarmClock flyingClock;

    [Tooltip("Things that are eaten: they disappear once the player has finished eating (the toast, say) and are back on the next day / nightmare.")]
    [SerializeField] GameObject[] hideAfterEating;

    [Tooltip("The 'Go to work' task. It stays hidden until breakfast is completely over (the flying alarm included), then it appears.")]
    [SerializeField] RoutineTask goToWork;

    [Header("Timing (seconds)")]
    [SerializeField] float sitDownTime = 2f;
    [SerializeField] float eatTime = 10f;            // the clock starts ringing after this long in the seat
    [SerializeField] float standUpTime = 2.5f;
    [SerializeField] float spawnTime = 1.5f;         // the clock grows into view this fast when it appears

    [Header("Following the clock")]
    [SerializeField] float maxWaitForPass = 8f;      // start following anyway if it never passes overhead
    [SerializeField] float followTurnSpeed = 110f;   // degrees per second: a slow, dreamy turn
    [SerializeField] float lingerAfterCircling = 2f; // keep watching this long once it circles
    [SerializeField] float maxFollowTime = 20f;      // safety limit

    [Header("Sound")]
    [SerializeField] AudioClip eatingSound;
    [SerializeField, Range(0f, 1f)] float eatingVolume = 0.6f;

    RoutineTask task;
    FirstPersonController controller;
    SleepCamera sleepCamera;
    Sleepiness sleepiness;
    AudioSource audioSource;
    FlyingAlarm flight;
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
        if (flyingClock != null)
        {
            flight = flyingClock.GetComponent<FlyingAlarm>();
            flyingClock.gameObject.SetActive(false);   // it only appears once the player sits down
        }

        task.Completed += OnTaskCompleted;
        task.TaskReset += ShowEatenThings;
        if (goToWork != null) goToWork.HeldBack = true;

        // When the nightmare ends, the flying clock is gone (switching it off also stops its ringing).
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (task != null) { task.Completed -= OnTaskCompleted; task.TaskReset -= ShowEatenThings; }
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    void ShowEatenThings()
    {
        if (goToWork != null) goToWork.HeldBack = true;   // a new breakfast is ahead

        foreach (GameObject o in hideAfterEating)
            if (o != null) o.SetActive(true);
    }

    void OnPhaseChanged(GameFlow.Phase phase)
    {
        if (phase == GameFlow.Phase.Normal && flyingClock != null) flyingClock.gameObject.SetActive(false);
    }

    void OnTaskCompleted()
    {
        if (!running) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        running = true;

        // The flying clock only exists in the nightmare.
        bool useClock = flyingClock != null && GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

        // No walking or looking while seated.
        controller.enabled = false;
        if (sleepCamera != null) sleepCamera.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;

        // Remember how the head was, so we can stand back up to the same height and pitch.
        Vector3 startLocalPos = head.localPosition;
        Quaternion startLocalRot = head.localRotation;

        yield return MoveHead(head.position, head.rotation, seatPose.position, seatPose.rotation, sitDownTime);

        if (eatingSound != null && audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(eatingSound, eatingVolume);
        }

        if (useClock) StartCoroutine(SpawnClock());

        // Eating: stay in the seat with a slow, gentle movement.
        for (float t = 0f; t < eatTime; t += Time.deltaTime)
        {
            SeatSway();
            yield return null;
        }

        // The food is eaten.
        foreach (GameObject o in hideAfterEating)
            if (o != null) o.SetActive(false);

        if (useClock)
        {
            flyingClock.StartRinging();
            yield return WaitForClockToPass();
            yield return FollowClock();
        }

        // Stand up facing the way the clock went.
        Transform body = controller.transform;
        body.rotation = Quaternion.Euler(0f, head.rotation.eulerAngles.y, 0f);

        Vector3 standPos = body.TransformPoint(startLocalPos);
        Quaternion standRot = body.rotation * startLocalRot;
        yield return MoveHead(head.position, head.rotation, standPos, standRot, standUpTime);

        // Hand everything back to the normal controls.
        head.localPosition = startLocalPos;
        head.localRotation = startLocalRot;
        controller.enabled = true;
        if (sleepCamera != null) sleepCamera.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;

        // Breakfast (and the flying alarm) is over: now it's time to go to work.
        if (goToWork != null) goToWork.HeldBack = false;

        running = false;
    }

    // Stay seated until the clock has flown past the player (or the wait runs out).
    IEnumerator WaitForClockToPass()
    {
        float closest = float.MaxValue;

        for (float waited = 0f; waited < maxWaitForPass; waited += Time.deltaTime)
        {
            Vector3 d = flyingClock.transform.position - seatPose.position;
            d.y = 0f;
            float dist = d.magnitude;
            closest = Mathf.Min(closest, dist);

            if (dist > closest + 0.5f) yield break;   // it has gone past

            SeatSway();
            yield return null;
        }
    }

    // The head stays in the seat but turns to track the clock, a little behind it.
    IEnumerator FollowClock()
    {
        float circlingFor = 0f;

        for (float t = 0f; t < maxFollowTime; t += Time.deltaTime)
        {
            Vector3 toClock = flyingClock.transform.position - head.position;

            if (toClock.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(toClock, Vector3.up);
                head.rotation = Quaternion.RotateTowards(head.rotation, want, followTurnSpeed * Time.deltaTime);
            }

            head.position = seatPose.position + Vector3.up * SeatBob();

            if (flight != null && flight.IsCircling)
            {
                circlingFor += Time.deltaTime;
                if (circlingFor >= lingerAfterCircling) yield break;
            }

            yield return null;
        }
    }

    // The clock appears where it was placed (e.g. on the dresser), growing from nothing.
    IEnumerator SpawnClock()
    {
        Transform clock = flyingClock.transform;
        Vector3 fullScale = clock.localScale;

        clock.localScale = Vector3.zero;
        flyingClock.gameObject.SetActive(true);

        for (float t = 0f; t < spawnTime; t += Time.deltaTime)
        {
            clock.localScale = fullScale * Mathf.SmoothStep(0f, 1f, t / spawnTime);
            yield return null;
        }

        clock.localScale = fullScale;
    }

    float SeatBob()
    {
        return Mathf.Sin(Time.time * 2.4f) * 0.008f;
    }

    void SeatSway()
    {
        float sway = Mathf.Sin(Time.time * 1.2f);
        Quaternion rot = seatPose.rotation * Quaternion.Euler(sway * 1.5f, 0f, sway * 0.8f);
        head.SetPositionAndRotation(seatPose.position + Vector3.up * SeatBob(), rot);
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