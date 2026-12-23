// Stand-in for the Input System: tests press keys by setting wasPressedThisFrame.
using System;
using UnityEngine;

namespace UnityEngine.InputSystem
{
    public class ButtonControl { public bool wasPressedThisFrame; public bool isPressed; }
    public class Vector2Control { public Vector2 value; public Vector2 ReadValue() => value; }

    public class Keyboard
    {
        public static Keyboard current = new Keyboard();
        public ButtonControl digit1Key = new ButtonControl(), digit2Key = new ButtonControl(), digit3Key = new ButtonControl(), digit4Key = new ButtonControl(), digit5Key = new ButtonControl();
        public ButtonControl numpad1Key = new ButtonControl(), numpad2Key = new ButtonControl(), numpad3Key = new ButtonControl(), numpad4Key = new ButtonControl(), numpad5Key = new ButtonControl();
        public ButtonControl tKey = new ButtonControl(), tabKey = new ButtonControl(), xKey = new ButtonControl(), backspaceKey = new ButtonControl();
        public ButtonControl f1Key = new ButtonControl(), f2Key = new ButtonControl(), f3Key = new ButtonControl(), f4Key = new ButtonControl();
        public ButtonControl f5Key = new ButtonControl(), f6Key = new ButtonControl(), f7Key = new ButtonControl(), f8Key = new ButtonControl();
        public ButtonControl rKey = new ButtonControl(), spaceKey = new ButtonControl(), fKey = new ButtonControl(), cKey = new ButtonControl();
        public ButtonControl hKey = new ButtonControl(), escapeKey = new ButtonControl(), homeKey = new ButtonControl();

        public void Release()
        {
            foreach (var f in typeof(Keyboard).GetFields())
                if (f.FieldType == typeof(ButtonControl)) ((ButtonControl)f.GetValue(this)).wasPressedThisFrame = false;
        }
    }

    public class Mouse
    {
        public static Mouse current = new Mouse();
        public Vector2Control position = new Vector2Control(), delta = new Vector2Control(), scroll = new Vector2Control();
        public ButtonControl leftButton = new ButtonControl(), rightButton = new ButtonControl();
    }
}
