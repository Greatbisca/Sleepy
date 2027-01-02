using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.Video;

// Put this on the sofa trigger (it needs a collider). Tap E to sit down, any time, as often as you like.
// The first time also completes the "Watch TV" task, if one is assigned below. That RoutineTask should
// sit on its OWN object WITHOUT a collider (like GoToWork), so it doesn't compete for the E prompt.
//
// NORMAL MORNING: the loop video on the TV just keeps playing. After a few seconds the player can
// press E to get up. If they stay, sleepiness rises, the head starts to nod, and they fall asleep on
// the sofa and wake up in bed. That is how the nightmare starts.
//
// NIGHTMARE: the news video plays while the player sits, and when it ends they stand up again.
public class WatchTvScene : MonoBehaviour, IInteractable
{
    [Tooltip("Empty object at the seat: eye height, blue arrow looking at the TV.")]
    [SerializeField] Transform seatPose;
    [Tooltip("The NEWS video. Only plays in the nightmare.")]
    [SerializeField] VideoPlayer video;
    [Tooltip("The video that loops on the TV. In the normal morning it is the only one that plays. Its sound is muted while the news plays.")]
    [SerializeField] VideoPlayer loopVideo;
    [Tooltip("The Quad in front of the TV screen that shows the news video. It is hidden when the news isn't playing.")]
    [SerializeField] Renderer screen;
    [Tooltip("Optional: a light in front of the TV that glows while the player sits. Untick it in the Inspector so it starts off.")]
    [SerializeField] Light tvGlow;

    [Header("Normal morning")]
    [Tooltip("Seconds after sitting down before E gets the player up.")]
    [SerializeField] float canStandAfter = 5f;
    [Tooltip("Optional: a small 'E' object that appears when the player can get up. Untick it in the Inspector so it starts hidden.")]
    [SerializeField] GameObject standPrompt;
    [Tooltip("What the stand-up prompt says. Leave empty to keep the text already on the prompt.")]
    [SerializeField] string standPromptText = "Press E to do something with your life";
    [SerializeField] float standPromptFontSize = 48f;
    [Tooltip("Distance from the bottom of the screen (pixels).")]
    [SerializeField] float standPromptBottomMargin = 90f;
    [Tooltip("Optional: the 'Watch TV' task. Sitting down completes it the first time.")]
    [SerializeField] RoutineTask task;
    [Tooltip("Extra sleepiness per second while sitting here, on top of the normal rise. 0.04 = about 25 seconds from 0 to full by itself.")]
    [SerializeField] float seatedExtraRisePerSecond = 0.04f;
    [Tooltip("How long the eyes take to close when the player falls asleep.")]
    [SerializeField] float fallAsleepCloseTime = 3f;
    [Tooltip("How far the head drops (degrees) when nodding off at full sleepiness.")]
    [SerializeField] float maxHeadDrop = 25f;

    [Header("Timing (seconds)")]
    [Tooltip("Nightmare news: 0 = until the video ends. Otherwise stop after this long.")]
    [SerializeField] float watchSeconds;
    [SerializeField] float sitDownTime = 2f;
    [SerializeField] float standUpTime = 2f;

    FirstPersonController controller;
    SleepCamera sleepCamera;
    Sleepiness sleepiness;
    EyeBlink eyes;
    StarterAssetsInputs inputs;
    AutoWalkToBed autoWalk;
    WakeUpSequence wakeUp;
    Transform head;
    bool running;
    bool ended;
    bool fellAsleep;
    bool newsWatched;   // the news only plays the first time he sits down in the nightmare
    float glowIntensity;
    float pitchNow, pitchVelocity;

    void Start()
    {
        controller = FindFirstObjectByType<FirstPersonController>();

        if (controller == null || seatPose == null || video == null)
        {
            Debug.LogWarning("WatchTvScene: needs a player in the scene, a Seat Pose and a Video Player assigned.");
            return;
        }

        sleepCamera = controller.GetComponent<SleepCamera>();
        sleepiness = controller.GetComponent<Sleepiness>();
        eyes = controller.GetComponent<EyeBlink>();
        inputs = controller.GetComponent<StarterAssetsInputs>();
        autoWalk = controller.GetComponent<AutoWalkToBed>();
        wakeUp = controller.GetComponent<WakeUpSequence>();
        head = controller.CinemachineCameraTarget.transform;

        video.playOnAwake = false;
        video.isLooping = false;
        video.loopPointReached += OnVideoEnded;
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged += OnPhaseChanged;
        video.Prepare();   // load it now, so it starts without a hitch

        if (screen != null) screen.enabled = false;
        if (standPrompt != null)
        {
            if (!string.IsNullOrEmpty(standPromptText))
            {
                TMP_Text label = standPrompt.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = standPromptText;
                    label.textWrappingMode = TextWrappingModes.NoWrap;   // one line, not one letter per line
                    label.overflowMode = TextOverflowModes.Overflow;
                    label.alignment = TextAlignmentOptions.Center;
                    label.color = Color.white;
                    label.fontSize = standPromptFontSize;
                    label.enableAutoSizing = false;

                    // Bottom centre of the screen, wide enough for the whole phrase.
                    RectTransform box = standPrompt.GetComponent<RectTransform>();
                    if (box != null)
                    {
                        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
                        box.pivot = new Vector2(0.5f, 0f);
                        box.anchoredPosition = new Vector2(0f, standPromptBottomMargin);
                        box.sizeDelta = new Vector2(1600f, standPromptFontSize * 1.6f);
                    }

                    RectTransform text = label.rectTransform;
                    if (text != box)
                    {
                        text.anchorMin = Vector2.zero;
                        text.anchorMax = Vector2.one;
                        text.offsetMin = text.offsetMax = Vector2.zero;
                    }
                }
            }
            standPrompt.SetActive(false);
        }
        if (tvGlow != null)
        {
            glowIntensity = tvGlow.intensity;
            tvGlow.enabled = false;
        }

    }

    void OnPhaseChanged(GameFlow.Phase phase)
    {
        newsWatched = false;   // a new nightmare (or a new normal day): the news is fresh again
    }

    void OnDestroy()
    {
        if (GameFlow.Instance != null) GameFlow.Instance.PhaseChanged -= OnPhaseChanged;
        if (video != null) video.loopPointReached -= OnVideoEnded;
    }

    void OnVideoEnded(VideoPlayer vp)
    {
        ended = true;
    }

    // Tap E on the sofa. Works any time, even after the task is done.
    public bool CanInteract => !running && !AlarmClock.AnyRinging && controller != null && (task == null || !task.IsLocked);

    // In Play mode: right-click the "Watch Tv Scene" title > "Why can't I sit?" and read the Console.
    [ContextMenu("Why can't I sit?")]
    void WhyCantISit()
    {
        Debug.Log("WatchTvScene check: running = " + running +
                  ", alarm ringing = " + AlarmClock.AnyRinging +
                  ", player found = " + (controller != null) +
                  ", task assigned = " + (task != null) +
                  ", task locked = " + (task != null && task.IsLocked) +
                  ", RoutineTask also on this object = " + (GetComponent<RoutineTask>() != null) +
                  ", collider on this object = " + (GetComponent<Collider>() != null));
    }

    public void Interact()
    {
        if (running) return;

        if (task != null && !task.IsDone && !task.IsLocked) task.Interact();   // ticks the task the first time
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        running = true;
        AlarmSequence.Suspended = true;   // no alarm starts ringing while he watches TV
        fellAsleep = false;
        bool nightmare = GameFlow.Instance != null && GameFlow.Instance.IsNightmare;

        // No walking or looking while seated, and the body must not walk itself to bed from the sofa.
        controller.enabled = false;
        if (sleepCamera != null) sleepCamera.enabled = false;
        if (autoWalk != null) autoWalk.Suspended = true;

        // Normal morning: sleepiness keeps running while seated. Nightmare: it waits.
        if (sleepiness != null) sleepiness.Paused = nightmare;

        // Remember how the head was, so we can stand back up to the same height and pitch.
        Vector3 startLocalPos = head.localPosition;
        Quaternion startLocalRot = head.localRotation;
        pitchNow = 0f;
        pitchVelocity = 0f;

        yield return MoveHead(head.position, head.rotation, seatPose.position, seatPose.rotation, sitDownTime);

        if (tvGlow != null) tvGlow.enabled = true;

        Debug.Log("WatchTvScene: sitting down. Nightmare = " + nightmare + ", news already watched = " + newsWatched);

        if (nightmare && !newsWatched)
        {
            // The first time in the nightmare: the news plays, once, until it ends.
            yield return WatchNews();
            newsWatched = true;
        }
        else if (nightmare)
        {
            // Every other time in the nightmare: no news. Sit as long as you like, E gets up at once. No falling asleep.
            yield return WatchLoop(0f, false);
        }
        else yield return WatchLoop(canStandAfter, true);

        if (fellAsleep)
        {
            yield return FallAsleep(startLocalPos, startLocalRot);
            AlarmSequence.Suspended = false;
            yield break;
        }

        if (tvGlow != null) tvGlow.enabled = false;

        // Stand back up.
        Transform body = controller.transform;
        Vector3 standPos = body.TransformPoint(startLocalPos);
        Quaternion standRot = body.rotation * startLocalRot;
        yield return MoveHead(head.position, head.rotation, standPos, standRot, standUpTime);

        // Hand everything back to the normal controls.
        head.localPosition = startLocalPos;
        head.localRotation = startLocalRot;
        controller.enabled = true;
        if (sleepCamera != null) sleepCamera.enabled = true;
        if (sleepiness != null) sleepiness.Paused = false;
        if (autoWalk != null) autoWalk.Suspended = false;

        AlarmSequence.Suspended = false;
        running = false;
    }

    // Normal morning: the loop keeps playing. E gets up after a few seconds; letting sleepiness max out falls asleep.
    IEnumerator WatchLoop(float standAfter, bool canFallAsleep)
    {
        float seated = 0f;

        while (true)
        {
            seated += Time.deltaTime;
            SeatSway();
            AnimateGlow();

            // The sofa makes him drowsier, faster than standing around does (pressing a movement key fights it).
            bool pressingMove = inputs != null && inputs.move.sqrMagnitude > 0.01f;
            if (canFallAsleep && sleepiness != null && !pressingMove) sleepiness.Add(seatedExtraRisePerSecond * Time.deltaTime);

            if (seated >= standAfter)
            {
                if (standPrompt != null && !standPrompt.activeSelf) standPrompt.SetActive(true);

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) break;
            }

            if (canFallAsleep && sleepiness != null && sleepiness.IsMaxed)
            {
                fellAsleep = true;
                break;
            }

            yield return null;
        }

        if (standPrompt != null) standPrompt.SetActive(false);
    }

    // Nightmare: the news plays until it ends, then the player stands up.
    IEnumerator WatchNews()
    {
        // Make sure the video is ready. If the video object was switched off when the game started
        // (it only exists in the nightmare), the Prepare() in Start did nothing, so prepare it now.
        if (!video.gameObject.activeInHierarchy)
            Debug.LogWarning("WatchTvScene: the news Video Player object is switched off. Check your ModeSwitch lists.");
        else if (!video.isPrepared)
            video.Prepare();

        for (float wait = 0f; !video.isPrepared && wait < 8f; wait += Time.deltaTime) yield return null;

        Debug.Log("WatchTvScene: news video prepared = " + video.isPrepared + ", clip/url set = " + (video.clip != null || !string.IsNullOrEmpty(video.url)));

        if (video.isPrepared)
        {
            ended = false;
            if (screen != null) screen.enabled = true;
            SetLoopSound(false);   // the loop's sound is muted while the news plays
            video.Play();

            float limit = watchSeconds > 0f ? watchSeconds : float.MaxValue;
            for (float t = 0f; !ended && t < limit; t += Time.deltaTime)
            {
                SeatSway();
                AnimateGlow();
                yield return null;
            }

            video.Stop();
            video.Prepare();   // ready again for next time
        }
        else
        {
            Debug.LogWarning("WatchTvScene: the video could not be prepared. Check the clip on the Video Player.");
        }

        if (screen != null) screen.enabled = false;
        SetLoopSound(true);
    }

    // The eyes close, the head sinks, and the body ends up in bed: the nightmare starts from here.
    IEnumerator FallAsleep(Vector3 startLocalPos, Quaternion startLocalRot)
    {
        if (eyes != null) StartCoroutine(eyes.FadeTo(1f, fallAsleepCloseTime));

        for (float t = 0f; t < fallAsleepCloseTime + 0.4f; t += Time.deltaTime)
        {
            SeatSway();
            AnimateGlow();
            yield return null;
        }

        // The screen is black now: the TV goes silent.
        SetLoopSound(false);

        // Eyes are shut: put the head back in order. The camera sway is given a moment to build up
        // again, so the wake-up starts from the same state as after the walk to bed.
        head.localPosition = startLocalPos;
        head.localRotation = startLocalRot;
        if (tvGlow != null) tvGlow.enabled = false;

        if (sleepCamera != null)
        {
            sleepCamera.enabled = true;
            yield return new WaitForSeconds(1.2f);
        }

        // Now the body goes to bed.

        if (autoWalk != null)
        {
            autoWalk.Suspended = false;
            autoWalk.PutInBed();
        }
        else
        {
            Debug.LogWarning("WatchTvScene: no AutoWalkToBed on the player, so the body can't be put in bed.");
        }

        // The first time, this starts the nightmare.
        if (GameFlow.Instance != null) GameFlow.Instance.FellAsleep();

        running = false;

        if (wakeUp != null)
        {
            wakeUp.Replay();   // closes the eyes at once, so the black stays, then wakes up in bed

            // The TV stays silent until he has control again.
            yield return new WaitUntil(() => controller.enabled);
            SetLoopSound(true);
        }
        else
        {
            controller.enabled = true;
            if (sleepiness != null)
            {
                sleepiness.SetTo(0f);
                sleepiness.Paused = false;
            }
            if (eyes != null)
            {
                yield return eyes.FadeTo(0f, 1f);
                eyes.Release();
            }
            SetLoopSound(true);
        }
    }

    void OnEnable()  { WakeUpSequence.WokeInBed += RestartLoop; }
    void OnDisable() { WakeUpSequence.WokeInBed -= RestartLoop; AlarmSequence.Suspended = false; }

    // New morning: the TV loop starts again from the beginning.
    void RestartLoop()
    {
        if (loopVideo == null || !loopVideo.gameObject.activeInHierarchy) return;
        loopVideo.Stop();
        loopVideo.time = 0;
        loopVideo.Play();
    }

    void SetLoopSound(bool on)
    {
        if (loopVideo == null) return;

        AudioSource a = loopVideo.GetTargetAudioSource(0);
        if (a != null) a.mute = !on;
    }

    // The TV's glow flickers a little, like real screen light.
    void AnimateGlow()
    {
        if (tvGlow == null) return;
        tvGlow.intensity = glowIntensity * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 6f, 0f));
    }

    // Sitting still. The sleepier the player is, the more the head sinks, and every so often it
    // slowly drops and jerks back up, like nodding off.
    void SeatSway()
    {
        float amount = sleepiness != null ? Mathf.Clamp01(Mathf.InverseLerp(0.2f, 1f, sleepiness.Value)) : 0f;

        float sway = Mathf.Sin(Time.time * 1.1f);
        float bob = Mathf.Sin(Time.time * 2.2f) * 0.006f;

        float cycle = (Time.time * (0.07f + 0.08f * amount)) % 1f;   // slow drop, quick snap back at 1 -> 0
        float targetPitch = amount * 5f + amount * amount * maxHeadDrop * cycle * cycle;
        pitchNow = Mathf.SmoothDamp(pitchNow, targetPitch, ref pitchVelocity, 0.12f);

        float roll = sway * 0.6f + amount * Mathf.Sin(Time.time * 0.35f) * 3f;
        Quaternion rot = seatPose.rotation * Quaternion.Euler(sway + pitchNow, 0f, roll);

        head.SetPositionAndRotation(seatPose.position + Vector3.up * (bob - amount * 0.06f), rot);
    }

    IEnumerator MoveHead(Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            head.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, k), Quaternion.Slerp(fromRot, toRot, k));
            yield return null;
        }

        head.SetPositionAndRotation(toPos, toRot);
    }

    // Shows the seated view in the Scene when this object is selected.
    void OnDrawGizmosSelected()
    {
        if (seatPose == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(seatPose.position, 0.12f);
        Gizmos.DrawRay(seatPose.position, seatPose.forward * 0.8f);
    }
}