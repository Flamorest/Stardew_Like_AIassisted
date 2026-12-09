using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class DayNightTint : MonoBehaviour
    {
        public GameTime clock;
        public Image shade;
        public int sunsetMinute = 1020, nightMinute = 1200;
        public Color duskColor = new Color(.8f, .35f, .12f, .08f);
        public Color nightColor = new Color(.08f, .12f, .35f, .28f);
        void OnEnable() { clock.TimeChanged += Refresh; Refresh(); }
        void OnDisable() => clock.TimeChanged -= Refresh;
        void Refresh()
        {
            float minute = clock.MinuteOfDay;
            float middle = (sunsetMinute + nightMinute) * .5f;
            shade.color = minute < sunsetMinute ? Color.clear : minute < middle ?
                Color.Lerp(Color.clear, duskColor, Mathf.InverseLerp(sunsetMinute, middle, minute)) :
                Color.Lerp(duskColor, nightColor, Mathf.InverseLerp(middle, nightMinute, minute));
        }
    }
}
