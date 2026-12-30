using StarterAssets;
using UnityEngine;

// Put this on PlayerCapsule.
// Holds the sleepiness value: 0 = wide awake, 1 = asleep on your feet.
// Standing still for a few seconds makes it rise. Moving around makes it fall.
public class Sleepiness : MonoBehaviour
{
    public static Sleepiness Instance { get; private set; }

    [Header("Value (drag the slider in Play mode to preview the effects)")]
    [SerializeField] float startValue = 0f;
    [SerializeField, Range(0f, 1f)] float value;
    [SerializeField] bool freeze;

    [Header("Rises when the player has stood still for a while")]
    [SerializeField] float idleDelay = 5f;               // seconds without moving before it starts rising
    [SerializeField] float idleRisePerSecond = 0.006f;   // about 3 minutes from 0 to full
    [SerializeField] float ringingMultiplier = 2f;       // faster while an alarm is ringing

    [Header("Falls while the player is moving")]
    [SerializeField] float movingRecoveryPerSecond = 0.02f;   // about 50 seconds of walking from full to 0

    StarterAssetsInputs inputs;
    float idleTime;

    // In the nightmare there is no sleepiness at all: no effects, no pull to bed.
    static bool Nightmare => GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

    public float Value => value;
    public bool IsMaxed => value >= 0.999f;

    // Other scripts (like the wake-up intro) can pause it.
    public bool Paused { get; set; }

    void Awake()
    {
        Instance = this;
        inputs = GetComponent<StarterAssetsInputs>();
        value = startValue;
    }

    void Update()
    {
        if (Nightmare)
        {
            value = 0f;
            idleTime = 0f;
            return;
        }

        if (freeze || Paused) return;

        // "Moving" means the player is pressing the movement keys, so the
        // automatic pull to bed doesn't count as the player being active.
        bool moving = inputs != null && inputs.move.sqrMagnitude > 0.01f;

        if (moving)
        {
            idleTime = 0f;
            value = Mathf.Clamp01(value - movingRecoveryPerSecond * Time.deltaTime);
            return;
        }

        idleTime += Time.deltaTime;
        if (idleTime < idleDelay) return;

        float rate = idleRisePerSecond;
        if (AlarmClock.AnyRinging) rate *= ringingMultiplier;

        value = Mathf.Clamp01(value + rate * Time.deltaTime);
    }

    // Doing something (like holding E on a task) counts as being active.
    public void Activity() => idleTime = 0f;

    // Call these from tasks, the bed, etc.
    public void Add(float amount)
    {
        if (!Nightmare) value = Mathf.Clamp01(value + amount);
    }
    public void Reduce(float amount) => value = Mathf.Clamp01(value - amount);
    public void SetTo(float amount) => value = Nightmare ? 0f : Mathf.Clamp01(amount);
}