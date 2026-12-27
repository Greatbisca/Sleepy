using UnityEngine;

// Put this on a task object, next to its RoutineTask.
// While the player holds E, the prop is picked up, goes to the mouth (below the bottom
// of the screen, so it's "off camera"), moves about, and is put back at the end.
// A sound loops while E is held. If the player lets go, the prop goes back the way it came.
[RequireComponent(typeof(RoutineTask), typeof(AudioSource))]
public class TaskProp : MonoBehaviour
{
    [Tooltip("A CHILD object holding the model (no scripts on it). The original stays in place as the target; a copy does the moving.")]
    [SerializeField] Transform visual;

    [Header("Poses (relative to the camera: x right, y up, z forward; rotation in degrees)")]
    [SerializeField] Vector3 handPosition = new Vector3(0.22f, -0.18f, 0.5f);
    [SerializeField] Vector3 handRotation = new Vector3(25f, -20f, 0f);
    [SerializeField] Vector3 usePosition = new Vector3(0.03f, -0.5f, 0.25f);   // below the screen = in the mouth
    [SerializeField] Vector3 useRotation = new Vector3(70f, 0f, 0f);

    [Header("Motion while using it (brushing, stirring...)")]
    [SerializeField] Vector3 wobbleDirection = Vector3.right;
    [SerializeField] float wobbleAmount = 0.04f;
    [SerializeField] float wobbleSpeed = 14f;

    [Header("When it happens (fraction of the hold)")]
    [SerializeField, Range(0f, 1f)] float pickedUpAt = 0.12f;
    [SerializeField, Range(0f, 1f)] float atMouthAt = 0.25f;
    [SerializeField, Range(0f, 1f)] float leavesMouthAt = 0.9f;
    [SerializeField] float followSpeed = 2.5f;

    [Header("Sound")]
    [SerializeField] AudioClip holdSound;      // loops while E is held
    [SerializeField, Range(0f, 1f)] float holdVolume = 0.6f;
    [SerializeField] AudioClip finishSound;    // optional, played once when the task is done
    [SerializeField, Range(0f, 1f)] float finishVolume = 0.6f;

    [Header("Tuning (in Play mode, tick Preview and drag the slider)")]
    [SerializeField] bool preview;
    [SerializeField, Range(0f, 1f)] float previewProgress;

    RoutineTask task;
    AudioSource loopSource;
    AudioSource finishSource;
    Camera cam;
    Transform ghost;
    Renderer[] originalRenderers;
    Vector3 restPos;
    Quaternion restRot;
    float target;
    float shown;
    float soundVolume;
    bool pressing;
    bool originalVisible = true;

    void Awake()
    {
        task = GetComponent<RoutineTask>();

        loopSource = GetComponent<AudioSource>();
        loopSource.playOnAwake = false;
        loopSource.loop = true;
        loopSource.spatialBlend = 0f;

        // A second source for the one-shot, so the loop's fading volume doesn't affect it.
        finishSource = gameObject.AddComponent<AudioSource>();
        finishSource.playOnAwake = false;
        finishSource.spatialBlend = 0f;
        finishSource.outputAudioMixerGroup = loopSource.outputAudioMixerGroup;

        task.HoldChanged += OnHoldChanged;
        task.Completed += OnCompleted;
    }

    void Start()
    {
        cam = Camera.main;

        if (visual == null || visual == transform)
        {
            Debug.LogWarning("TaskProp: assign a CHILD object as Visual (not the task object itself).");
            enabled = false;
            return;
        }

        restPos = visual.position;
        restRot = visual.rotation;
        originalRenderers = visual.GetComponentsInChildren<Renderer>();

        // The original stays put as the target. A copy (without colliders) does the moving.
        ghost = Instantiate(visual.gameObject, visual.parent).transform;
        ghost.name = visual.name + " (in hand)";

        foreach (Collider c in ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ghost.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (task == null) return;
        task.HoldChanged -= OnHoldChanged;
        task.Completed -= OnCompleted;
    }

    void OnHoldChanged(float progress, bool isPressing)
    {
        target = progress;
        pressing = isPressing;
    }

    void OnCompleted()
    {
        target = 0f;
        pressing = false;
        if (finishSound != null) finishSource.PlayOneShot(finishSound, finishVolume);
    }

    void Update()
    {
        UpdateSound();
    }

    // After the camera has moved, so the prop doesn't lag behind the view.
    void LateUpdate()
    {
        if (ghost == null || cam == null) return;

        float goal = preview ? previewProgress : (task.IsDone ? 0f : target);
        shown = Mathf.MoveTowards(shown, goal, followSpeed * Time.deltaTime);

        bool active = shown > 0.001f;

        if (active == originalVisible)
        {
            originalVisible = !active;
            foreach (Renderer r in originalRenderers) r.enabled = originalVisible;
            ghost.gameObject.SetActive(active);
        }

        if (active)
        {
            Pose(shown, out Vector3 pos, out Quaternion rot);
            ghost.SetPositionAndRotation(pos, rot);
        }
    }

    void Pose(float p, out Vector3 pos, out Quaternion rot)
    {
        Transform c = cam.transform;
        Vector3 handPos = c.TransformPoint(handPosition);
        Quaternion handRot = c.rotation * Quaternion.Euler(handRotation);
        Vector3 usePos = c.TransformPoint(usePosition);
        Quaternion useRot = c.rotation * Quaternion.Euler(useRotation);

        if (p < pickedUpAt)
        {
            float k = Smooth(p, 0f, pickedUpAt);
            pos = Vector3.Lerp(restPos, handPos, k);
            rot = Quaternion.Slerp(restRot, handRot, k);
        }
        else if (p < atMouthAt)
        {
            float k = Smooth(p, pickedUpAt, atMouthAt);
            pos = Vector3.Lerp(handPos, usePos, k);
            rot = Quaternion.Slerp(handRot, useRot, k);
        }
        else if (p < leavesMouthAt)
        {
            // The wobble fades in and out so it never jumps.
            float fade = Mathf.Clamp01((p - atMouthAt) / 0.05f) * Mathf.Clamp01((leavesMouthAt - p) / 0.05f);
            float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAmount * fade;
            pos = usePos + c.TransformDirection(wobbleDirection) * wobble;
            rot = useRot;
        }
        else
        {
            float k = Smooth(p, leavesMouthAt, 1f);
            pos = Vector3.Lerp(usePos, handPos, k);
            rot = Quaternion.Slerp(useRot, handRot, k);
        }
    }

    static float Smooth(float p, float from, float to)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, p));
    }

    void UpdateSound()
    {
        if (holdSound == null) return;

        bool playing = pressing && !task.IsDone && target > 0.001f;
        soundVolume = Mathf.MoveTowards(soundVolume, playing ? holdVolume : 0f, 4f * Time.deltaTime);
        loopSource.volume = soundVolume;

        if (playing && !loopSource.isPlaying)
        {
            loopSource.clip = holdSound;
            loopSource.Play();
        }

        if (soundVolume <= 0f && loopSource.isPlaying) loopSource.Stop();
    }
}