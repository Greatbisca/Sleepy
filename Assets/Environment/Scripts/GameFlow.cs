using System;
using UnityEngine;

// Put this on an empty object called "GameFlow".
// It remembers which part of the story the game is in: the normal morning, or the nightmare
// that starts the first time the player falls asleep again.
public class GameFlow : MonoBehaviour
{
    public enum Phase { Normal, Nightmare }

    public static GameFlow Instance { get; private set; }

    [Tooltip("Tick to start the game inside the nightmare. Handy for testing.")]
    [SerializeField] bool startInNightmare;

    public Phase Current { get; private set; } = Phase.Normal;
    public bool IsNightmare => Current == Phase.Nightmare;
    public bool NightmareHappened { get; private set; }

    public event Action<Phase> PhaseChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    void Awake()
    {
        Instance = this;

        if (startInNightmare)
        {
            Current = Phase.Nightmare;
            NightmareHappened = true;
        }
    }

    // Called when the body is put back in bed after falling asleep.
    // Only the first time starts the nightmare.
    public void FellAsleep()
    {
        if (NightmareHappened) return;

        NightmareHappened = true;
        SetPhase(Phase.Nightmare);
    }

    public void EndNightmare()
    {
        SetPhase(Phase.Normal);
    }

    void SetPhase(Phase phase)
    {
        if (Current == phase) return;

        Current = phase;
        PhaseChanged?.Invoke(phase);
    }
}