
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenuButtons : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Transform buttonToGrow;
    public Animator buttonAnimator;
    public Animator blinkingAnimator;

    public float growScale = 1.15f;
    public float animationSpeed = 1f;
    public float normalOpacity = 0.5f;
    public float hoverOpacity = 1f;

    public string sceneToLoad = "Main Scene";

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Image[] allImages;
    private float targetOpacity;
    private bool isStarting = false;

    private void Start()
    {
        if (buttonToGrow != null)
        {
            originalScale = buttonToGrow.localScale;
            targetScale = originalScale;
        }

        allImages = GetComponentsInChildren<Image>(true);
        targetOpacity = normalOpacity;

        foreach (Image img in allImages)
        {
            if (img == null) continue;

            Color c = img.color;
            c.a = normalOpacity;
            img.color = c;
        }
    }

    private void Update()
    {
        if (buttonToGrow != null)
        {
            buttonToGrow.localScale = Vector3.Lerp(
                buttonToGrow.localScale,
                targetScale,
                Time.unscaledDeltaTime * animationSpeed
            );
        }

        foreach (Image img in allImages)
        {
            if (img == null) continue;

            Color c = img.color;
            c.a = Mathf.Lerp(
                c.a,
                targetOpacity,
                Time.unscaledDeltaTime * animationSpeed
            );
            img.color = c;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isStarting) return;

        targetScale = originalScale * growScale;
        targetOpacity = hoverOpacity;

        StartHoverAnimation();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isStarting) return;

        targetScale = originalScale;
        targetOpacity = normalOpacity;

        StopHoverAnimation();
    }

    private void StartHoverAnimation()
    {
        if (buttonAnimator == null) return;

        buttonAnimator.speed = animationSpeed;
        buttonAnimator.Play("Hover", 0, 0f);
    }

    private void StopHoverAnimation()
    {
        if (buttonAnimator == null) return;

        buttonAnimator.Play("Idle", 0, 0f);
    }

    public void StartGame()
    {
        if (isStarting) return;

        StartCoroutine(BlinkAndLoadScene());
    }

    private IEnumerator BlinkAndLoadScene()
    {
        isStarting = true;
        
        if (blinkingAnimator != null)
        {
            blinkingAnimator.Play("Blink", 0, 0f);
            
            yield return null;

            float blinkDuration =
                blinkingAnimator.GetCurrentAnimatorStateInfo(0).length;

            yield return new WaitForSecondsRealtime(blinkDuration);
        }

        SceneManager.LoadScene(sceneToLoad);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}