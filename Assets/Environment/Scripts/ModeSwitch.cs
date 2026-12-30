using UnityEngine;

// Put this on an object that is always active (not one of the objects in the lists).
// "Normal Only" objects exist in the normal morning and vanish in the nightmare.
// "Nightmare Only" objects appear when the nightmare starts and vanish when it ends.
// Use it for the changed paintings, the weird alarms, anything that should differ.
// Tip: untick "Nightmare Only" objects in the Inspector so they start hidden.
public class ModeSwitch : MonoBehaviour
{
    [SerializeField] GameObject[] normalOnly;
    [SerializeField] GameObject[] nightmareOnly;

    void Start()
    {
        Apply();

        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    void OnPhaseChanged(GameFlow.Phase phase)
    {
        Apply();
    }

    void Apply()
    {
        bool nightmare = GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

        foreach (GameObject o in normalOnly)
            if (o != null) o.SetActive(!nightmare);

        foreach (GameObject o in nightmareOnly)
            if (o != null) o.SetActive(nightmare);
    }
}