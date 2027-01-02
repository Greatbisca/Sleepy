using System.Collections;
using StarterAssets;
using UnityEngine;

// The hallway ending of the nightmare.
//
// 1. The player walks into the hallway.
// 2. The team appears at the far end and walks slowly towards them.
// 3. When the player turns around, a second team is standing behind them, also walking closer.
// 4. When either team reaches the player: cut to black, a message, and they wake up at home.
//
// Put this on an empty object. The teams are normal objects in the scene (groups of figures
// under one empty parent), placed where they should START and switched OFF. They move in a
// straight line along the hallway, so no NavMesh is needed.
public class HallwayAmbush : MonoBehaviour
{
    enum State { Waiting, FrontComing, BothComing, Caught }

    [Header("Where")]
    [Tooltip("Optional. The ambush only runs while the player is in this space.")]
    [SerializeField] GameSpace officeSpace;
    [Tooltip("A Box Collider covering the hallway floor (tick Is Trigger). Entering it starts the ambush.")]
    [SerializeField] Collider hallwayZone;
    [SerializeField] bool onlyInNightmare = true;

    [Header("Team at the end of the hallway")]
    [Tooltip("Empty parent of the figures, placed at the far end and switched OFF.")]
    [SerializeField] Transform frontTeam;
    [SerializeField] float frontSpeed = 1.1f;
    [SerializeField] float secondsBeforeAppearing = 1f;
    [SerializeField] AudioClip frontAppearSound;

    [Header("Team behind the player")]
    [Tooltip("Empty parent of the figures, placed at the hallway entrance (behind the player) and switched OFF.")]
    [SerializeField] Transform backTeam;
    [SerializeField] float backSpeed = 1.1f;
    [Tooltip("If the player is closer than this to where the team starts, it appears further back.")]
    [SerializeField] float minDistanceWhenAppearing = 8f;
    [Tooltip("How far the player must turn towards the entrance (degrees from straight back).")]
    [SerializeField] float lookBackAngle = 45f;
    [SerializeField] float lookBackSeconds = 0.25f;
    [Tooltip("The first team is on screen at least this long before turning around counts.")]
    [SerializeField] float minSecondsBeforeTurn = 3f;
    [SerializeField] AudioClip backAppearSound;

    [Header("Walking")]
    [Tooltip("Looping footsteps played from each team (3D sound).")]
    [SerializeField] AudioClip walkLoop;
    [SerializeField, Range(0f, 1f)] float walkVolume = 0.8f;
    [SerializeField] float bobHeight = 0.03f;
    [SerializeField] float bobSpeed = 4f;

    [Header("Caught")]
    [SerializeField] float catchDistance = 1.3f;
    [Tooltip("Safety net: if nobody has caught the player this long after the second team appears, it ends anyway.")]
    [SerializeField] float maxSecondsAfterTurn = 25f;
    [SerializeField] ScreenFade screenFade;
    [SerializeField] IntroMessage introMessage;
    [SerializeField] string message = "Stop running away from your responsibilities.";
    [SerializeField] float cutToBlackTime = 0.05f;
    [Tooltip("When set, being caught ENDS the game: the Ending plays (messages, the title logo) and goes back to the main menu. " +
             "Leave empty to wake up at home instead.")]
    [SerializeField] EndingSequence ending;
    [SerializeField] AudioClip caughtSound;
    [SerializeField, Range(0f, 1f)] float caughtVolume = 1f;

    FirstPersonController controller;
    Transform player;
    Sleepiness sleepiness;
    AutoWalkToBed autoWalk;
    WakeUpSequence wakeUp;
    AudioSource source;
    Camera cam;

    State state;
    Vector3 axis;              // flat direction from the far end towards the entrance
    Vector3 frontStartPos, backStartPos;
    float frontBaseY, backBaseY;
    float timer, stateTime, lookTimer;
    bool frontShown;

    void Start()
    {
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || hallwayZone == null || frontTeam == null || backTeam == null)
        {
            Debug.LogWarning("HallwayAmbush: needs a player, a Hallway Zone, a Front Team and a Back Team.");
            enabled = false;
            return;
        }

        player = controller.transform;
        sleepiness = controller.GetComponent<Sleepiness>();
        autoWalk = controller.GetComponent<AutoWalkToBed>();
        wakeUp = controller.GetComponent<WakeUpSequence>();
        cam = Camera.main;

        frontStartPos = frontTeam.position;
        backStartPos = backTeam.position;
        frontBaseY = frontStartPos.y;
        backBaseY = backStartPos.y;

        axis = backStartPos - frontStartPos;
        axis.y = 0f;
        axis.Normalize();

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        frontTeam.gameObject.SetActive(false);
        backTeam.gameObject.SetActive(false);
    }

    void Update()
    {
        if (player == null) return;

        switch (state)
        {
            case State.Waiting:
                if (PlayerInHallway())
                {
                    timer += Time.deltaTime;
                    if (timer >= secondsBeforeAppearing) ShowFront();
                }
                else timer = 0f;
                break;

            case State.FrontComing:
                stateTime += Time.deltaTime;
                MoveFront();
                CheckLookBack();
                CheckCaught();
                break;

            case State.BothComing:
                stateTime += Time.deltaTime;
                MoveFront();
                MoveBack();
                CheckCaught();
                if (stateTime > maxSecondsAfterTurn) Catch();
                break;
        }
    }

    bool PlayerInHallway()
    {
        if (controller == null || !controller.enabled) return false;
        if (onlyInNightmare && (GameFlow.Instance == null || !GameFlow.Instance.IsNightmare)) return false;
        if (officeSpace != null && GameSpace.Current != officeSpace) return false;

        Bounds b = hallwayZone.bounds;
        Vector3 p = player.position;
        p.y = b.center.y;   // ignore height
        return b.Contains(p);
    }

    void ShowFront()
    {
        state = State.FrontComing;
        stateTime = 0f;
        frontShown = true;

        // Keep the sleepiness from sending the body to bed in the middle of this.
        if (sleepiness != null) sleepiness.Paused = true;

        Activate(frontTeam, frontAppearSound);
    }

    void ShowBack()
    {
        state = State.BothComing;
        stateTime = 0f;

        // If the player is close to the entrance, the team starts further back so they never pop up on top of them.
        float dist = Vector3.Dot(backStartPos - player.position, axis);
        Vector3 pos = backStartPos;
        if (dist < minDistanceWhenAppearing) pos += axis * (minDistanceWhenAppearing - dist);
        backTeam.position = pos;
        backBaseY = pos.y;

        Activate(backTeam, backAppearSound);
    }

    void Activate(Transform team, AudioClip appearSound)
    {
        team.gameObject.SetActive(true);

        if (appearSound != null) AudioSource.PlayClipAtPoint(appearSound, team.position, 1f);

        if (walkLoop != null)
        {
            AudioSource s = team.GetComponent<AudioSource>();
            if (s == null) s = team.gameObject.AddComponent<AudioSource>();
            s.clip = walkLoop;
            s.loop = true;
            s.volume = walkVolume;
            s.spatialBlend = 1f;
            s.minDistance = 2f;
            s.maxDistance = 25f;
            s.Play();
        }
    }

    void MoveFront()
    {
        Walk(frontTeam, axis, frontSpeed, frontBaseY, 0f);
    }

    void MoveBack()
    {
        Walk(backTeam, -axis, backSpeed, backBaseY, 1.7f);
    }

    void Walk(Transform team, Vector3 direction, float speed, float baseY, float phase)
    {
        Vector3 pos = team.position + direction * speed * Time.deltaTime;
        pos.y = baseY + Mathf.Abs(Mathf.Sin(Time.time * bobSpeed + phase)) * bobHeight;
        team.position = pos;
        team.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    void CheckLookBack()
    {
        if (!frontShown || stateTime < minSecondsBeforeTurn || cam == null) { lookTimer = 0f; return; }

        Vector3 f = cam.transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude < 0.0001f) return;
        f.Normalize();

        // axis points from the far end to the entrance, so looking along it is looking back.
        bool lookingBack = Vector3.Angle(f, axis) < lookBackAngle;

        lookTimer = lookingBack ? lookTimer + Time.deltaTime : 0f;
        if (lookTimer >= lookBackSeconds) ShowBack();
    }

    void CheckCaught()
    {
        // Distance along the hallway only: each team is a row across it.
        float front = Vector3.Dot(player.position - frontTeam.position, axis);
        if (front < catchDistance) { Catch(); return; }

        if (state == State.BothComing)
        {
            float back = Vector3.Dot(backTeam.position - player.position, axis);
            if (back < catchDistance) Catch();
        }
    }

    void Catch()
    {
        if (state == State.Caught) return;
        state = State.Caught;
        StartCoroutine(Caught());
    }

    IEnumerator Caught()
    {
        controller.enabled = false;
        if (sleepiness != null) sleepiness.Paused = true;
        if (caughtSound != null) source.PlayOneShot(caughtSound, caughtVolume);

        // A cut, not a slow fade.
        if (screenFade != null) yield return screenFade.FadeTo(1f, cutToBlackTime);

        frontTeam.gameObject.SetActive(false);
        backTeam.gameObject.SetActive(false);

        if (introMessage != null && !string.IsNullOrEmpty(message))
            yield return introMessage.Show(message);

        // The end of the game: the message above, then the Ending (the title, then the main menu).
        if (ending != null)
        {
            ending.RunFromBlack();
            yield break;
        }

        // Back home, in bed, and the morning starts again.
        if (autoWalk != null) autoWalk.PutInBed();
        if (wakeUp != null) wakeUp.Replay();   // closes the eyes at once, so the black stays

        if (screenFade != null) yield return screenFade.FadeTo(0f, 0.1f);

        if (GameFlow.Instance != null) GameFlow.Instance.EndNightmare();

        // Reset, in case the hallway is used again.
        frontTeam.position = frontStartPos;
        backTeam.position = backStartPos;
        frontShown = false;
        timer = 0f;
        lookTimer = 0f;
        state = State.Waiting;
    }

    void OnDrawGizmosSelected()
    {
        if (frontTeam == null || backTeam == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(frontTeam.position, backTeam.position);
        Gizmos.DrawWireSphere(frontTeam.position, 0.4f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(backTeam.position, 0.4f);
    }
}