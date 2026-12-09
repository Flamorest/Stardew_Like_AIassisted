using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class WeatherVFX : MonoBehaviour
    {
        public WeatherSystem weather;
        public InteriorTransition interiors;
        public Camera worldCamera;
        public ParticleSystem rain, snow;
        public Text weatherText;
        [Min(0)] public float rainRate = 100, snowRate = 20;
        [Min(.1f)] public float rainSpeed = 14, snowSpeed = 2;
        [Min(.01f)] public float rainWidth = .0625f, rainLength = .5f, snowSize = .10f;
        bool visible;
        WeatherKind shownWeather;
        public bool ShowingPrecipitation => visible && shownWeather != WeatherKind.Sunny;
        void OnEnable() { weather.WeatherChanged += Refresh; Refresh(); }
        void OnDisable() { weather.WeatherChanged -= Refresh; Stop(rain); Stop(snow); }
        static void Stop(ParticleSystem particles) => particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        void Configure(ParticleSystem particles, float rate, float speed, float width, float length)
        {
            var main = particles.main; main.startSpeed = 0; main.startLifetime = (worldCamera.orthographicSize * 2 + 3) / speed;
            main.startSize3D = true; main.startSizeX = width; main.startSizeY = length; main.startSizeZ = 1;
            var emission = particles.emission; emission.rateOverTime = rate;
            var velocity = particles.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = -speed * .045f; velocity.y = -speed; velocity.z = 0;
            var shape = particles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(worldCamera.orthographicSize * worldCamera.aspect * 2 + 4, .2f, 0);
        }
        void Refresh()
        {
            shownWeather = weather.CurrentWeather;
            weatherText.text = shownWeather.ToString().ToUpperInvariant();
            Configure(rain, rainRate, rainSpeed, rainWidth, rainLength);
            Configure(snow, snowRate, snowSpeed, snowSize, snowSize);
            Stop(rain); Stop(snow);
            visible = interiors.CurrentRoom == null && !interiors.IsTransitioning;
            if (visible && shownWeather != WeatherKind.Sunny) (shownWeather == WeatherKind.Rain ? rain : snow).Play();
        }
        public void RefreshVisuals() => Refresh();
        void LateUpdate()
        {
            // Only the explicit room state and camera pose are sampled. No scene or renderer scans.
            transform.position = new Vector3(worldCamera.transform.position.x, worldCamera.transform.position.y + worldCamera.orthographicSize + 1, 0);
            bool outdoors = interiors.CurrentRoom == null && !interiors.IsTransitioning;
            if (outdoors != visible) Refresh();
        }
    }
}
