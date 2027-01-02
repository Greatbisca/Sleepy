using UnityEngine;
using UnityEngine.Video;

// Put this on an empty object, e.g. "HouseSilence".
// When the player leaves a space (the jump to the office), everything that belongs to it goes silent:
// alarms stop ringing and never ring again, the TV goes quiet, and any other sound you list is muted.
// When the player is back in that space, the TV and the other sounds come back.
public class SpaceSilence : MonoBehaviour
{
    [Tooltip("The space whose sounds these are, e.g. the house (the GameSpace on House Lights).")]
    [SerializeField] GameSpace space;

    [Header("Alarms")]
    [Tooltip("Every AlarmSequence of this space: the normal one and the nightmare one.")]
    [SerializeField] AlarmSequence[] alarmSequences;
    [Tooltip("Every alarm clock of this space, including the flying clock and the nightmare clocks.")]
    [SerializeField] AlarmClock[] alarms;

    [Header("TV")]
    [Tooltip("The video players on the TV (the loop video, and the news video). They pause and go quiet.")]
    [SerializeField] VideoPlayer[] videos;

    [Header("Other sounds")]
    [Tooltip("Any other Audio Source of this space: a hum, music, a radio...")]
    [SerializeField] AudioSource[] sources;

    bool silenced;
    bool[] videoWasPlaying;

    void OnEnable() { SpaceSwap.Blackout += OnBlackout; }
    void OnDisable() { SpaceSwap.Blackout -= OnBlackout; }

    void Start()
    {
        videoWasPlaying = new bool[videos != null ? videos.Length : 0];
    }

    // The screen has just gone black on a jump: cut the sounds of the place being left right now.
    void OnBlackout(GameSpace from, GameSpace to)
    {
        if (from == space) Silence();
    }

    void Update()
    {
        if (space == null) return;

        bool inside = GameSpace.Current == space;

        if (!inside && !silenced && GameSpace.Current != null) Silence();
        else if (inside && silenced) Restore();

        if (silenced) Enforce();
    }

    void Silence()
    {
        if (silenced) return;
        silenced = true;

        if (alarmSequences != null)
            foreach (AlarmSequence s in alarmSequences)
                if (s != null) s.Stop();

        if (alarms != null)
            foreach (AlarmClock a in alarms)
                if (a != null) a.ResetAlarm();

        if (videos != null)
        {
            for (int i = 0; i < videos.Length; i++)
            {
                VideoPlayer v = videos[i];
                if (v == null) continue;

                videoWasPlaying[i] = v.isPlaying;
                if (v.isPlaying) v.Pause();   // not drawn, and not paid for, while nobody is watching
            }
        }

        Enforce();
    }

    void Restore()
    {
        silenced = false;

        if (videos != null)
        {
            for (int i = 0; i < videos.Length; i++)
            {
                VideoPlayer v = videos[i];
                if (v == null) continue;

                AudioSource a = v.GetTargetAudioSource(0);
                if (a != null) a.mute = false;
                if (videoWasPlaying[i]) v.Play();
            }
        }

        if (sources != null)
            foreach (AudioSource s in sources)
                if (s != null) s.mute = false;
    }

    // Keeps things quiet even if another script tries to switch a sound back on.
    void Enforce()
    {
        if (videos != null)
        {
            foreach (VideoPlayer v in videos)
            {
                if (v == null) continue;
                AudioSource a = v.GetTargetAudioSource(0);
                if (a != null) a.mute = true;
            }
        }

        if (sources != null)
            foreach (AudioSource s in sources)
                if (s != null) s.mute = true;
    }
}