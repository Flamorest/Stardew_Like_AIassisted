using System;
using UnityEngine;

namespace FarmLab
{
    public enum Season { Spring, Summer, Fall, Winter }

    [DefaultExecutionOrder(-20)]
    public sealed class GameTime : MonoBehaviour
    {
        public const int TickMinutes = 10;
        [Min(.01f)] public float secondsPerTick = 1f;
        [Min(1)] public int daysPerSeason = 28;
        public int wakeMinuteOfDay = 360, endMinuteOfDay = 1560;
        [Header("Initial date (applied on every Play)")]
        [Min(1)] public int initialYear = 1, initialDay = 1;
        public Season initialSeason;
        public int initialMinuteOfDay = 360;
        [Header("Runtime state (reset from initial date on Play)")]
        [SerializeField] int year = 1, day = 1, minuteOfDay = 360;
        [SerializeField] Season season;
        float elapsed;
        bool advancingDay;

        public int Year => year;
        public Season Season => season;
        public int Day => day;
        public int MinuteOfDay => minuteOfDay; // Extended day: 25:30 displays 01:30 on the same date.
        public int Hour => minuteOfDay % 1440 / 60;
        public int Minute => minuteOfDay % 60;
        public bool IsPaused { get; set; }
        public event Action TimeChanged, HourChanged, DayChanged, SeasonChanged;

        void Awake()
        {
            string error = ConfigurationError();
            if (error != null) throw new InvalidOperationException(name + ": " + error);
            year = initialYear; season = initialSeason; day = initialDay; minuteOfDay = initialMinuteOfDay;
        }
        void Update() => AdvanceTime(Time.deltaTime);
        public void RestoreState(TimeSave data)
        { year=data.year; season=data.season; day=data.day; minuteOfDay=data.minute; elapsed=0; }
        public void RefreshDisplay() => TimeChanged?.Invoke();

        // The same small progression method is used by Update and deterministic Editor checks.
        public void AdvanceTime(float realSeconds)
        {
            if (realSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realSeconds));
            if (IsPaused) return;
            elapsed += realSeconds;
            while (elapsed >= secondsPerTick && !IsPaused)
            {
                elapsed -= secondsPerTick;
                if (minuteOfDay + TickMinutes >= endMinuteOfDay)
                {
                    AdvanceToNextDay();
                    break; // A long frame must not consume another day after the morning reset.
                }
                int previousHour = Hour;
                minuteOfDay += TickMinutes;
                NotifyTime(previousHour);
            }
        }
        public void AdvanceToNextDay()
        {
            if (advancingDay) return;
            advancingDay = true;
            int previousHour = Hour;
            bool newSeason = ++day > daysPerSeason;
            if (newSeason)
            {
                day = 1; season = (Season)(((int)season + 1) % 4);
                if ((int)season == 0) year++;
            }
            minuteOfDay = wakeMinuteOfDay; elapsed = 0;
            // Every subscriber sees the completed new date, including morning time.
            if (newSeason) SeasonChanged?.Invoke();
            DayChanged?.Invoke();
            NotifyTime(previousHour);
            advancingDay = false;
        }
        void NotifyTime(int previousHour)
        {
            TimeChanged?.Invoke();
            if (Hour != previousHour) HourChanged?.Invoke();
        }
        public string ConfigurationError()
        {
            if (secondsPerTick <= 0 || daysPerSeason < 1) return "Use positive secondsPerTick and daysPerSeason.";
            if (wakeMinuteOfDay < 0 || wakeMinuteOfDay >= 1440 || endMinuteOfDay <= 1440 || endMinuteOfDay > 2880 ||
                wakeMinuteOfDay % TickMinutes != 0 || endMinuteOfDay % TickMinutes != 0)
                return "Wake time must be in 00:00..23:50; extended end time in 24:10..48:00, both multiples of ten minutes.";
            if (initialYear < 1 || initialDay < 1 || initialDay > daysPerSeason || (int)initialSeason < 0 || (int)initialSeason > 3 ||
                initialMinuteOfDay < wakeMinuteOfDay || initialMinuteOfDay >= endMinuteOfDay || initialMinuteOfDay % TickMinutes != 0)
                return "Initial date/time is outside the configured calendar or extended day.";
            return null;
        }
    }
}
