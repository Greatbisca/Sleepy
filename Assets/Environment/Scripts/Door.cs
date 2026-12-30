using System.Collections.Generic;
using UnityEngine;

// Put this on a door: the object that swings, with its pivot on the hinge. The door needs a collider
// (on it or on a child), so the E prompt shows when you look at it.
// Doors start CLOSED. Press E to open, press E again to close.
//
// How the door knows what "closed" and "open" look like:
//  - Easiest: leave the door the way you want it CLOSED in the Scene, and set Open Angle
//    (try 90, or -90 if it swings the wrong way).
//  - Or pose the door by hand: right-click the component title > "Save current pose as CLOSED",
//    then turn the door open and use "Save current pose as OPEN".
public class Door : MonoBehaviour, IInteractable
{
    static readonly List<Door> all = new List<Door>();

    [Header("Swing")]
    [Tooltip("Degrees around the hinge (Y axis) when no open pose is saved. Use a negative number to swing the other way.")]
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openTime = 0.8f;

    [Header("Saved poses (use the right-click menu)")]
    [SerializeField] bool hasClosedPose;
    [SerializeField] Vector3 closedEuler;
    [SerializeField] bool hasOpenPose;
    [SerializeField] Vector3 openEuler;

    [Header("Locked")]
    [Tooltip("A locked door rattles and doesn't open until Unlock() is called.")]
    [SerializeField] bool locked;
    [Tooltip("Optional: the door stays locked until this task has appeared in the task list (for example 'Go to work').")]
    [SerializeField] RoutineTask lockedUntilTask;
    [Tooltip("With the task above: in the nightmare the door is never locked.")]
    [SerializeField] bool openInNightmare = true;

    [Header("Sound (all optional)")]
    [SerializeField] AudioClip openSound;
    [SerializeField] AudioClip closeSound;
    [SerializeField] AudioClip lockedSound;
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;

    Quaternion closedRot, openRot;
    float progress;   // 0 = closed, 1 = open
    float target;
    AudioSource source;

    public bool IsOpen => target > 0.5f;

    public bool IsLocked
    {
        get
        {
            if (locked) return true;
            if (lockedUntilTask == null) return false;
            if (openInNightmare && GameFlow.Instance != null && GameFlow.Instance.IsNightmare) return false;
            return lockedUntilTask.IsLocked && !lockedUntilTask.IsDone;
        }
    }
    public bool CanInteract => true;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Awake()
    {
        closedRot = hasClosedPose ? Quaternion.Euler(closedEuler) : transform.localRotation;
        openRot = hasOpenPose ? Quaternion.Euler(openEuler) : closedRot * Quaternion.Euler(0f, openAngle, 0f);

        transform.localRotation = closedRot;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.minDistance = 1.5f;
        source.maxDistance = 15f;
    }

    void Update()
    {
        if (Mathf.Approximately(progress, target)) return;

        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / Mathf.Max(0.05f, openTime));
        transform.localRotation = Quaternion.Slerp(closedRot, openRot, Mathf.SmoothStep(0f, 1f, progress));
    }

    public void Interact()
    {
        if (IsLocked)
        {
            Play(lockedSound);
            return;
        }

        if (IsOpen) Close(); else Open();
    }

    public void Open()
    {
        if (IsOpen || IsLocked) return;
        target = 1f;
        Play(openSound);
    }

    public void Close()
    {
        if (!IsOpen) return;
        target = 0f;
        Play(closeSound);
    }

    public void Unlock() { locked = false; }
    public void Lock() { locked = true; }

    void Play(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip, volume);
    }

    // Used by the body that walks itself to bed: any closed door near it opens.
    public static void OpenAllNear(Vector3 position, float radius)
    {
        for (int i = 0; i < all.Count; i++)
        {
            Door d = all[i];
            if (d.IsOpen || d.IsLocked) continue;
            if ((d.transform.position - position).sqrMagnitude < radius * radius) d.Open();
        }
    }

    public static void CloseAll()
    {
        for (int i = 0; i < all.Count; i++) all[i].Close();
    }

#if UNITY_EDITOR
    [ContextMenu("Save current pose as CLOSED")]
    void SaveClosed()
    {
        UnityEditor.Undo.RecordObject(this, "Save door closed pose");
        closedEuler = transform.localEulerAngles;
        hasClosedPose = true;
    }

    [ContextMenu("Save current pose as OPEN")]
    void SaveOpen()
    {
        UnityEditor.Undo.RecordObject(this, "Save door open pose");
        openEuler = transform.localEulerAngles;
        hasOpenPose = true;
    }

    [ContextMenu("Show closed pose")]
    void ShowClosed()
    {
        if (!hasClosedPose) return;
        UnityEditor.Undo.RecordObject(transform, "Show closed pose");
        transform.localEulerAngles = closedEuler;
    }

    [ContextMenu("Show open pose")]
    void ShowOpen()
    {
        if (!hasOpenPose) return;
        UnityEditor.Undo.RecordObject(transform, "Show open pose");
        transform.localEulerAngles = openEuler;
    }
#endif
}