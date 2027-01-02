using StarterAssets;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Put this on PlayerCapsule.
// Turns the sleepiness value into walk speed and screen effects.
public class SleepEffects : MonoBehaviour
{
    [SerializeField] Volume volume;

    [Header("Walking")]
    [Tooltip("The walking speed when wide awake. The Move Speed on the First Person Controller is ignored: this one is used.")]
    [SerializeField] float baseMoveSpeed = 2f;
    [Tooltip("1 = Shift does nothing. 1.5 = holding Shift walks 50% faster (and it still slows down when sleepy).")]
    [SerializeField, Min(1f)] float sprintMultiplier = 1f;
    [SerializeField, Range(0.1f, 1f)] float slowestMultiplier = 0.45f;

    [Header("Screen")]
    [SerializeField] float effectsStartAt = 0.2f;
    [SerializeField] float maxVignette = 0.55f;
    [SerializeField] float maxDesaturation = -60f;
    [SerializeField] float maxDarkening = -0.6f;
    [SerializeField] float easeTime = 1f;

    [Header("Full blur (used by ExtraBlur = 1)")]
    [SerializeField] float fullBlurStart = 0.1f;
    [SerializeField] float fullBlurEnd = 2f;

    Sleepiness sleepiness;
    FirstPersonController controller;
    Vignette vignette;
    ColorAdjustments colorAdjustments;
    DepthOfField depthOfField;
    float amount, amountVelocity;

    // 0-1. Other scripts can blur the whole view for a moment (e.g. waking up).
    public float ExtraBlur { get; set; }

    // True while something else is moving the body (e.g. the pull to bed).
    public bool MovementLocked { get; set; }

    void Awake()
    {
        sleepiness = GetComponent<Sleepiness>();
        controller = GetComponent<FirstPersonController>();

        if (volume == null)
        {
            Debug.LogWarning("SleepEffects: no Volume assigned, screen effects are off.");
            return;
        }

        volume.profile.TryGet(out vignette);
        volume.profile.TryGet(out colorAdjustments);
        volume.profile.TryGet(out depthOfField);

        if (vignette == null) Debug.LogWarning("SleepEffects: add a Vignette override to the Volume profile.");
        if (colorAdjustments == null) Debug.LogWarning("SleepEffects: add a Color Adjustments override to the Volume profile.");
        if (depthOfField == null) Debug.LogWarning("SleepEffects: add a Depth Of Field override to the Volume profile.");
    }

    void Update()
    {
        // Ease the value so big drops (finishing a task) fade in smoothly.
        float target = Mathf.Clamp01(Mathf.InverseLerp(effectsStartAt, 1f, sleepiness.Value));
        amount = Mathf.SmoothDamp(amount, target, ref amountVelocity, easeTime);

        // Slower walk as sleepiness rises. Sprint follows it, times the Sprint Multiplier (1 = Shift does nothing).
        float speed = baseMoveSpeed * Mathf.Lerp(1f, slowestMultiplier, amount);
        if (MovementLocked) speed = 0f;
        controller.MoveSpeed = speed;
        controller.SprintSpeed = speed * sprintMultiplier;

        if (vignette != null)
            vignette.intensity.Override(Mathf.Lerp(0f, maxVignette, amount));

        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.Override(Mathf.Lerp(0f, maxDesaturation, amount));
            colorAdjustments.postExposure.Override(Mathf.Lerp(0f, maxDarkening, amount));
        }

        if (depthOfField != null)
        {
            depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
            depthOfField.gaussianStart.Override(Mathf.Lerp(Mathf.Lerp(25f, 1f, amount), fullBlurStart, ExtraBlur));
            depthOfField.gaussianEnd.Override(Mathf.Lerp(Mathf.Lerp(35f, 5f, amount), fullBlurEnd, ExtraBlur));
            depthOfField.gaussianMaxRadius.Override(Mathf.Lerp(Mathf.Lerp(0.5f, 1.2f, amount), 1.5f, ExtraBlur));
        }
    }
}