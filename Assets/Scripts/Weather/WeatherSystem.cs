using System;
using UnityEngine;

namespace FarmLab
{
    public enum WeatherKind { Sunny, Rain, Snow }

    [DefaultExecutionOrder(-15)]
    public sealed class WeatherSystem : MonoBehaviour
    {
        public GameTime clock;
        public int seed = 1414;
        [Range(0, 1)] public float springRain = .30f, summerRain = .20f, fallRain = .35f, winterSnow = .40f;
        [SerializeField] WeatherKind currentWeather;
        [SerializeField] int resolvedYear, resolvedDay;
        [SerializeField] Season resolvedSeason;
        public WeatherKind CurrentWeather => currentWeather;
        public int ResolutionCount { get; private set; }
        public event Action WeatherChanged;
        public WeatherSave CaptureState() => new WeatherSave { seed=seed, springRain=springRain, summerRain=summerRain, fallRain=fallRain, winterSnow=winterSnow,
            kind=currentWeather, year=resolvedYear, season=resolvedSeason, day=resolvedDay };
        public void RestoreState(WeatherSave data)
        {
            seed=data.seed; springRain=data.springRain; summerRain=data.summerRain; fallRain=data.fallRain; winterSnow=data.winterSnow;
            currentWeather=data.kind; resolvedYear=data.year; resolvedSeason=data.season; resolvedDay=data.day;
        }

        void OnEnable()
        {
            if (clock == null) throw new InvalidOperationException("WeatherSystem: assign the original GameTime.");
            clock.SeasonChanged += EnsureWeatherForDate;
            clock.DayChanged += EnsureWeatherForDate;
            EnsureWeatherForDate();
        }
        void OnDisable()
        { clock.SeasonChanged -= EnsureWeatherForDate; clock.DayChanged -= EnsureWeatherForDate; }

        public WeatherKind WeatherFor(int year, Season season, int day)
        {
            // Numeric date hash v1: repeatable across sessions/platforms, independent of Unity's global Random.
            uint value;
            unchecked
            {
                value = (uint)seed ^ (uint)year * 73856093u ^ ((uint)season + 1) * 19349663u ^ (uint)day * 83492791u;
                value ^= value >> 16; value *= 0x7feb352du;
                value ^= value >> 15; value *= 0x846ca68bu; value ^= value >> 16;
            }
            float chance = season == Season.Spring ? springRain : season == Season.Summer ? summerRain : season == Season.Fall ? fallRain : winterSnow;
            return (value >> 8) / 16777216f < chance ? season == Season.Winter ? WeatherKind.Snow : WeatherKind.Rain : WeatherKind.Sunny;
        }
        public void EnsureWeatherForDate()
        {
            if (resolvedYear == clock.Year && resolvedSeason == clock.Season && resolvedDay == clock.Day) return;
            resolvedYear = clock.Year; resolvedSeason = clock.Season; resolvedDay = clock.Day;
            ResolutionCount++;
            SetWeather(WeatherFor(resolvedYear, resolvedSeason, resolvedDay));
        }
        void SetWeather(WeatherKind value)
        {
            if (currentWeather == value) return;
            currentWeather = value; WeatherChanged?.Invoke();
        }
#if UNITY_EDITOR
        // Visual/test fixture only. Date, inventory and quests are not changed; the next new date resolves normally.
        public void PreviewWeather(WeatherKind value) { EnsureWeatherForDate(); SetWeather(value); }
#endif
    }
}
