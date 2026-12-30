
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class MainMenuScreens : MonoBehaviour, IPointerClickHandler
{
    public GameObject fadeObject;
    public Animator fadeAnimator;
    public AudioSource backgroundMusic;

    private bool isPlaying = false;

    private void Awake()
    {
        if (fadeObject != null)
            fadeObject.SetActive(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isPlaying) return;

        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        isPlaying = true;

        if (fadeAnimator != null)
        {
            fadeAnimator.Play("OpeningScreen", 0, 0f);

            yield return null;

            float duration = fadeAnimator.GetCurrentAnimatorStateInfo(0).length;

            yield return new WaitForSecondsRealtime(duration);
        }

        if (backgroundMusic != null)
            backgroundMusic.Play();

        if (fadeObject != null)
            fadeObject.SetActive(false);
    }
}
