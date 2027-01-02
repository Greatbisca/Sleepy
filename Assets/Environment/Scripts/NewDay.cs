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
    [Tooltip("Optional: a different message for each day. Element 0 is shown when leaving day 1, element 1 when leaving day 2, and so on. " +
             "After the last one, the last one repeats. Leave empty to always use the message above.")]
    [SerializeField] string[] messagesByDay;

    [Header("Falling into the nightmare")]
    [Tooltip("After this many normal mornings, leaving for work doesn't start another morning: he falls asleep and the nightmare begins. " +
             "(2 = the player lives two normal mornings.) 0 = never, only the sofa starts the nightmare.")]
    [SerializeField, Min(0)] int normalDaysBeforeNightmare = 2;
    [Tooltip("Shown on the black screen on the way into the nightmare. Leave empty for none (the wake-up message of the nightmare still shows).")]
    [SerializeField] string fallAsleepMessage = "";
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
        Day = 1;   // a fresh game, also when coming back from the main menu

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

        // Enough normal mornings: this time he falls asleep and the nightmare begins.
        bool toNightmare = normalDaysBeforeNightmare > 0 && Day >= normalDaysBeforeNightmare &&
                           GameFlow.Instance != null && !GameFlow.Instance.IsNightmare;

        string text = message;
        if (messagesByDay != null && messagesByDay.Length > 0)
        {
            string perDay = messagesByDay[Mathf.Clamp(Day - 1, 0, messagesByDay.Length - 1)];
            if (!string.IsNullOrEmpty(perDay)) text = perDay;
        }
        if (toNightmare) text = fallAsleepMessage;

        if (introMessage != null && !string.IsNullOrEmpty(text)) yield return introMessage.Show(text);

        if (toNightmare)
        {
            Door.CloseAll();
            if (autoWalk != null) autoWalk.PutInBed();
            GameFlow.Instance.FellAsleep();   // the nightmare starts: tasks reset, the nightmare things appear
            if (wakeUp != null) wakeUp.Replay();
            if (screenFade != null) yield return screenFade.FadeTo(0f, 0.1f);
            running = false;
            yield break;
        }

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