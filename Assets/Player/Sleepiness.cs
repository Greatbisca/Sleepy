using UnityEngine;

// Put this on PlayerCapsule.
// Holds the sleepiness value: 0 = wide awake, 1 = asleep on your feet.
public class Sleepiness : MonoBehaviour
{
    public static Sleepiness Instance { get; private set; }

    [Header("Value (drag the slider in Play mode to preview the effects)")]
    [SerializeField, Range(0f, 1f)] float value = 0.25f;
    [SerializeField] bool freeze;

    [Header("Rise per second (1 = fully asleep)")]
    [SerializeField] float idleRise = 0.008f;      // standing still
    [SerializeField] float walkingRise = 0.0005f;  // moving around
    [SerializeField] float alarmRise = 0.01f;      // extra, while the alarm rings
    [SerializeField] AlarmClock alarm;

    CharacterController controller;

    public float Value => value;

    void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (freeze) return;

        Vector3 v = controller.velocity;
        v.y = 0f;
        float rate = v.magnitude > 0.1f ? walkingRise : idleRise;

        // The longer the alarm rings, the faster you get sleepy.
        if (alarm != null && alarm.IsRinging)
            rate += alarmRise * (1f + alarm.TimeRinging * 0.05f);

        value = Mathf.Clamp01(value + rate * Time.deltaTime);
    }

    // Call these from tasks, the bed, etc.
    public void Add(float amount) => value = Mathf.Clamp01(value + amount);
    public void Reduce(float amount) => value = Mathf.Clamp01(value - amount);
}