using System.Collections;
using TMPro;
using UnityEngine;

// Put this on a big, centered text on the Canvas (it adds a Canvas Group by itself).
// Shows an area name over the game: it pops in with a bounce and a sound, holds, then
// fades out while the letters slowly draw together.
// Keep it at the bottom of the Canvas children so it draws on top of everything.
[RequireComponent(typeof(TextMeshProUGUI), typeof(CanvasGroup))]
public class AreaTitle : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [Tooltip("How fast it appears. Very short = abrupt.")]
    [SerializeField] float popTime = 0.06f;
    [SerializeField] float holdTime = 2.5f;
    [SerializeField] float fadeOutTime = 1.5f;

    [Header("Pop")]
    [Tooltip("Size it starts at before bouncing to normal. Below 1 grows in with a bounce, above 1 (like 1.4) slams down.")]
    [SerializeField] float popScale = 0.75f;
    [SerializeField] float popSettleTime = 0.45f;

    [Header("Letters")]
    [Tooltip("The letters start spread out and slowly draw together while the title is on screen.")]
    [SerializeField] float startSpacing = 25f;
    [SerializeField] float endSpacing = 8f;

    [Header("Sound")]
    [SerializeField] AudioClip popSound;
    [SerializeField, Range(0f, 1f)] float soundVolume = 0.9f;

    TextMeshProUGUI label;
    CanvasGroup group;
    AudioSource source;
    Vector3 baseScale;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        group = GetComponent<CanvasGroup>();
        baseScale = transform.localScale;

        group.alpha = 0f;
        label.text = "";

        // A plain 2D source for the title's sound.
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    // Starts the title. It plays by itself, so the caller doesn't have to wait.
    public void Show(string text)
    {
        StopAllCoroutines();
        StartCoroutine(Play(text));
    }

    IEnumerator Play(string text)
    {
        label.text = text.ToUpper();
        if (popSound != null)
        {
            source.Stop();
            source.clip = popSound;
            source.volume = soundVolume;
            source.Play();
        }

        float pop = Mathf.Max(0.01f, popTime);
        float fadeOut = Mathf.Max(0.01f, fadeOutTime);
        float settle = Mathf.Max(0.01f, popSettleTime);
        float total = pop + holdTime + fadeOut;

        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            // Almost instantly in, steady, then a slow fade out.
            float alpha;
            if (t < pop) alpha = t / pop;
            else if (t < pop + holdTime) alpha = 1f;
            else alpha = 1f - (t - pop - holdTime) / fadeOut;
            group.alpha = alpha;

            // The sound fades out together with the letters.
            if (t >= pop + holdTime) source.volume = soundVolume * alpha;

            // Size: bounces from the pop size to normal right after it appears.
            float k = Mathf.Clamp01(t / settle);
            transform.localScale = baseScale * Mathf.LerpUnclamped(popScale, 1f, EaseOutBack(k));

            label.characterSpacing = Mathf.Lerp(startSpacing, endSpacing, t / total);
            yield return null;
        }

        group.alpha = 0f;
        source.Stop();
        transform.localScale = baseScale;
    }

    // Goes a little past 1 and settles back: the "bounce".
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}