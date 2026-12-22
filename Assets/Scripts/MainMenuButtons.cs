using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Transform buttonToGrow;
    public float growScale = 1.15f;
    public float animationSpeed = 8f;
    public float normalOpacity = 0.5f;
    public float hoverOpacity = 1f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Image[] allImages;
    private float targetOpacity;

    void Start()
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
            Color c = img.color;
            c.a = normalOpacity;
            img.color = c;
        }
    }

    void Update()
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
        targetScale = originalScale * growScale;
        targetOpacity = hoverOpacity;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
        targetOpacity = normalOpacity;
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Main Scene");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}