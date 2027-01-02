using System.Collections;
using StarterAssets;
using UnityEngine;

// The bathroom scene (nightmare only). Put this on an empty object.
//
//  1. The nightmare alarm in the bathroom rings. The player goes and turns it off.
//  2. When he turns around towards the door, the team is standing in the doorway.
//  3. A moment later the door SLAMS shut.
//  4. When he opens it again, nobody is there.
//
// The bathroom light is off (it's the switch that fails in the nightmare) and another light, always on,
// is what he sees by. That light is just a normal dim Light in the bathroom, not under the switch.
public class BathroomScare : MonoBehaviour
{
    [Header("What it uses")]
    [Tooltip("The nightmare alarm in the bathroom. The scene starts when the player turns it off.")]
    [SerializeField] AlarmClock alarm;
    [SerializeField] Door door;
    [Tooltip("Parent of the team (an inactive copy of TeamFront, placed in the doorway, facing the player). It starts hidden.")]
    [SerializeField] GameObject team;
    [Tooltip("What the player has to look at to trigger it. Leave empty to use the team itself.")]
    [SerializeField] Transform lookTarget;

    [Header("Timing")]
    [Tooltip("The player must first look at least this far away from the door (degrees)...")]
    [SerializeField, Range(30f, 170f)] float lookAwayAngle = 80f;
    [Tooltip("...and then turn back to within this angle of the door.")]
    [SerializeField, Range(10f, 90f)] float lookBackAngle = 40f;
    [Tooltip("Only works when the player is this close to the door.")]
    [SerializeField] float maxDistance = 8f;
    [Tooltip("The team stands there this long before the door slams.")]
    [SerializeField] float standSeconds = 2.5f;
    [Tooltip("The team vanishes just after the slam starts, behind the closing door.")]
    [SerializeField] float vanishDelay = 0.12f;
    [Tooltip("Gives up waiting if the player never turns (seconds).")]
    [SerializeField] float giveUpAfter = 90f;

    [Header("Sound")]
    [SerializeField] AudioClip sting;
    [SerializeField, Range(0f, 1f)] float stingVolume = 0.8f;

    Transform cam;
    AudioSource source;
    bool running, done;

    void Start()
    {
        if (team != null) team.SetActive(false);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        FirstPersonController controller = FindFirstObjectByType<FirstPersonController>();
        if (controller != null) cam = controller.CinemachineCameraTarget.transform;

        if (alarm != null) alarm.TurnedOff += OnAlarmOff;
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (alarm != null) alarm.TurnedOff -= OnAlarmOff;
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    // A new nightmare / a new day: the scene can happen again.
    void OnPhaseChanged(GameFlow.Phase phase)
    {
        StopAllCoroutines();
        running = false;
        done = false;
        if (team != null) team.SetActive(false);
    }

    void OnAlarmOff()
    {
        if (running || done) return;
        if (GameFlow.Instance == null || !GameFlow.Instance.IsNightmare) return;
        StartCoroutine(Scene());
    }

    Transform Target => lookTarget != null ? lookTarget : (team != null ? team.transform : (door != null ? door.transform : null));

    // Angle between where the player looks and the door (flat, ignoring up/down), and distance.
    float AngleToTarget(out float distance)
    {
        distance = float.MaxValue;
        if (cam == null || Target == null) return 0f;

        Vector3 to = Target.position - cam.position;
        distance = to.magnitude;
        to.y = 0f;
        Vector3 fwd = cam.forward;
        fwd.y = 0f;
        if (to.sqrMagnitude < 0.0001f || fwd.sqrMagnitude < 0.0001f) return 0f;
        return Vector3.Angle(fwd, to);
    }

    IEnumerator Scene()
    {
        running = true;
        float waited = 0f;

        // 1. He looks away from the door (he is busy with the alarm)...
        float dist;
        while (AngleToTarget(out dist) < lookAwayAngle)
        {
            waited += Time.deltaTime;
            if (waited > giveUpAfter) { running = false; yield break; }
            yield return null;
        }

        // 2. ...and then turns back towards it.
        while (AngleToTarget(out dist) > lookBackAngle || dist > maxDistance)
        {
            waited += Time.deltaTime;
            if (waited > giveUpAfter) { running = false; yield break; }
            yield return null;
        }

        // 3. The team is in the doorway.
        if (door != null) door.OpenNow();
        if (team != null) team.SetActive(true);
        if (sting != null) source.PlayOneShot(sting, stingVolume);

        yield return new WaitForSeconds(standSeconds);

        // 4. The door slams. Behind it, they are gone.
        if (door != null) door.Slam();
        yield return new WaitForSeconds(vanishDelay);
        if (team != null) team.SetActive(false);

        done = true;
        running = false;
    }
}