using System.Collections;
using StarterAssets;
using UnityEngine;

// One jump to another space. Make one of these objects for each jump.
// The lights of the space the player is in stutter, then cut out all at once. Right away
// the screen fades to black, a message shows on the black, and the player comes back
// in the target space with its lights stuttering on.
// Start it by turning off a chosen alarm, or by calling Run() from another script.
public class SpaceSwap : MonoBehaviour
{
    [Header("When")]
    [Tooltip("Optional: the jump starts when this alarm is turned off.")]
    [SerializeField] AlarmClock triggerAlarm;
    [SerializeField] float delayAfterTrigger = 1.5f;

    [Header("Where")]
    [Tooltip("The space to jump to.")]
    [SerializeField] GameSpace target;

    [Header("Timing (seconds)")]
    [SerializeField] float flickerOutTime = 1.8f;
    [SerializeField] bool surge = true;               // one last bright flash before the lights die
    [SerializeField] float fadeToBlackTime = 0.7f;    // right after the lights die
    [SerializeField] float fadeFromBlackTime = 0.8f;
    [SerializeField] float flickerOnTime = 1.5f;

    [Header("Screen and message")]
    [Tooltip("The full-screen black Image with a ScreenFade script on it.")]
    [SerializeField] ScreenFade screenFade;
    [Tooltip("The same text object as the wake-up intro, or another one.")]
    [SerializeField] IntroMessage introMessage;
    [SerializeField] string message = "Five more minutes.";

    [Tooltip("Big title shown when the player arrives (the name comes from the target space).")]
    [SerializeField] AreaTitle areaTitle;

    [Header("Sound (all optional)")]
    [SerializeField] AudioClip flickerSound;     // electrical buzzing while the lights stutter
    [SerializeField] AudioClip blackoutSound;    // the sudden cut when everything dies
    [SerializeField] AudioClip arrivalSound;     // the new space's lights buzzing on
    [SerializeField, Range(0f, 1f)] float soundVolume = 0.8f;

    // Fired at the moment of the blackout: (the space being left, the space being entered).
    // Scripts like SpaceSilence use it to cut the sounds of the place the player has just left.
    public static event System.Action<GameSpace, GameSpace> Blackout;

    FirstPersonController controller;
    CharacterController body;
    EyeBlink eyes;
    Sleepiness sleepiness;
    AudioSource source;
    bool running;

    void Start()
    {
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || target == null || target.SpawnPoint == null)
        {
            Debug.LogWarning("SpaceSwap: needs a player in the scene and a Target space that has a Spawn Point.");
            return;
        }

        if (screenFade == null)
            Debug.LogWarning("SpaceSwap: no Screen Fade assigned, the screen will cut to black instead of fading.");

        body = controller.GetComponent<CharacterController>();
        eyes = controller.GetComponent<EyeBlink>();
        sleepiness = controller.GetComponent<Sleepiness>();

        // A plain 2D sound source for the effects (they belong to the player, not the room).
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        if (triggerAlarm != null) triggerAlarm.TurnedOff += Run;
    }

    void OnDestroy()
    {
        if (triggerAlarm != null) triggerAlarm.TurnedOff -= Run;
    }

    // Starts the jump. Called by the alarm, or from any other script.
    public void Run()
    {
        if (running || controller == null) return;
        if (GameSpace.Current == target) return;   // already there

        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        running = true;

        yield return new WaitForSeconds(delayAfterTrigger);

        // No walking or looking during the jump.
        controller.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;

        // 1. The lights stutter, then everything dies at once.
        GameSpace from = GameSpace.Current;
        Play(flickerSound);

        if (from != null) yield return from.FlickerOut(flickerOutTime, surge);
        else yield return new WaitForSeconds(flickerOutTime);

        source.Stop();
        Play(blackoutSound);
        Blackout?.Invoke(from, target);

        // 2. Right away, the screen fades to black.
        yield return ToBlack(fadeToBlackTime);

        // 3. The message, on the black screen.
        if (introMessage != null) yield return introMessage.Show(message);

        // 4. Move the player while the screen is black.
        Transform spawn = target.SpawnPoint;
        body.enabled = false;
        controller.transform.SetPositionAndRotation(
            spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
        body.enabled = true;
        target.MakeCurrent();

        // 5. The screen comes back in the new space, with its lights stuttering on.
        Play(arrivalSound);
        StartCoroutine(target.FlickerIn(flickerOnTime));
        yield return FromBlack(fadeFromBlackTime);

        float rest = flickerOnTime - fadeFromBlackTime;
        if (rest > 0f) yield return new WaitForSeconds(rest);

        if (areaTitle != null && !string.IsNullOrEmpty(target.AreaName))
            areaTitle.Show(target.AreaName);

        controller.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;
        running = false;
    }

    // Fades the screen to black (or cuts to black if there is no ScreenFade).
    IEnumerator ToBlack(float seconds)
    {
        if (screenFade != null) yield return screenFade.FadeTo(1f, seconds);
        else if (eyes != null) eyes.Hold(1f);
    }

    IEnumerator FromBlack(float seconds)
    {
        if (screenFade != null) yield return screenFade.FadeTo(0f, seconds);
        else if (eyes != null) eyes.Release();
    }

    void Play(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip, soundVolume);
    }
}