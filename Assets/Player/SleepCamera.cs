using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;

// Put this on PlayerCapsule and assign the Noise slot (drag PlayerFollowCamera into it).
// Makes the camera sway, the head sag and nod, and the look controls feel heavier.
public class SleepCamera : MonoBehaviour
{
    [SerializeField] CinemachineBasicMultiChannelPerlin noise;

    [Header("Sway (camera shake)")]
    [SerializeField] float maxAmplitude = 0.6f;
    [SerializeField] float minFrequency = 0.2f;
    [SerializeField] float maxFrequency = 0.4f;

    [Header("Head (metres)")]
    [SerializeField] float maxSag = 0.12f;       // how far the head drops
    [SerializeField] float nodAmount = 0.03f;    // slow up/down nod
    [SerializeField] float nodSpeed = 0.6f;
    [SerializeField] float swayAmount = 0.02f;   // slow side to side
    [SerializeField] float swaySpeed = 0.35f;

    [Header("Looking")]
    [SerializeField, Range(0.2f, 1f)] float heaviestLookMultiplier = 0.6f;

    [Header("Timing")]
    [SerializeField] float effectsStartAt = 0.2f;
    [SerializeField] float easeTime = 1f;

    Sleepiness sleepiness;
    FirstPersonController controller;
    Transform head;
    Vector3 headStart;
    float baseRotationSpeed;
    float amount, amountVelocity;

    void Awake()
    {
        sleepiness = GetComponent<Sleepiness>();
        controller = GetComponent<FirstPersonController>();
        baseRotationSpeed = controller.RotationSpeed;

        head = controller.CinemachineCameraTarget.transform;
        headStart = head.localPosition;

        if (noise == null)
            Debug.LogWarning("SleepCamera: no Noise assigned, the camera won't sway.");
    }

    void Update()
    {
        float target = Mathf.Clamp01(Mathf.InverseLerp(effectsStartAt, 1f, sleepiness.Value));
        amount = Mathf.SmoothDamp(amount, target, ref amountVelocity, easeTime);

        if (noise != null)
        {
            noise.AmplitudeGain = maxAmplitude * amount;
            noise.FrequencyGain = Mathf.Lerp(minFrequency, maxFrequency, amount);
        }

        // The head sinks as you get sleepy, with a slow nod that only shows up when very tired.
        float nod = Mathf.Sin(Time.time * nodSpeed) * nodAmount * amount * amount;
        float sway = Mathf.Sin(Time.time * swaySpeed) * swayAmount * amount;
        head.localPosition = headStart + new Vector3(sway, -maxSag * amount + nod, 0f);

        controller.RotationSpeed = baseRotationSpeed * Mathf.Lerp(1f, heaviestLookMultiplier, amount);
    }
}