using UnityEngine;

// Put this on the last alarm clock (next to its AlarmClock).
// When the alarm starts ringing it takes off, glides through the waypoints
// (e.g. through a doorway into the next room), then circles in the last room.
// When the player turns it off, it drops to the floor.
[RequireComponent(typeof(AlarmClock))]
public class FlyingAlarm : MonoBehaviour
{
    enum State { Waiting, Travelling, Circling, Falling, Done }

    [Tooltip("Empty objects to glide through, in order (e.g. through the doorway).")]
    [SerializeField] Transform[] waypoints;
    [Tooltip("Empty object in the middle of the last room, at the height the clock should fly at.")]
    [SerializeField] Transform circleCenter;

    [Header("Flight")]
    [SerializeField] float travelSpeed = 2.5f;     // metres per second between waypoints
    [SerializeField] float smoothTime = 0.8f;      // higher = floatier
    [SerializeField] float circleRadius = 1.6f;
    [SerializeField] float circleSpeed = 40f;      // degrees per second
    [SerializeField] float bobAmount = 0.15f;      // slow up and down drift
    [SerializeField] Vector3 spin = new Vector3(20f, 35f, 10f);   // slow dreamy tumble

    [Header("When turned off")]
    [SerializeField] float restHeight = 0.08f;     // how high above the floor it lands

    AlarmClock alarm;
    State state;
    Vector3 target;
    Vector3 velocity;
    int next;
    float angle;
    bool onOrbit;
    float fallSpeed;

    // True while the clock is circling in the last room.
    public bool IsCircling => state == State.Circling;

    void Awake()
    {
        alarm = GetComponent<AlarmClock>();
    }

    void Update()
    {
        switch (state)
        {
            case State.Waiting:
                if (alarm.IsRinging) TakeOff();
                break;

            case State.Travelling:
            case State.Circling:
                if (!alarm.IsRinging)
                {
                    state = State.Falling;
                    fallSpeed = 0f;
                    break;
                }

                if (state == State.Travelling) Travel();
                else Circle();

                transform.Rotate(spin * Time.deltaTime, Space.Self);
                break;

            case State.Falling:
                Fall();
                break;
        }
    }

    void TakeOff()
    {
        state = State.Travelling;
        target = transform.position;
        velocity = Vector3.zero;
        next = 0;
    }

    void Travel()
    {
        if (waypoints == null || next >= waypoints.Length)
        {
            StartCircling();
            return;
        }

        Vector3 goal = waypoints[next].position;
        target = Vector3.MoveTowards(target, goal, travelSpeed * Time.deltaTime);
        if ((target - goal).sqrMagnitude < 0.01f) next++;

        Follow();
    }

    void StartCircling()
    {
        if (circleCenter == null)
        {
            Debug.LogWarning("FlyingAlarm: no Circle Center assigned, the clock will just hover.");
            state = State.Done;
            return;
        }

        state = State.Circling;
        onOrbit = false;

        // Start the orbit from the side we arrive on, so the turn is smooth.
        Vector3 d = target - circleCenter.position;
        angle = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
    }

    void Circle()
    {
        angle += circleSpeed * Time.deltaTime;
        float rad = angle * Mathf.Deg2Rad;

        Vector3 orbitPoint = circleCenter.position
            + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * circleRadius
            + Vector3.up * (Mathf.Sin(Time.time * 1.5f) * bobAmount);

        if (!onOrbit)
        {
            // Catch up with the orbit first, then ride along it.
            target = Vector3.MoveTowards(target, orbitPoint, travelSpeed * Time.deltaTime);
            if ((target - orbitPoint).sqrMagnitude < 0.04f) onOrbit = true;
        }
        else
        {
            target = orbitPoint;
        }

        Follow();
    }

    void Follow()
    {
        transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, smoothTime);
    }

    // Shows the flight route in the Scene view when the clock is selected.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Vector3 from = transform.position;

        if (waypoints != null)
        {
            foreach (Transform w in waypoints)
            {
                if (w == null) continue;
                Gizmos.DrawLine(from, w.position);
                Gizmos.DrawWireSphere(w.position, 0.15f);
                from = w.position;
            }
        }

        if (circleCenter == null) return;

        Gizmos.DrawLine(from, circleCenter.position);

        const int segments = 48;
        Vector3 prev = circleCenter.position + new Vector3(circleRadius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 p = circleCenter.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * circleRadius;
            Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }

    void Fall()
    {
        fallSpeed += 9.8f * Time.deltaTime;
        float step = fallSpeed * Time.deltaTime;
        Vector3 pos = transform.position;

        if (Physics.Raycast(pos, Vector3.down, out RaycastHit hit, step + restHeight, ~0, QueryTriggerInteraction.Ignore))
        {
            pos.y = hit.point.y + restHeight;
            state = State.Done;
        }
        else
        {
            pos.y -= step;
        }

        transform.position = pos;
    }
}