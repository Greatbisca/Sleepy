using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on an empty object called "Ending". Call Run() (the elevator does it).
// The screen fades to black, the messages show one after the other, the title of the game
// (the logo) fades in as the very last thing, and then the game goes back to the main menu.
public class EndingSequence : MonoBehaviour
{
    [SerializeField] ScreenFade screenFade;
    [SerializeField] IntroMessage introMessage;

    [Header("Messages")]
    [SerializeField] string firstMessage = "It wasn't so hard, was it?";
    [Tooltip("Optional. Leave empty to go straight from the first message to the logo.")]
    [SerializeField] string secondMessage = "Thank you for playing.";

    [Header("Title logo (the last thing on screen)")]
    [Tooltip("The logo on the Canvas: an Image (or text) with a Canvas Group, placed BELOW the BlackScreen in the Hierarchy so it shows over the black.")]
    [SerializeField] CanvasGroup logo;
    [SerializeField] float logoFadeInTime = 2.5f;
    [SerializeField] float logoHoldTime = 5f;
    [SerializeField] float logoFadeOutTime = 2f;
    [SerializeField] AudioClip logoSound;
    [SerializeField, Range(0f, 1f)] float logoSoundVolume = 0.8f;

    [Header("Then")]
    [SerializeField] bool goToMainMenu = true;
    [Tooltip("The name of the menu scene. It must be in the Scenes In Build list.")]
    [SerializeField] string mainMenuScene = "MainMenu";

    [Header("Timing (seconds)")]
    [SerializeField] float fadeToBlackTime = 2.5f;

    [Header("Sound (optional)")]
    [SerializeField] AudioClip endSound;
    [SerializeField, Range(0f, 1f)] float endVolume = 0.8f;

    bool running;
    bool alreadyBlack;

    void Awake()
    {
        if (logo != null)
        {
            logo.alpha = 0f;
            logo.blocksRaycasts = false;
            logo.interactable = false;
        }
    }

    public void Run()
    {
        if (!running) StartCoroutine(Sequence());
    }

    // Same, when the screen is already black (e.g. right after being caught): no fade first.
    public void RunFromBlack()
    {
        alreadyBlack = true;
        Run();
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

        if (screenFade != null && !alreadyBlack) yield return screenFade.FadeTo(1f, fadeToBlackTime);

        if (introMessage != null)
        {
            if (!string.IsNullOrEmpty(firstMessage)) yield return introMessage.Show(firstMessage);
            if (!string.IsNullOrEmpty(secondMessage)) yield return introMessage.Show(secondMessage);
        }

        // The title of the game, last.
        if (logo != null)
        {
            if (logoSound != null && Camera.main != null)
                AudioSource.PlayClipAtPoint(logoSound, Camera.main.transform.position, logoSoundVolume);

            yield return FadeLogo(0f, 1f, logoFadeInTime);
            yield return new WaitForSeconds(logoHoldTime);
            yield return FadeLogo(1f, 0f, logoFadeOutTime);
            yield return new WaitForSeconds(0.5f);
        }

        if (goToMainMenu) GoToMenu();
    }

    IEnumerator FadeLogo(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            logo.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }

        logo.alpha = to;
    }

    void GoToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogError("EndingSequence: the scene '" + mainMenuScene + "' can't be loaded. " +
                           "Add it to Scenes In Build (File > Build Profiles) and check the name.");
            return;
        }

        // The game locks and hides the mouse. The menu needs it back.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuScene);
    }
}