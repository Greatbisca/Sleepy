using System;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

// Lights that only exist near the player.
//
// Every light under the Light Roots starts OFF. When the player gets within Turn On Distance a light
// flickers on (with a little electric noise) and stays on. When the player is far away it is switched
// off again, and at most Max Lights On are ever lit at the same time, so the cost stays the same
// however big the office is.
//
// It can live next to a GameSpace that also owns these lights: lights far from the player are kept off
// even if the GameSpace switches them on (e.g. when the player arrives in the office), and the real
// brightness of every light is remembered before the GameSpace can touch it.
[DefaultExecutionOrder(-200)]
public class ProximityLights : MonoBehaviour
{
    enum LightState { Off, Starting, On }

    class Entry
    {
        public Light light;
        public Transform t;
        public float intensity;
        public LightState state;
        public float delay;       // wait before the flicker begins
        public float flicker;     // flicker time left
        public float nextToggle;  // when the flicker flips on/off next
        public float dist;
    }

    [Header("Lights")]
    [Tooltip("Parents of the lights, for example Office Lights and Hallway Lights. All Lights below them are used.")]
    [SerializeField] Transform[] lightRoots;
    [Tooltip("Lights under these objects are left alone: they are never switched off by distance " +
             "(e.g. Hallway Lights, so they stay on). Use it when they sit inside one of the Light Roots.")]
    [SerializeField] Transform[] ignoreRoots;
    [Tooltip("Optional. The lights only work while the player is in this space.")]
    [SerializeField] GameSpace space;
    [Tooltip("Shadows are the expensive part of a light, especially on the web.")]
    [SerializeField] bool disableShadows = true;

    [Header("Distance")]
    [SerializeField] float turnOnDistance = 14f;
    [Tooltip("Bigger than Turn On Distance, so a light at the edge doesn't switch on and off.")]
    [SerializeField] float turnOffDistance = 18f;
    [Tooltip("The most lights lit at once. The nearest ones win.")]
    [SerializeField] int maxLightsOn = 12;
    [SerializeField] float checkInterval = 0.15f;

    [Header("Flicker")]
    [SerializeField] Vector2 flickerSeconds = new Vector2(0.3f, 0.9f);
    [Tooltip("Random wait before a light starts flickering, so a row of lights doesn't turn on all at once.")]
    [SerializeField] Vector2 startDelay = new Vector2(0f, 0.3f);

    [Header("Sound")]
    [Tooltip("Played from the light when it starts to flicker (a buzz, a click). One is picked at random.")]
    [SerializeField] AudioClip[] turnOnSounds;
    [SerializeField, Range(0f, 1f)] float volume = 0.7f;
    [SerializeField] float soundMaxDistance = 25f;
    [Tooltip("Chance that a light which starts to flicker makes a noise. Lower = rarer.")]
    [SerializeField, Range(0f, 1f)] float soundChance = 0.3f;
    [Tooltip("After a noise, the next one has to wait a random time between these two numbers (seconds).")]
    [SerializeField] Vector2 secondsBetweenSounds = new Vector2(3f, 9f);

    Entry[] entries;
    float[] keys;
    int[] order;
    bool[] wanted;
    readonly List<Entry> flickering = new List<Entry>();

    AudioSource[] sources;
    int nextSource;
    float nextSoundTime;

    Transform player;
    float checkTimer;

    // Runs before every other script's Awake and Start, so the brightness we remember is the real one
    // (the GameSpace switches its lights off, and sets their intensity to 0, in its own Start).
    void Awake()
    {
        var ignored = new HashSet<Light>();
        if (ignoreRoots != null)
            foreach (Transform root in ignoreRoots)
                if (root != null)
                    foreach (Light l in root.GetComponentsInChildren<Light>(true)) ignored.Add(l);

        var seen = new HashSet<Light>();
        var found = new List<Entry>();
        if (lightRoots != null)
        {
            foreach (Transform root in lightRoots)
            {
                if (root == null) continue;

                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional || ignored.Contains(l) || !seen.Add(l)) continue;

                    var e = new Entry { light = l, t = l.transform, intensity = l.intensity };
                    if (disableShadows) l.shadows = LightShadows.None;
                    l.enabled = false;
                    found.Add(e);
                }
            }
        }

        entries = found.ToArray();
        keys = new float[entries.Length];
        order = new int[entries.Length];
        wanted = new bool[entries.Length];
    }

    void Start()
    {
        FirstPersonController controller = FindFirstObjectByType<FirstPersonController>();
        if (controller != null) player = controller.transform;

        sources = new AudioSource[4];
        for (int i = 0; i < sources.Length; i++)
        {
            var go = new GameObject("LightSound " + i);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = soundMaxDistance;
            sources[i] = s;
        }
    }

    void Update()
    {
        if (player == null || entries == null) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = checkInterval;
            Check();
        }

        UpdateFlicker();
    }

    void Check()
    {
        bool active = space == null || GameSpace.Current == space;
        Vector3 p = player.position;

        int candidates = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            Entry e = entries[i];
            e.dist = Vector3.Distance(p, e.t.position);

            // Far from the player and not started: it stays off, whoever else tried to switch it on.
            if (e.state == LightState.Off && e.light.enabled) e.light.enabled = false;

            float limit = e.state == LightState.Off ? turnOnDistance : turnOffDistance;
            wanted[i] = active && e.dist < limit;

            keys[i] = wanted[i] ? e.dist : float.MaxValue;
            order[i] = i;
            if (wanted[i]) candidates++;
        }

        // Too many wanted: only the nearest ones are allowed.
        if (candidates > maxLightsOn)
        {
            Array.Sort(keys, order);
            for (int k = maxLightsOn; k < order.Length; k++) wanted[order[k]] = false;
        }

        for (int i = 0; i < entries.Length; i++)
        {
            Entry e = entries[i];

            if (wanted[i] && e.state == LightState.Off) StartLight(e);
            else if (!wanted[i] && e.state != LightState.Off) StopLight(e);
        }
    }

    void StartLight(Entry e)
    {
        e.state = LightState.Starting;
        e.light.enabled = false;   // dark until its flicker begins
        e.delay = UnityEngine.Random.Range(startDelay.x, startDelay.y);
        e.flicker = UnityEngine.Random.Range(flickerSeconds.x, flickerSeconds.y);
        e.nextToggle = 0f;
        flickering.Add(e);
    }

    void StopLight(Entry e)
    {
        e.state = LightState.Off;
        e.light.enabled = false;
        e.light.intensity = e.intensity;
        flickering.Remove(e);
    }

    void UpdateFlicker()
    {
        for (int i = flickering.Count - 1; i >= 0; i--)
        {
            Entry e = flickering[i];

            if (e.delay > 0f)
            {
                e.delay -= Time.deltaTime;
                if (e.delay > 0f) continue;
                PlaySound(e.t.position);   // the noise starts together with the flicker
            }

            e.flicker -= Time.deltaTime;

            if (e.flicker <= 0f)
            {
                e.light.enabled = true;
                e.light.intensity = e.intensity;
                e.state = LightState.On;
                flickering.RemoveAt(i);
                continue;
            }

            e.nextToggle -= Time.deltaTime;
            if (e.nextToggle <= 0f)
            {
                e.nextToggle = UnityEngine.Random.Range(0.03f, 0.12f);
                bool on = UnityEngine.Random.value > 0.45f;
                e.light.enabled = on;
                e.light.intensity = e.intensity * UnityEngine.Random.Range(0.3f, 1.1f);
            }
        }
    }

    void PlaySound(Vector3 position)
    {
        if (turnOnSounds == null || turnOnSounds.Length == 0) return;
        if (Time.time < nextSoundTime) return;
        if (UnityEngine.Random.value > soundChance) return;

        AudioClip clip = turnOnSounds[UnityEngine.Random.Range(0, turnOnSounds.Length)];
        if (clip == null) return;

        nextSoundTime = Time.time + UnityEngine.Random.Range(secondsBetweenSounds.x, secondsBetweenSounds.y);
        AudioSource s = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;

        s.transform.position = position;
        s.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
        s.PlayOneShot(clip, volume);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}