using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Put this on PlayerCapsule.
// When sleepiness is maxed out, the body slowly walks itself back to the bed
// (the player can still look around, but can't steer). At the bed the eyes close
// and the wake-up intro plays again.
// Needs a baked NavMesh on the house so the body can find its way through the doors.
[RequireComponent(typeof(CharacterController))]
public class AutoWalkToBed : MonoBehaviour
{
    [Tooltip("Where the body ends up. Leave empty to use where the player started.")]
    [SerializeField] Transform bedSpot;

    [Header("Walking")]
    [SerializeField] float walkSpeed = 0.7f;        // metres per second, slow on purpose
    [SerializeField] float easeInTime = 4f;         // seconds to reach full speed
    [SerializeField] float cornerDistance = 0.3f;
    [SerializeField] float stuckTimeout = 3f;       // gives up and cuts to black if blocked this long

    [Header("Arriving")]
    [SerializeField] float closeEyesTime = 1.5f;

    CharacterController body;
    Sleepiness sleepiness;
    SleepEffects effects;
    EyeBlink eyes;
    WakeUpSequence wakeUp;

    Vector3 bedPosition;
    Quaternion bedRotation;
    Vector3[] corners;
    int next;
    float walked;
    float stuck;
    bool walking;
    bool arriving;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        sleepiness = GetComponent<Sleepiness>();
        effects = GetComponent<SleepEffects>();
        eyes = GetComponent<EyeBlink>();
        wakeUp = GetComponent<WakeUpSequence>();

        bedPosition = bedSpot != null ? bedSpot.position : transform.position;
        bedRotation = bedSpot != null ? bedSpot.rotation : transform.rotation;
    }

    void Update()
    {
        if (arriving) return;

        if (!walking)
        {
            if (sleepiness.IsMaxed && !sleepiness.Paused) StartWalking();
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
        effects.MovementLocked = true;   // keys do nothing, but the player can still look around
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
            if (next >= corners.Length) StartCoroutine(Arrive());
            return;
        }

        body.Move(toTarget.normalized * speed * Time.deltaTime);

        // Blocked by something (e.g. a doorway that's too narrow)? Don't get stuck forever.
        if (walked > easeInTime && body.velocity.sqrMagnitude < 0.0025f) stuck += Time.deltaTime;
        else stuck = 0f;

        if (stuck > stuckTimeout)
        {
            Debug.LogWarning("AutoWalkToBed: the body got stuck on the way, cutting to the bed.");
            StartCoroutine(Arrive());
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

        effects.MovementLocked = false;
        walking = false;
        arriving = false;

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
}