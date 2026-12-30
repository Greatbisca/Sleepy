using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

// Put this on PlayerCapsule.
// When sleepiness is maxed out and the player stands still, the body slowly walks
// itself back to the bed. Pressing any movement key stops it at any moment, and
// moving around brings sleepiness back down. If the body does reach the bed, the
// eyes close and the wake-up intro plays again.
// Needs a baked NavMesh on the house so the body can find its way through the doors.
[RequireComponent(typeof(CharacterController))]
public class AutoWalkToBed : MonoBehaviour
{
    [Tooltip("Where the body ends up. Leave empty to use where the player started.")]
    [SerializeField] Transform bedSpot;

    [Tooltip("The space the bed is in. Its lights come back on if the body is put back in bed from another space.")]
    [SerializeField] GameSpace homeSpace;

    [Header("Walking")]
    [SerializeField] float pullDelay = 3f;          // seconds of no input before the pull (re)starts
    [SerializeField] float walkSpeed = 0.7f;        // metres per second, slow on purpose
    [SerializeField] float easeInTime = 4f;         // seconds to reach full speed
    [SerializeField] float cornerDistance = 0.3f;
    [SerializeField] float stuckTimeout = 3f;       // gives up and cuts to black if blocked this long

    [Header("Arriving")]
    [SerializeField] float closeEyesTime = 1.5f;
    [SerializeField] float reopenTime = 0.6f;

    CharacterController body;
    StarterAssetsInputs inputs;
    Sleepiness sleepiness;
    EyeBlink eyes;
    WakeUpSequence wakeUp;

    Vector3 bedPosition;
    Quaternion bedRotation;
    Vector3[] corners;
    int next;
    float walked;
    float stuck;
    float noInputTime;
    bool walking;
    bool arriving;
    Coroutine arriveRoutine;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        inputs = GetComponent<StarterAssetsInputs>();
        sleepiness = GetComponent<Sleepiness>();
        eyes = GetComponent<EyeBlink>();
        wakeUp = GetComponent<WakeUpSequence>();

        bedPosition = bedSpot != null ? bedSpot.position : transform.position;
        bedRotation = bedSpot != null ? bedSpot.rotation : transform.rotation;
    }

    void Update()
    {
        bool playerMoving = inputs.move.sqrMagnitude > 0.01f;
        noInputTime = playerMoving ? 0f : noInputTime + Time.deltaTime;

        // The player took over: stop right away, even while the eyes are closing.
        if (playerMoving && (walking || arriving))
        {
            StopPull();
            return;
        }

        if (arriving) return;

        if (!walking)
        {
            if (sleepiness.IsMaxed && !sleepiness.Paused && noInputTime >= pullDelay)
                StartWalking();
            return;
        }

        Walk();
    }

    void StartWalking()
    {
        walking = true;
        walked = 0f;
        stuck = 0f;
        next = 1;
        corners = FindPath();
    }

    void StopPull()
    {
        if (arriving)
        {
            if (arriveRoutine != null) StopCoroutine(arriveRoutine);
            arriveRoutine = null;
            StartCoroutine(ReopenEyes());
        }

        walking = false;
        arriving = false;
    }

    Vector3[] FindPath()
    {
        var path = new NavMeshPath();

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit from, 3f, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(bedPosition, out NavMeshHit to, 3f, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) &&
            path.status != NavMeshPathStatus.PathInvalid &&
            path.corners.Length > 1)
        {
            return path.corners;
        }

        Debug.LogWarning("AutoWalkToBed: no NavMesh path found (is the NavMesh baked?). Walking in a straight line instead.");
        return new[] { transform.position, bedPosition };
    }

    void Walk()
    {
        walked += Time.deltaTime;
        float speed = walkSpeed * Mathf.Clamp01(walked / easeInTime);

        Vector3 toTarget = corners[next] - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude < cornerDistance)
        {
            next++;
            if (next >= corners.Length) arriveRoutine = StartCoroutine(Arrive());
            return;
        }

        Vector3 before = transform.position;
        float expected = speed * Time.deltaTime;
        body.Move(toTarget.normalized * expected);
        float moved = Vector3.Distance(before, transform.position);

        // Blocked by something (e.g. a doorway that's too narrow)? Don't get stuck forever.
        if (walked > easeInTime && moved < expected * 0.2f) stuck += Time.deltaTime;
        else stuck = 0f;

        if (stuck > stuckTimeout)
        {
            Debug.LogWarning("AutoWalkToBed: the body got stuck on the way, cutting to the bed.");
            arriveRoutine = StartCoroutine(Arrive());
        }
    }

    IEnumerator Arrive()
    {
        arriving = true;
        yield return eyes.FadeTo(1f, closeEyesTime);

        // Eyes are shut: snap exactly into place at the bed.
        body.enabled = false;
        transform.SetPositionAndRotation(bedPosition, bedRotation);
        body.enabled = true;

        if (homeSpace != null) homeSpace.EnterNow();

        // The first time the body falls asleep, the nightmare starts.
        if (GameFlow.Instance != null) GameFlow.Instance.FellAsleep();

        walking = false;
        arriving = false;
        arriveRoutine = null;

        if (wakeUp != null)
        {
            wakeUp.Replay();
        }
        else
        {
            sleepiness.SetTo(0f);
            yield return eyes.FadeTo(0f, closeEyesTime);
            eyes.Release();
        }
    }

    // Moves the body straight to the bed and turns the house lights on (used after the nightmare).
    public void PutInBed()
    {
        body.enabled = false;
        transform.SetPositionAndRotation(bedPosition, bedRotation);
        body.enabled = true;

        if (homeSpace != null) homeSpace.EnterNow();
    }

    IEnumerator ReopenEyes()
    {
        yield return eyes.FadeTo(0f, reopenTime);
        eyes.Release();
    }
}