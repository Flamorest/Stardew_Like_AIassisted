using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class DayTransitionUI : MonoBehaviour
    {
        public GameTime clock;
        public CanvasGroup overlay;
        public Text dateText;
        [Min(.01f)] public float fadeSeconds = .22f;
        [Min(0)] public float holdSeconds = .18f;
        public bool IsTransitioning { get; private set; }
        bool previousPause;

        void OnEnable() => clock.DayChanged += Begin;
        void OnDisable()
        {
            clock.DayChanged -= Begin;
            if (!IsTransitioning) return;
            StopAllCoroutines(); Complete();
        }
        void Begin()
        {
            if (IsTransitioning) return;
            IsTransitioning = true;
            previousPause = clock.IsPaused; clock.IsPaused = true;
            overlay.gameObject.SetActive(true); overlay.transform.SetAsLastSibling();
            dateText.text = "Year " + clock.Year + "  /  " + clock.Season + "  /  Day " + clock.Day;
            StartCoroutine(Fade());
        }
        IEnumerator Fade()
        {
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            { overlay.alpha = Mathf.Clamp01(t / fadeSeconds); yield return null; }
            overlay.alpha = 1;
            yield return new WaitForSecondsRealtime(holdSeconds);
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            { overlay.alpha = 1 - Mathf.Clamp01(t / fadeSeconds); yield return null; }
            Complete();
        }
        void Complete()
        {
            overlay.alpha = 0; overlay.gameObject.SetActive(false);
            clock.IsPaused = previousPause; IsTransitioning = false;
        }
    }
}
