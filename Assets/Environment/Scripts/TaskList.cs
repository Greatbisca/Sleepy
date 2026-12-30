using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Put this on the small text in the top-right corner of the Canvas.
// Tasks register themselves; locked tasks stay hidden until they unlock, and
// finished ones get crossed out and then disappear.
[RequireComponent(typeof(TextMeshProUGUI), typeof(CanvasGroup))]
public class TaskList : MonoBehaviour
{
    public static TaskList Instance { get; private set; }

    [SerializeField] float fadeInTime = 1.5f;
    [SerializeField] float doneStaysFor = 2.5f;   // seconds a finished task stays crossed out

    [Header("Reset")]
    [Tooltip("All tasks start over when the player falls asleep and the nightmare begins.")]
    [SerializeField] bool resetWhenNightmareStarts = true;
    [Tooltip("All tasks start over again when the nightmare ends and the player wakes up normally.")]
    [SerializeField] bool resetWhenNightmareEnds = true;

    class Entry
    {
        public RoutineTask task;
        public bool done;
    }

    readonly List<Entry> entries = new List<Entry>();
    readonly List<RoutineTask> allTasks = new List<RoutineTask>();   // every task, even finished ones that left the list
    TextMeshProUGUI text;
    CanvasGroup group;
    int pending;
    int lastLocked;

    public int Pending => pending;
    public event Action AllTasksDone;

    void Awake()
    {
        Instance = this;
        text = GetComponent<TextMeshProUGUI>();
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        text.text = "";
    }

    void Start()
    {
        // No wake-up intro in the scene? Then just show the list straight away.
        if (FindFirstObjectByType<WakeUpSequence>() == null) Show();

        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    void OnPhaseChanged(GameFlow.Phase phase)
    {
        if (phase == GameFlow.Phase.Nightmare && resetWhenNightmareStarts) ResetAll();
        if (phase == GameFlow.Phase.Normal && resetWhenNightmareEnds) ResetAll();
    }

    // Every task becomes new again. The list is hidden until the wake-up intro shows it again.
    public void ResetAll()
    {
        StopAllCoroutines();

        entries.Clear();
        pending = 0;
        lastLocked = -1;

        foreach (RoutineTask t in allTasks)
        {
            t.ResetTask();
            entries.Add(new Entry { task = t });
            pending++;
        }

        group.alpha = 0f;
        Refresh();
    }

    void Update()
    {
        // Reveal tasks as they unlock (e.g. when the last alarm is turned off).
        int locked = 0;
        foreach (Entry e in entries)
            if (!e.done && e.task.IsLocked) locked++;

        if (locked != lastLocked)
        {
            lastLocked = locked;
            Refresh();
        }
    }

    // The wake-up intro calls this once the player has control.
    public void Show()
    {
        StartCoroutine(FadeIn());
    }

    // True when every task of an earlier stage is done.
    public bool EarlierStagesDone(int stage)
    {
        return entries.TrueForAll(e => e.task.Stage >= stage || e.done);
    }

    public void Register(RoutineTask task)
    {
        if (!allTasks.Contains(task)) allTasks.Add(task);
        entries.Add(new Entry { task = task });
        pending++;
        Refresh();
    }

    public void Complete(RoutineTask task)
    {
        Entry entry = entries.Find(e => e.task == task);
        if (entry == null || entry.done) return;

        entry.done = true;
        pending--;
        Refresh();
        StartCoroutine(RemoveLater(entry));

        if (pending == 0) AllTasksDone?.Invoke();
    }

    IEnumerator RemoveLater(Entry entry)
    {
        yield return new WaitForSeconds(doneStaysFor);
        entries.Remove(entry);
        Refresh();
    }

    IEnumerator FadeIn()
    {
        for (float t = 0f; t < fadeInTime; t += Time.deltaTime)
        {
            group.alpha = t / fadeInTime;
            yield return null;
        }

        group.alpha = 1f;
    }

    void Refresh()
    {
        var sb = new StringBuilder();

        foreach (Entry e in entries)
        {
            // Locked tasks stay hidden until they unlock.
            if (!e.done && e.task.IsLocked) continue;

            if (e.done) sb.AppendLine("<alpha=#77><s>" + e.task.Title + "</s><alpha=#FF>");
            else sb.AppendLine(e.task.Title);
        }

        text.text = sb.ToString();
    }
}