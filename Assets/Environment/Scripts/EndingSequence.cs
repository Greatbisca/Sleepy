using System.Collections;
using StarterAssets;
using UnityEngine;

// Put this on an empty object called "Ending". Call Run() (the elevator does it).
// The screen fades to black, the first message shows, then the final message stays on screen.
public class EndingSequence : MonoBehaviour
{
    [SerializeField] ScreenFade screenFade;
    [SerializeField] IntroMessage introMessage;

    [Header("Messages")]
    [SerializeField] string firstMessage = "It wasn't so hard, was it?";
    [SerializeField] string finalMessage = "Thank you for playing.";

    [Header("Timing (seconds)")]
    [SerializeField] float fadeToBlackTime = 2.5f;
    [Tooltip("0 = the final message stays on screen. Otherwise the game closes after this long.")]
    [SerializeField] float quitAfter = 0f;

    [Header("Sound (optional)")]
    [SerializeField] AudioClip endSound;
    [SerializeField, Range(0f, 1f)] float endVolume = 0.8f;

    bool running;

    public void Run()
    {
        if (!running) StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        running = true;

        // The game is over: no more walking or looking.
        FirstPersonController controller = FindFirstObjectByType<FirstPersonController>();
        if (controller != null) controller.enabled = false;
        if (Sleepiness.Instance != null) Sleepiness.Instance.Paused = true;

        if (endSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(endSound, Camera.main.transform.position, endVolume);

        if (screenFade != null) yield return screenFade.FadeTo(1f, fadeToBlackTime);

        if (introMessage != null)
        {
            yield return introMessage.Show(firstMessage);
            yield return introMessage.ShowAndHold(finalMessage);
        }

        if (quitAfter > 0f)
        {
            yield return new WaitForSeconds(quitAfter);
            Quit();
        }
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}