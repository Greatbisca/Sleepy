using UnityEngine;

// Put this on PlayerCapsule and assign the two eyelid images.
// Blinks get slower and more frequent as sleepiness rises, but stay gentle.
public class EyeBlink : MonoBehaviour
{
    [SerializeField] RectTransform topLid;
    [SerializeField] RectTransform bottomLid;

    [Header("Blinking")]
    [SerializeField] float blinkStartsAt = 0.3f;
    [SerializeField] float slowestInterval = 14f;   // seconds between blinks when barely sleepy
    [SerializeField] float fastestInterval = 5f;    // seconds between blinks when very sleepy
    [SerializeField] float quickestBlink = 0.18f;   // blink length in seconds
    [SerializeField] float slowestBlink = 0.45f;
    [SerializeField, Range(0f, 1f)] float gentlestClose = 0.6f;   // how far the lids close
    [SerializeField, Range(0f, 1f)] float heaviestClose = 0.95f;

    [Header("Heavy eyelids")]
    [SerializeField, Range(0f, 0.5f)] float maxDroop = 0.12f;     // permanent droop at max sleepiness

    Sleepiness sleepiness;
    float amount, amountVelocity;
    float timer, blinkTime, blinkLength;
    bool blinking;

    void Awake()
    {
        sleepiness = GetComponent<Sleepiness>();

        topLid.offsetMin = topLid.offsetMax = Vector2.zero;
        bottomLid.offsetMin = bottomLid.offsetMax = Vector2.zero;
        SetLids(0f);
    }

    void Start()
    {
        timer = NextInterval();
    }

    void Update()
    {
        float target = Mathf.Clamp01(Mathf.InverseLerp(blinkStartsAt, 1f, sleepiness.Value));
        amount = Mathf.SmoothDamp(amount, target, ref amountVelocity, 1f);

        // Wide awake: no blinking at all.
        if (amount <= 0.001f)
        {
            blinking = false;
            timer = NextInterval();
            SetLids(0f);
            return;
        }

        float blink = 0f;

        if (!blinking)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                blinking = true;
                blinkTime = 0f;
                blinkLength = Mathf.Lerp(quickestBlink, slowestBlink, amount);
            }
        }

        if (blinking)
        {
            blinkTime += Time.deltaTime;
            float phase = blinkTime / blinkLength;

            if (phase >= 1f)
            {
                blinking = false;
                timer = NextInterval();
            }
            else
            {
                float peak = Mathf.Lerp(gentlestClose, heaviestClose, amount);
                blink = peak * Mathf.Sin(phase * Mathf.PI);
            }
        }

        float droop = maxDroop * amount * amount;
        SetLids(droop + (1f - droop) * blink);
    }

    float NextInterval()
    {
        return Mathf.Lerp(slowestInterval, fastestInterval, amount) * Random.Range(0.7f, 1.3f);
    }

    // 0 = open, 1 = fully closed. Each lid covers up to half the screen.
    void SetLids(float closed)
    {
        float half = Mathf.Clamp01(closed) * 0.5f;

        topLid.anchorMin = new Vector2(0f, 1f - half);
        topLid.anchorMax = new Vector2(1f, 1f);

        bottomLid.anchorMin = new Vector2(0f, 0f);
        bottomLid.anchorMax = new Vector2(1f, half);
    }
}