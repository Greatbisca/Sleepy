using UnityEngine;

// Put this on an object with an Audio Source: a looping ambient sound (clip assigned).
// The sound plays only while the player is in the chosen space, fading in and out as they
// jump between spaces. Leave Space empty for a sound that plays everywhere.
[RequireComponent(typeof(AudioSource))]
public class SpaceAmbience : MonoBehaviour
{
    [Tooltip("The space this sound belongs to. Leave empty to play everywhere.")]
    [SerializeField] GameSpace space;
    [SerializeField, Range(0f, 1f)] float volume = 0.15f;
    [SerializeField] float fadeTime = 2f;

    AudioSource source;
    float current;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;   // heard evenly everywhere, not placed in the room
        source.volume = 0f;
    }

    void Update()
    {
        bool shouldPlay = space == null || GameSpace.Current == space;
        float goal = shouldPlay ? volume : 0f;

        current = Mathf.MoveTowards(current, goal, volume / Mathf.Max(0.01f, fadeTime) * Time.deltaTime);
        source.volume = current;

        if (current > 0f && !source.isPlaying) source.Play();
        if (current <= 0f && source.isPlaying) source.Stop();
    }
}