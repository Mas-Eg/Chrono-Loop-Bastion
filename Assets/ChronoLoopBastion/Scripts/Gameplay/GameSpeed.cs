using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChronoLoop.Gameplay
{
    /// <summary>Pause and fast-forward. Space pauses and resumes, F cycles 1x / 2x / 3x; the HUD has buttons for the same.</summary>
    public sealed class GameSpeed : MonoBehaviour
    {
        public static readonly float[] Steps = { 1f, 2f, 3f };

        private int stepIndex;
        private bool paused;

        public bool Paused => paused;
        public int StepIndex => stepIndex;
        public float Multiplier => Steps[stepIndex];
        public event Action Changed;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame) TogglePause();
            if (keyboard.fKey.wasPressedThisFrame) CycleSpeed();
        }

        public void TogglePause()
        {
            paused = !paused;
            Apply();
        }

        public void Pause()
        {
            paused = true;
            Apply();
        }

        public void Normal() => SetSpeed(0);
        public void Fast() => SetSpeed(1);

        /// <summary>Plays at Steps[index] times normal speed (also resumes from pause).</summary>
        public void SetSpeed(int index)
        {
            stepIndex = Mathf.Clamp(index, 0, Steps.Length - 1);
            paused = false;
            Apply();
        }

        public void CycleSpeed() => SetSpeed((stepIndex + 1) % Steps.Length);

        private void Apply()
        {
            Time.timeScale = paused ? 0f : Steps[stepIndex];
            Changed?.Invoke();
        }

        private void OnDisable() => Time.timeScale = 1f;
    }
}
