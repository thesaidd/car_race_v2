using GeceHatti.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GeceHatti
{
    /// <summary>Reads the Drive action map. Keyboard steering is flagged as digital so the vehicle can smooth it; stick and wheel pass through.</summary>
    public sealed class InputReader
    {
        private readonly InputActionMap _map;
        private readonly InputAction _throttle, _brake, _steerKeys, _steerAnalog, _look, _handbrake, _nitro, _camera, _rear, _reset, _up, _down, _pause, _interact;

        public InputReader(InputActionAsset asset)
        {
            _map = asset != null ? asset.FindActionMap("Drive") : null;
            if (_map == null) { Debug.LogWarning("Gece Hattı: input actions asset is missing; using built-in keyboard bindings."); _map = Fallback(); }
            _throttle = Find("Throttle"); _brake = Find("Brake"); _steerKeys = Find("SteerKeys"); _steerAnalog = Find("SteerAnalog"); _look = Find("Look");
            _handbrake = Find("Handbrake"); _nitro = Find("Nitro"); _camera = Find("Camera"); _rear = Find("RearLook"); _reset = Find("Reset");
            _up = Find("ShiftUp"); _down = Find("ShiftDown"); _pause = Find("Pause"); _interact = Find("Interact");
            _map.Enable();
        }

        private InputAction Find(string name) => _map.FindAction(name);
        public void Dispose() => _map.Disable();

        public DriveInput Drive(float sensitivity)
        {
            float keys = Axis(_steerKeys), analog = Axis(_steerAnalog);
            bool digital = Mathf.Abs(keys) > 0.01f || Mathf.Abs(analog) < 0.01f;
            // A mild curve gives fine control around the centre of a stick.
            float shaped = Mathf.Sign(analog) * Mathf.Pow(Mathf.Abs(analog), Mathf.Lerp(1.7f, 1f, Mathf.InverseLerp(0.5f, 1.5f, sensitivity)));
            return new DriveInput
            {
                throttle = Mathf.Clamp01(Axis(_throttle)), brake = Mathf.Clamp01(Axis(_brake)),
                steer = Mathf.Clamp(digital ? keys : shaped, -1f, 1f), digitalSteer = digital,
                handbrake = Held(_handbrake), nitro = Held(_nitro)
            };
        }

        private static float Axis(InputAction a) => a != null ? a.ReadValue<float>() : 0f;
        private static bool Held(InputAction a) => a != null && a.IsPressed();
        private static bool Down(InputAction a) => a != null && a.WasPressedThisFrame();

        public Vector2 Look => _look != null ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool RearLook => Held(_rear);
        public bool CameraPressed => Down(_camera);
        public bool ResetPressed => Down(_reset);
        public bool ShiftUpPressed => Down(_up);
        public bool ShiftDownPressed => Down(_down);
        public bool PausePressed => Down(_pause);
        public bool InteractPressed => Down(_interact);

        private static InputActionMap Fallback()
        {
            var m = new InputActionMap("Drive");
            m.AddAction("Throttle", InputActionType.Value, "<Keyboard>/w"); m.AddAction("Brake", InputActionType.Value, "<Keyboard>/s");
            m.AddAction("SteerKeys", InputActionType.Value).AddCompositeBinding("1DAxis").With("negative", "<Keyboard>/a").With("positive", "<Keyboard>/d");
            m.AddAction("SteerAnalog", InputActionType.Value, "<Gamepad>/leftStick/x");
            foreach (var (n, k) in new[] { ("Handbrake", "space"), ("Nitro", "leftShift"), ("Camera", "c"), ("RearLook", "b"), ("Reset", "r"), ("ShiftUp", "e"), ("ShiftDown", "q"), ("Pause", "escape"), ("Interact", "f") })
                m.AddAction(n, InputActionType.Button, "<Keyboard>/" + k);
            return m;
        }
    }
}
