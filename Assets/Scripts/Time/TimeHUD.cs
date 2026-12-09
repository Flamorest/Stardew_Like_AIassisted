using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class TimeHUD : MonoBehaviour
    {
        public GameTime clock;
        public Text yearText, dateText, timeText;
        void OnEnable() { clock.TimeChanged += Refresh; Refresh(); }
        void OnDisable() => clock.TimeChanged -= Refresh;
        void Refresh()
        {
            yearText.text = "Year " + clock.Year;
            dateText.text = clock.Season + " / Day " + clock.Day;
            timeText.text = $"{clock.Hour:00}:{clock.Minute:00}";
        }
    }
}
