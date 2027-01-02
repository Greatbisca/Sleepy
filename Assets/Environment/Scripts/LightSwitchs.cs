using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on an empty object with a small BoxCollider placed over the wall switch.
// Press E to turn the lights of that room on / off.
public class LightSwitch : MonoBehaviour, IInteractable
{
    [Header("What it controls")]
    [Tooltip("The parent of the room's lights (e.g. 'Ceilling Lights'). Every Light under it is controlled.")]
    [SerializeField] Transform lightsRoot;
    [Tooltip("Extra single lights, if needed.")]
    [SerializeField] Light[] extraLights;

    [Tooltip("Optional: the lamp models. Their glow (emission) goes off with the light.")]
    [SerializeField] Renderer[] lampRenderers;

    [Header("Behaviour")]
    [SerializeField] bool startOn = true;
    [Tooltip("A quick flicker when turning on.")]
    [SerializeField] bool flickerOnTurnOn = true;

    [Header("Nightmare")]
    [Tooltip("In the nightmare this light won't stay on: it flickers when the player tries, then goes out (e.g. the bathroom).")]
    [SerializeField] bool failsInNightmare;
    [SerializeField] AudioClip failBuzzSound;

    [Tooltip("In the nightmare, while this light is on, it flickers every now and then (e.g. the living room).")]
    [SerializeField] bool flickersInNightmare;
    [Tooltip("Random time between flickers, in seconds (min, max).")]
    [SerializeField] Vector2 secondsBetweenFlickers = new Vector2(6f, 20f);

    [Header("Sound")]
    [SerializeField] AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] float clickVolume = 0.8f;

    readonly List<Light> lights = new List<Light>();
    readonly List<Color> emissions = new List<Color>();
    AudioSource source;
    Coroutine flicker;
    bool on;

    bool dead;   // a nightmare light that has already failed: it stays dead, the prompt doesn't even show

    public bool CanInteract => !dead;

    void Awake()
    {
        if (lightsRoot != null) lights.AddRange(lightsRoot.GetComponentsInChildren<Light>(true));
        if (extraLights != null) lights.AddRange(extraLights);

        foreach (Renderer r in lampRenderers)
        {
            Color c = Color.black;
            if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_EmissionColor"))
                c = r.sharedMaterial.GetColor("_EmissionColor");
            emissions.Add(c);
        }

        if (clickSound != null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.maxDistance = 12f;
        }
        else if (failBuzzSound != null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.maxDistance = 12f;
        }

        on = startOn;
    }

    void Start()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;

        ApplyEmission(on);
        if (!on) SetLights(false);
    }

    float nextFlicker;

    void Update()
    {
        if (!flickersInNightmare || !on || flicker != null) return;
        if (GameFlow.Instance == null || !GameFlow.Instance.IsNightmare) return;

        if (nextFlicker <= 0f) nextFlicker = Time.time + Random.Range(secondsBetweenFlickers.x, secondsBetweenFlickers.y);
        if (Time.time < nextFlicker) return;

        nextFlicker = 0f;
        flicker = StartCoroutine(FlickerOn());   // stutters, then stays on
    }

    // The house's own light handling (GameSpace) can switch lights back on; when the switch is off, keep them off.
    void LateUpdate()
    {
        if (on || flicker != null) return;
        // (cheap: only runs while switched off)
        for (int i = 0; i < lights.Count; i++)
            if (lights[i] != null && lights[i].enabled) lights[i].enabled = false;
    }

    void OnEnable()  { WakeUpSequence.WokeInBed += SwitchOff; }
    void OnDisable() { WakeUpSequence.WokeInBed -= SwitchOff; }

    // Every time he wakes up in bed the lights are off again.
    void SwitchOff()
    {
        if (flicker != null) StopCoroutine(flicker);
        flicker = null;
        on = false;
        SetLights(false);
        ApplyEmission(false);
    }

    public void Interact()
    {
        on = !on;
        if (clickSound != null && source != null) source.PlayOneShot(clickSound, clickVolume);

        if (flicker != null) StopCoroutine(flicker);
        flicker = null;

        if (on && failsInNightmare && GameFlow.Instance != null && GameFlow.Instance.IsNightmare)
        {
            flicker = StartCoroutine(FlickerAndDie());
            return;
        }

        if (on && flickerOnTurnOn) flicker = StartCoroutine(FlickerOn());
        else
        {
            SetLights(on);
            ApplyEmission(on);
        }
    }

    // Nightmare: the light tries to come on, stutters, and dies. The switch stays "off".
    IEnumerator FlickerAndDie()
    {
        if (failBuzzSound != null && source != null) source.PlayOneShot(failBuzzSound, clickVolume);

        int blinks = Random.Range(4, 7);
        for (int i = 0; i < blinks; i++)
        {
            SetLights(true);  ApplyEmission(true);
            yield return new WaitForSeconds(Random.Range(0.03f, 0.14f));
            SetLights(false); ApplyEmission(false);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.25f));
        }

        on = false;
        flicker = null;
        dead = true;   // it never comes on again during this nightmare
    }

    void OnPhaseChanged(GameFlow.Phase phase)
    {
        if (phase == GameFlow.Phase.Normal) dead = false;   // the nightmare is over: it works again
    }

    void OnDestroy()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
    }

    IEnumerator FlickerOn()
    {
        int blinks = Random.Range(2, 4);
        for (int i = 0; i < blinks; i++)
        {
            SetLights(true);  ApplyEmission(true);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            SetLights(false); ApplyEmission(false);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
        }
        SetLights(true);
        ApplyEmission(true);
        flicker = null;
    }

    void SetLights(bool value)
    {
        for (int i = 0; i < lights.Count; i++)
            if (lights[i] != null) lights[i].enabled = value;
    }

    void ApplyEmission(bool value)
    {
        for (int i = 0; i < lampRenderers.Length; i++)
        {
            Renderer r = lampRenderers[i];
            if (r == null || !r.material.HasProperty("_EmissionColor")) continue;
            r.material.SetColor("_EmissionColor", value ? emissions[i] : Color.black);
        }
    }
}