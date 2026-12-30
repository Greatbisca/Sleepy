using System.Collections;
using StarterAssets;
using UnityEngine;

// Put this on an empty object called "NewDay". The elevator calls Run() at the end of a normal morning
// (before the nightmare has happened): the screen fades to black, "Just another day." shows, and the
// morning starts all over again: tasks, alarms and doors reset, and the player wakes up in bed.
// This repeats until the player falls asleep and the nightmare begins.
public class NewDay : MonoBehaviour
{
    // 1 = the first morning, 2 = the second, and so on. Other scripts can use it to change things day by day.
    public static int Day { get; private set; } = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Day = 1;

    [SerializeField] ScreenFade screenFade;
    [SerializeField] IntroMessage introMessage;
    [SerializeField] string message = "Just another day.";
    [SerializeField] float fadeToBlackTime = 2f;

    [Header("Sound (optional)")]
    [SerializeField] AudioClip sound;
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;

    FirstPersonController controller;
    Sleepiness sleepiness;
    AutoWalkToBed autoWalk;
    WakeUpSequence wakeUp;
    AudioSource source;
    bool running;

    void Start()
    {
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null)
        {
            Debug.LogWarning("NewDay: needs a player in the scene.");
            return;
        }

        sleepiness = controller.GetComponent<Sleepiness>();
        autoWalk = controller.GetComponent<AutoWalkToBed>();
        wakeUp = controller.GetComponent<WakeUpSequence>();

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    public void Run()
    {
        if (!running && controller != null) StartCoroutine(Go());
    }

    IEnumerator Go()
    {
        running = true;

        controller.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;
        if (sound != null) source.PlayOneShot(sound, volume);

        if (screenFade != null) yield return screenFade.FadeTo(1f, fadeToBlackTime);
        if (introMessage != null && !string.IsNullOrEmpty(message)) yield return introMessage.Show(message);

        Day++;

        // Everything starts over, behind the black.
        if (TaskList.Instance != null) TaskList.Instance.ResetAll();
        Door.CloseAll();
        if (autoWalk != null) autoWalk.PutInBed();
        if (wakeUp != null) wakeUp.Replay();   // closes the eyes at once, so the black stays, then wakes up in bed
        if (AlarmSequence.Instance != null) AlarmSequence.Instance.Restart();

        if (screenFade != null) yield return screenFade.FadeTo(0f, 0.1f);

        running = false;
    }
}