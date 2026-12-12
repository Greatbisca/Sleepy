using UnityEngine;
using UnityEngine.Audio;

// Put this on PlayerCapsule and assign the Mixer.
// The sleepier you get, the more muffled everything routed through the mixer sounds.
public class SleepAudio : MonoBehaviour
{
    [SerializeField] AudioMixer mixer;
    [SerializeField] string cutoffParameter = "SleepLowpass";

    [Header("Muffling (Hz, lower = more muffled)")]
    [SerializeField] float awakeCutoff = 22000f;
    [SerializeField] float sleepiestCutoff = 1200f;

    [Header("Timing")]
    [SerializeField] float effectsStartAt = 0.2f;
    [SerializeField] float easeTime = 1f;

    Sleepiness sleepiness;
    float amount, amountVelocity;

    void Awake()
    {
        sleepiness = GetComponent<Sleepiness>();
    }

    void Start()
    {
        if (mixer == null)
        {
            Debug.LogWarning("SleepAudio: no Mixer assigned, the sound won't muffle.");
            enabled = false;
            return;
        }

        if (!mixer.SetFloat(cutoffParameter, awakeCutoff))
        {
            Debug.LogWarning($"SleepAudio: the mixer has no exposed parameter called '{cutoffParameter}'.");
            enabled = false;
        }
    }

    void Update()
    {
        float target = Mathf.Clamp01(Mathf.InverseLerp(effectsStartAt, 1f, sleepiness.Value));
        amount = Mathf.SmoothDamp(amount, target, ref amountVelocity, easeTime);

        // Interpolate in log space, because we hear pitch and brightness logarithmically.
        float cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(awakeCutoff), Mathf.Log(sleepiestCutoff), amount));
        mixer.SetFloat(cutoffParameter, cutoff);
    }
}