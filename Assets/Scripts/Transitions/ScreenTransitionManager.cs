
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ScreenTransitionManager : MonoBehaviour
{
    public static ScreenTransitionManager Instance { get; private set; }

    [Header("Fade Durations")]
    [SerializeField, Range(0f, 5f)]
    private float fadeOutDuration = 1f;

    [SerializeField, Range(0f, 5f)]
    private float blackScreenDuration = 0.5f;

    [SerializeField, Range(0f, 5f)]
    private float fadeInDuration = 1f;

    [Header("References")]
    [SerializeField] private CanvasGroup fadeGroup;

    private Coroutine currentTransition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (fadeGroup == null)
        {
            Debug.LogError(
                "ScreenTransitionManager: CanvasGroup is missing!"
            );
            return;
        }

        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;
    }

    // =========================================
    // SCENE TRANSITION
    // =========================================

    public void TransitionToScene(string sceneName)
    {
        if (currentTransition != null)
            StopCoroutine(currentTransition);

        currentTransition = StartCoroutine(
            TransitionRoutine(sceneName)
        );
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        // Fade out current scene.
        yield return FadeRoutine(1f, fadeOutDuration);

        // Stay black.
        if (blackScreenDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(
                blackScreenDuration
            );
        }

        // Load destination scene.
        SceneManager.LoadScene(sceneName);

        // Wait one frame for the new scene to initialize.
        yield return null;

        // Fade in the new scene.
        yield return FadeRoutine(0f, fadeInDuration);

        currentTransition = null;
    }

    // =========================================
    // FADE ROUTINE
    // =========================================

    private IEnumerator FadeRoutine(
        float targetAlpha,
        float duration
    )
    {
        fadeGroup.blocksRaycasts = true;

        float startAlpha = fadeGroup.alpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            fadeGroup.alpha = targetAlpha;
        }
        else
        {
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(
                    elapsed / duration
                );

                fadeGroup.alpha = Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    progress
                );

                yield return null;
            }

            fadeGroup.alpha = targetAlpha;
        }

        fadeGroup.blocksRaycasts = targetAlpha > 0f;
        fadeGroup.interactable = false;
    }
}
