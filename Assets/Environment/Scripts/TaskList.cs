using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Put this on the small text in the top-right corner of the Canvas.
// Tasks register themselves; finished ones get crossed out and then disappear.
[RequireComponent(typeof(TextMeshProUGUI), typeof(CanvasGroup))]
public class TaskList : MonoBehaviour
{
    public static TaskList Instance { get; private set; }

    [SerializeField] float fadeInTime = 1.5f;
    [SerializeField] float doneStaysFor = 2.5f;   // seconds a finished task stays crossed out

    class Entry
    {
        public RoutineTask task;
        public bool done;
    }

    readonly List<Entry> entries = new List<Entry>();
    TextMeshProUGUI text;
    CanvasGroup group;
    int pending;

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
    }

    // The wake-up intro calls this once the player has control.
    public void Show()
    {
        StartCoroutine(FadeIn());
    }

    public void Register(RoutineTask task)
    {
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
            // "Leave for work" stays hidden until everything else is done.
            if (e.task.IsFinal && !e.done && pending > 1) continue;

            if (e.done) sb.AppendLine("<alpha=#77><s>" + e.task.Title + "</s><alpha=#FF>");
            else sb.AppendLine(e.task.Title);
        }

        text.text = sb.ToString();
    }
}