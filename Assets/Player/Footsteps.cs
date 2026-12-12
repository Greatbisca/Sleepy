using UnityEngine;

// Put this on PlayerCapsule and drag some footstep clips into the Clips list.
// Plays a step each time the body has covered one stride, so the rhythm follows
// the real walking speed (slower when sleepy, and also during the pull to bed).
[RequireComponent(typeof(CharacterController), typeof(AudioSource))]
public class Footsteps : MonoBehaviour
{
    [SerializeField] AudioClip[] clips;

    [Header("Rhythm")]
    [SerializeField] float strideLength = 0.8f;      // metres between steps

    [Header("Sound")]
    [SerializeField, Range(0f, 1f)] float volume = 0.5f;
    [SerializeField, Range(0f, 0.5f)] float volumeVariation = 0.1f;
    [SerializeField, Range(0f, 0.3f)] float pitchVariation = 0.08f;

    CharacterController body;
    AudioSource source;
    Vector3 lastPosition;
    float distance;
    int lastClip = -1;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        source = GetComponent<AudioSource>();

        // The player's own steps: plain 2D sound, not placed in the room.
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        lastPosition = transform.position;
    }

    void Update()
    {
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;

        float moved = delta.magnitude;

        if (moved > 1f) return;        // teleported (e.g. back to bed), not walking
        if (!body.isGrounded) return;

        distance += moved;

        if (distance >= strideLength)
        {
            distance = 0f;
            Step();
        }
    }

    void Step()
    {
        if (clips == null || clips.Length == 0) return;

        // Never the same clip twice in a row.
        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == lastClip) index = (index + 1) % clips.Length;
        lastClip = index;

        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        float v = Mathf.Clamp01(volume + Random.Range(-volumeVariation, volumeVariation));
        source.PlayOneShot(clips[index], v);
    }
}