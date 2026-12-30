using System.Collections;
using TMPro;
using UnityEngine;

// Put this on a centered text on the Canvas, BELOW the eyelids in the Hierarchy,
// so it shows over the black screen. The wake-up sequence plays it before the eyes open.
[RequireComponent(typeof(TextMeshProUGUI), typeof(CanvasGroup))]
public class IntroMessage : MonoBehaviour
{
    [TextArea(1, 3)]
    [SerializeField] string message = "Getting up again.";

    [Header("Timing (seconds)")]
    [SerializeField] float pauseBefore = 1f;
    [SerializeField] float fadeInTime = 2f;
    [SerializeField] float holdTime = 2.5f;
    [SerializeField] float fadeOutTime = 1.5f;

    TextMeshProUGUI label;
    CanvasGroup group;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        label.text = message;
    }

    // Plays the message set in the Inspector.
    public IEnumerator Show()
    {
        return Show(message);
    }

    // Plays a different message (e.g. one per day, later on).
    public IEnumerator Show(string text)
    {
        label.text = text;
        group.alpha = 0f;

        yield return new WaitForSeconds(pauseBefore);
        yield return Fade(0f, 1f, fadeInTime);
        yield return new WaitForSeconds(holdTime);
        yield return Fade(1f, 0f, fadeOutTime);
    }

    // Fades the message in and leaves it on screen (for the last message of the game).
    public IEnumerator ShowAndHold(string text)
    {
        label.text = text;
        group.alpha = 0f;

        yield return new WaitForSeconds(pauseBefore);
        yield return Fade(0f, 1f, fadeInTime);
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }

        group.alpha = to;
    }
}