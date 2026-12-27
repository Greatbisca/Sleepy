using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public interface IInteractable
{
    bool CanInteract { get; }
    void Interact();
}

// For things you have to HOLD E on. Interact() is called once the bar is full.
public interface IHoldInteractable : IInteractable
{
    float HoldSeconds { get; }

    // Called every frame while the player is looking at it:
    // progress from 0 to 1, and whether E is held down right now.
    void HoldProgress(float progress, bool pressing);
}

// Put this on PlayerCapsule and assign the Prompt object.
public class Interactor : MonoBehaviour
{
    [SerializeField] float range = 2f;
    [SerializeField] GameObject prompt;
    [Tooltip("World-space offset from the object's centre, e.g. (0, 0.1, 0) to float above it.")]
    [SerializeField] Vector3 promptOffset = Vector3.zero;

    [Header("Hold bar (shown under the E prompt)")]
    [SerializeField] GameObject holdBar;
    [SerializeField] Image holdBarFill;

    Camera cam;
    IInteractable current;
    Collider currentCollider;
    float held;

    void Start()
    {
        cam = Camera.main;
        SetPrompt(false);
        SetBar(0f);
    }

    void Update()
    {
        IInteractable previous = current;
        FindTarget();
        SetPrompt(current != null);

        if (current != previous)
        {
            // Looked away mid-hold: let the old target reset itself.
            if (previous is IHoldInteractable oldHold) oldHold.HoldProgress(0f, false);
            held = 0f;
        }

        if (current == null || Keyboard.current == null)
        {
            held = 0f;
            SetBar(0f);
            return;
        }

        var key = Keyboard.current.eKey;

        if (current is IHoldInteractable hold)
        {
            bool pressing = key.isPressed;

            if (pressing)
            {
                held += Time.deltaTime;
                if (Sleepiness.Instance != null) Sleepiness.Instance.Activity();   // doing a task counts as being active

                if (held >= hold.HoldSeconds)
                {
                    held = 0f;
                    SetBar(0f);
                    hold.HoldProgress(0f, false);
                    current.Interact();
                    return;
                }
            }
            else
            {
                // Let go early and the bar drains back.
                held = Mathf.Max(0f, held - Time.deltaTime * 2f);
            }

            float progress = held / hold.HoldSeconds;
            hold.HoldProgress(progress, pressing);
            SetBar(progress);
        }
        else
        {
            SetBar(0f);
            if (key.wasPressedThisFrame) current.Interact();
        }
    }

    // Runs after the camera has moved, so the prompt doesn't lag behind the object.
    void LateUpdate()
    {
        if (current == null) return;

        Vector3 worldPos = currentCollider.bounds.center + promptOffset;
        Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

        if (screenPos.z <= 0f) { SetPrompt(false); return; }
        prompt.transform.position = screenPos;
    }

    void FindTarget()
    {
        current = null;
        currentCollider = null;

        var ray = new Ray(cam.transform.position, cam.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            return;

        var target = hit.collider.GetComponentInParent<IInteractable>();
        if (target != null && target.CanInteract)
        {
            current = target;
            currentCollider = hit.collider;
        }
    }

    void SetPrompt(bool visible)
    {
        if (prompt != null && prompt.activeSelf != visible) prompt.SetActive(visible);
    }

    void SetBar(float progress)
    {
        if (holdBar == null) return;

        bool show = progress > 0.001f;
        if (holdBar.activeSelf != show) holdBar.SetActive(show);
        if (show && holdBarFill != null) holdBarFill.fillAmount = Mathf.Clamp01(progress);
    }
}