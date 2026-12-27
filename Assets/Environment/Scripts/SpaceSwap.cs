using System.Collections;
using StarterAssets;
using UnityEngine;

// One jump to another space. Make one of these objects for each jump.
// The lights of the space the player is in stutter, then cut out all at once.
// The player sits in the dark for a moment, a message shows, there is a hard cut,
// and the player is in the target space with its lights stuttering on.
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
    [SerializeField] bool surge = true;              // one last bright flash before the lights die
    [SerializeField] float darkHold = 1.5f;          // time in the dark before the message
    [SerializeField] float blackCutTime = 0.5f;      // a hard cut to black around the move (0 = no black)
    [SerializeField] float flickerOnTime = 1.5f;

    [Header("Message")]
    [Tooltip("The same text object as the wake-up intro, or another one.")]
    [SerializeField] IntroMessage introMessage;
    [SerializeField] string message = "Five more minutes.";

    [Header("Sound (all optional)")]
    [SerializeField] AudioClip flickerSound;     // electrical buzzing while the lights stutter
    [SerializeField] AudioClip blackoutSound;    // the sudden cut when everything dies
    [SerializeField] AudioClip arrivalSound;     // the new space's lights buzzing on
    [SerializeField, Range(0f, 1f)] float soundVolume = 0.8f;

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

        body = controller.GetComponent<CharacterController>();
        eyes = controller.GetComponent<EyeBlink>();
        sleepiness = controller.GetComponent<Sleepiness>();

        // A plain 2D sound source for the effects (the effects belong to the player, not the room).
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

        // 2. Sit in the dark.
        yield return new WaitForSeconds(darkHold);

        // 3. The message, over the dark.
        if (introMessage != null) yield return introMessage.Show(message);

        // 4. Hard cut to black, move the player, cut back.
        bool cut = blackCutTime > 0f && eyes != null;
        if (cut) eyes.Hold(1f);   // instant black, no eyelid animation

        Transform spawn = target.SpawnPoint;
        body.enabled = false;
        controller.transform.SetPositionAndRotation(
            spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
        body.enabled = true;
        target.MakeCurrent();

        if (cut)
        {
            yield return new WaitForSeconds(blackCutTime);
            eyes.Release();       // instant back to normal
        }

        // 5. The new space's lights stutter on.
        Play(arrivalSound);
        yield return target.FlickerIn(flickerOnTime);

        controller.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;
        running = false;
    }

    void Play(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip, soundVolume);
    }
}