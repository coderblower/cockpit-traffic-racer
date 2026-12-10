using System;
using CockpitRacer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CockpitRacer.Gameplay
{
    public interface ISteerInput
    {
        float Steer { get; }
        bool Brake { get; }
        bool Nitro { get; }
    }

    /// <summary>
    /// Unified Desktop Keyboard + On-Screen Mobile Touch + Mobile Tilt Accelerometer input handler.
    /// </summary>
    public class SteerInputManager : MonoBehaviour, ISteerInput
    {
        [SerializeField] private float tiltSensitivity = 2.35f;
        [SerializeField] private float tiltDeadZone = 0.045f;

        public float Steer { get; private set; }
        public bool Brake { get; private set; }
        public bool Nitro { get; private set; }

        public event Action CameraSwitchPressed;
        public event Action HeadlightTogglePressed;
        public event Action PauseTogglePressed;

        private bool _touchLeft;
        private bool _touchRight;
        private bool _touchBrake;
        private bool _touchNitro;

        private void Awake()
        {
            if (Accelerometer.current != null && !Accelerometer.current.enabled)
                InputSystem.EnableDevice(Accelerometer.current);
        }

        private void Update()
        {
            float keySteer = 0f;
            bool keyBrake = false;
            bool keyNitro = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keySteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keySteer += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keyBrake = true;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed || kb.leftShiftKey.isPressed || kb.spaceKey.isPressed)
                    keyNitro = true;

                if (kb.cKey.wasPressedThisFrame) CameraSwitchPressed?.Invoke();
                if (kb.hKey.wasPressedThisFrame) HeadlightTogglePressed?.Invoke();
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) PauseTogglePressed?.Invoke();
            }

            float touchSteer = 0f;
            if (_touchLeft) touchSteer -= 1f;
            if (_touchRight) touchSteer += 1f;

            float tiltSteer = 0f;
            if (SaveService.Data.useTilt && Accelerometer.current != null)
            {
                if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
                float ax = Accelerometer.current.acceleration.ReadValue().x;
                if (Mathf.Abs(ax) >= tiltDeadZone)
                    tiltSteer = Mathf.Clamp(ax * tiltSensitivity, -1f, 1f);
            }

            float combined = keySteer + touchSteer + tiltSteer;
            Steer = Mathf.Clamp(combined, -1f, 1f);
            Brake = keyBrake || _touchBrake;
            Nitro = keyNitro || _touchNitro;
        }

        public void SetTouchLeft(bool pressed) => _touchLeft = pressed;
        public void SetTouchRight(bool pressed) => _touchRight = pressed;
        public void SetTouchBrake(bool pressed) => _touchBrake = pressed;
        public void SetTouchNitro(bool pressed) => _touchNitro = pressed;

        public void ResetTouches()
        {
            _touchLeft = false;
            _touchRight = false;
            _touchBrake = false;
            _touchNitro = false;
        }
    }
}

