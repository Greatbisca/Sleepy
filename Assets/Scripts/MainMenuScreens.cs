using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class MainMenuScreens : MonoBehaviour
{
    public GameObject fadeObject;
    public Animator fadeAnimator;
    public AudioSource backgroundMusic;
    
    private void Awake()
    {   
        fadeObject.SetActive(true);
        if (fadeObject != null)
            fadeObject.SetActive(true);

        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        if (fadeAnimator != null)
        {
            fadeAnimator.Play("Idle", 0, 0f);

            // Wait for the animator to update
            yield return null;

            // Wait until the animation finishes
            yield return new WaitUntil(() =>
                fadeAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f
                && !fadeAnimator.IsInTransition(0)
            );
        }

        if (fadeObject != null)
            fadeObject.SetActive(false);

        if (backgroundMusic != null)
            backgroundMusic.Play();
    }
}