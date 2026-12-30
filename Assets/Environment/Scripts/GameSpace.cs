using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on the root of each place the player can be (house, office, ...).
// It knows where the player appears when they jump here, and which lights belong to it.
// Directional lights (the moon / sun) are never touched: they belong to the whole scene.
public class GameSpace : MonoBehaviour
{
    // The space the player is in right now.
    public static GameSpace Current { get; private set; }

    [Tooltip("Tick this on the space the game starts in. Only one.")]
    [SerializeField] bool startsHere;

    [Tooltip("Empty object on the floor where the player appears when they jump here. Its blue arrow is the way they face.")]
    [SerializeField] Transform spawnPoint;

    [Tooltip("Shown as a title when the player arrives here, e.g. OFFICE. Leave empty for no title.")]
    [SerializeField] string areaName;

    [Header("Which lights belong to this space (use either, or both)")]
    [Tooltip("Every light under these objects belongs to this space.")]
    [SerializeField] Transform[] lightRoots;

    [Tooltip("Every light whose position is inside one of these colliders belongs to this space. " +
             "Use a Box Collider with Is Trigger ticked around the space. Works even if all the lights are under one object.")]
    [SerializeField] Collider[] areas;

    readonly List<Light> lights = new List<Light>();
    readonly Dictionary<Light, float> original = new Dictionary<Light, float>();

    public Transform SpawnPoint => spawnPoint;
    public string AreaName => areaName;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = null;

    void Awake()
    {
        bool hasRoots = lightRoots != null && lightRoots.Length > 0;
        bool hasAreas = areas != null && areas.Length > 0;

        if (hasRoots)
        {
            foreach (Transform root in lightRoots)
            {
                if (root == null) continue;
                foreach (Light l in root.GetComponentsInChildren<Light>(true)) TryAdd(l);
            }
        }

        if (hasAreas)
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (Collider area in areas)
                {
                    if (area != null && area.bounds.Contains(l.transform.position))
                    {
                        TryAdd(l);
                        break;
                    }
                }
            }
        }

        // Nothing set up: use every light under this object.
        if (!hasRoots && !hasAreas)
        {
            foreach (Light l in GetComponentsInChildren<Light>(true)) TryAdd(l);
        }

        if (startsHere) Current = this;
    }

    // Remembers a light that is on at the start, and how bright it is.
    void TryAdd(Light l)
    {
        if (l == null || !l.enabled || l.type == LightType.Directional || lights.Contains(l)) return;

        lights.Add(l);
        original[l] = l.intensity;
    }

    void Start()
    {
        // The lights of spaces the player isn't in start off. It saves performance, especially on the web.
        if (Current != null && Current != this) SetLightsInstant(false);
    }

    // Says the player is in this space now (doesn't touch the lights).
    public void MakeCurrent()
    {
        Current = this;
    }

    // Straight there, no animation: the old space's lights go off, this one's come on.
    public void EnterNow()
    {
        if (Current != null && Current != this) Current.SetLightsInstant(false);

        SetLightsInstant(true);
        Current = this;
    }

    public void SetLightsInstant(bool on)
    {
        foreach (Light l in lights)
        {
            l.intensity = on ? original[l] : 0f;
            l.enabled = on;   // switching them off saves performance while the player is elsewhere
        }
    }

    // The lights flicker and go out.
    public IEnumerator FadeOut(float seconds, float flicker)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, k);
            float burst = Mathf.Sin(k * Mathf.PI);   // the flicker is strongest in the middle

            for (int i = 0; i < lights.Count; i++)
            {
                float noise = Mathf.PerlinNoise(Time.time * 25f, i * 3.7f);
                lights[i].intensity = original[lights[i]] * fade * (1f - flicker * burst * noise);
            }

            yield return null;
        }

        SetLightsInstant(false);
    }

    // The lights stutter, getting worse, then all cut out at the same instant.
    public IEnumerator FlickerOut(float seconds, bool surge)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            float threshold = Mathf.Lerp(0.3f, 0.6f, k);   // more and more dips as time goes on

            for (int i = 0; i < lights.Count; i++)
            {
                float noise = Mathf.PerlinNoise(Time.time * 14f, i * 5.3f);
                lights[i].intensity = original[lights[i]] * (noise < threshold ? 0.08f : 1f);
            }

            yield return null;
        }

        // One last surge of brightness, then everything dies at once.
        if (surge)
        {
            foreach (Light l in lights) l.intensity = original[l] * 1.8f;
            yield return new WaitForSeconds(0.08f);
        }

        SetLightsInstant(false);
    }

    // The lights stutter on from dark, more and more of them staying lit, until all are on.
    public IEnumerator FlickerIn(float seconds)
    {
        foreach (Light l in lights)
        {
            l.intensity = 0f;
            l.enabled = true;
        }

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            float threshold = Mathf.Lerp(0.65f, 0.3f, k);   // fewer and fewer dips

            for (int i = 0; i < lights.Count; i++)
            {
                float noise = Mathf.PerlinNoise(Time.time * 14f, i * 5.3f + 50f);
                lights[i].intensity = original[lights[i]] * (noise > threshold ? 1f : 0f);
            }

            yield return null;
        }

        SetLightsInstant(true);
    }

    // The lights fade on, starting from dark.
    public IEnumerator FadeIn(float seconds)
    {
        foreach (Light l in lights)
        {
            l.intensity = 0f;
            l.enabled = true;
        }

        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            foreach (Light l in lights) l.intensity = original[l] * k;
            yield return null;
        }

        SetLightsInstant(true);
    }

    void OnDrawGizmosSelected()
    {
        if (spawnPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnPoint.position, 0.3f);
            Gizmos.DrawRay(spawnPoint.position, spawnPoint.forward * 0.8f);
        }

        // Lights picked up by the areas show as small yellow spheres once the game runs.
        if (!Application.isPlaying) return;
        Gizmos.color = Color.yellow;
        foreach (Light l in lights)
            if (l != null) Gizmos.DrawWireSphere(l.transform.position, 0.2f);
    }
}