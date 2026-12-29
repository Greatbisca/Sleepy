using System.Collections;
using UnityEngine;

// Put this on a full-screen black Image on the Canvas (it adds a Canvas Group by itself).
// Fades the whole screen to black and back. Keep it BELOW the IntroMessage in the Hierarchy,
// so the message shows on top of the black.
[RequireComponent(typeof(CanvasGroup))]
public class ScreenFade : MonoBehaviour
{
    CanvasGroup group;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;               // invisible at the start
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    // 1 = fully black, 0 = clear.
    public IEnumerator FadeTo(float alpha, float seconds)
    {
        float from = group.alpha;

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, alpha, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }

        group.alpha = alpha;
    }
}