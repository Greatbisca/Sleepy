using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

// Put this on the figure that chases the player in the office (it needs a NavMeshAgent).
// In the nightmare, once the player is in the office and has control, the figure appears
// and starts after them. When it reaches the player: black screen, a message, and the
// player wakes up again at home, with everything back to normal.
// Don't leave a Collider on the figure, and don't put it in a ModeSwitch list.
[RequireComponent(typeof(NavMeshAgent))]
public class NightmareChaser : MonoBehaviour
{
    enum State { Idle, Waiting, Chasing, Caught }

    [Header("Where")]
    [Tooltip("The space the chase happens in.")]
    [SerializeField] GameSpace officeSpace;
    [Tooltip("Empty object on the NavMesh where the figure appears.")]
    [SerializeField] Transform startPoint;

    [Header("Chase")]
    [SerializeField] float startDelay = 3f;          // standing there, before it starts moving
    [SerializeField] float startSpeed = 1.6f;
    [SerializeField] float topSpeed = 3.4f;
    [SerializeField] float secondsToTopSpeed = 40f;
    [SerializeField] float catchDistance = 1.2f;

    [Header("When caught")]
    [SerializeField] ScreenFade screenFade;
    [SerializeField] IntroMessage introMessage;
    [SerializeField] string message = "Stop running away from your responsibilities.";
    [SerializeField] float fadeToBlackTime = 0.3f;
    [SerializeField] AudioClip caughtSound;
    [SerializeField, Range(0f, 1f)] float caughtVolume = 1f;

    NavMeshAgent agent;
    FirstPersonController controller;
    Transform player;
    Sleepiness sleepiness;
    AutoWalkToBed autoWalk;
    WakeUpSequence wakeUp;
    AudioSource source;
    State state;
    float timer;
    float chaseTime;
    float repath;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = false;   // off until the chase starts, so it doesn't complain about the NavMesh
        SetVisible(false);
    }

    void Start()
    {
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || officeSpace == null || startPoint == null)
        {
            Debug.LogWarning("NightmareChaser: needs a player in the scene, an Office Space and a Start Point.");
            return;
        }

        player = controller.transform;
        sleepiness = controller.GetComponent<Sleepiness>();
        autoWalk = controller.GetComponent<AutoWalkToBed>();
        wakeUp = controller.GetComponent<WakeUpSequence>();

        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    void Update()
    {
        if (player == null) return;

        bool inChaseZone = GameFlow.Instance != null && GameFlow.Instance.IsNightmare
                           && GameSpace.Current == officeSpace;

        switch (state)
        {
            case State.Idle:
                if (inChaseZone) Appear();
                break;

            case State.Waiting:
                if (!inChaseZone) { Hide(); break; }

                if (controller.enabled) timer -= Time.deltaTime;   // counts down once the player has control
                if (timer <= 0f)
                {
                    state = State.Chasing;
                    chaseTime = 0f;
                }
                break;

            case State.Chasing:
                if (!inChaseZone) { Hide(); break; }
                Chase();
                break;
        }
    }

    void Appear()
    {
        agent.enabled = true;

        if (!agent.Warp(startPoint.position))
            Debug.LogWarning("NightmareChaser: the Start Point is not on the NavMesh. Bake the NavMesh in the office.");

        agent.isStopped = true;
        SetVisible(true);
        timer = startDelay;
        state = State.Waiting;
    }

    void Hide()
    {
        if (agent.enabled) agent.enabled = false;
        SetVisible(false);
        state = State.Idle;
    }

    void Chase()
    {
        chaseTime += Time.deltaTime;
        agent.isStopped = false;
        agent.speed = Mathf.Lerp(startSpeed, topSpeed, chaseTime / Mathf.Max(0.01f, secondsToTopSpeed));

        repath -= Time.deltaTime;
        if (repath <= 0f)
        {
            agent.SetDestination(player.position);
            repath = 0.2f;
        }

        Vector3 d = player.position - transform.position;
        d.y = 0f;

        if (d.magnitude < catchDistance && controller.enabled)
            StartCoroutine(Caught());
    }

    IEnumerator Caught()
    {
        state = State.Caught;
        agent.isStopped = true;

        controller.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;
        if (caughtSound != null) source.PlayOneShot(caughtSound, caughtVolume);

        if (screenFade != null) yield return screenFade.FadeTo(1f, fadeToBlackTime);
        if (introMessage != null) yield return introMessage.Show(message);

        // Back home, in bed, and the morning starts again.
        Hide();
        if (autoWalk != null) autoWalk.PutInBed();
        if (wakeUp != null) wakeUp.Replay();   // closes the eyes at once, so the black stays

        if (screenFade != null) yield return screenFade.FadeTo(0f, 0.1f);

        // Last: this switches the nightmare objects off, and the wake-up is already running.
        if (GameFlow.Instance != null) GameFlow.Instance.EndNightmare();
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }
}