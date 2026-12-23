using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ChronoLoop.Gameplay
{
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Light directionalLight;
        [SerializeField, Min(0.1f)] private float phaseSeconds = 60f;
        [SerializeField] private Color day = new Color(1f, 0.9f, 0.72f);
        [SerializeField] private Color night = new Color(0.2f, 0.25f, 0.5f);

        private float timer;

        public bool IsNight { get; private set; }
        public event System.Action<bool> PhaseChanged;

        private void Update()
        {
            if ((globalLight == null && directionalLight == null) || phaseSeconds <= 0f)
                return;

            timer += Time.deltaTime;
            float phaseTime = timer % (phaseSeconds * 2f);
            bool isNightNow = phaseTime >= phaseSeconds;

            if (isNightNow != IsNight)
            {
                IsNight = isNightNow;
                PhaseChanged?.Invoke(IsNight);
            }

            float blend = IsNight
                ? (phaseTime - phaseSeconds) / phaseSeconds
                : 1f - phaseTime / phaseSeconds;

            Color targetColor = Color.Lerp(day, night, blend);
            float targetIntensity = Mathf.Lerp(1f, 0.35f, blend);

            if (globalLight != null)
            {
                globalLight.color = targetColor;
                globalLight.intensity = targetIntensity;
            }

            if (directionalLight != null)
            {
                directionalLight.color = targetColor;
                directionalLight.intensity = targetIntensity;
            }
        }
    }
}
