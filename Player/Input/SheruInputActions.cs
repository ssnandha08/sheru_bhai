using UnityEngine;
using UnityEngine.InputSystem;

namespace Sheru.Player
{
    /// <summary>
    /// Code-defined Input Actions (section 2: touch default + optional Bluetooth gamepad).
    /// No .inputactions asset needed — actions are built in code so they always compile.
    /// Keyboard/mouse bindings included for in-editor testing.
    /// </summary>
    public sealed class SheruInputActions : System.IDisposable
    {
        public InputActionMap Map { get; }

        public SheruInputActions()
        {
            Map = new InputActionMap("Sheru");

            // --- locomotion / camera ---
            Map.AddAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            Map.AddAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            Map.AddAction("Jump", InputActionType.Button);
            Map.AddAction("Sprint", InputActionType.Button);

            // --- combat / interaction ---
            Map.AddAction("Attack", InputActionType.Button);
            Map.AddAction("Heavy", InputActionType.Button);
            Map.AddAction("Interact", InputActionType.Button);
            Map.AddAction("Aim", InputActionType.Button);
            Map.AddAction("Roar", InputActionType.Button);

            // --- vehicle ---
            Map.AddAction("EnterVehicle", InputActionType.Button);
            Map.AddAction("Horn", InputActionType.Button);
            Map.AddAction("CameraSwitch", InputActionType.Button);
            Map.AddAction("Nitro", InputActionType.Button);
            Map.AddAction("Handbrake", InputActionType.Button);
            Map.AddAction("Throttle", InputActionType.Value, expectedControlType: "Axis");
            Map.AddAction("Brake", InputActionType.Value, expectedControlType: "Axis");
            Map.AddAction("Steering", InputActionType.Value, expectedControlType: "Axis");

            // --- system ---
            Map.AddAction("Pause", InputActionType.Button);

            BindKeyboardAndGamepad();
        }

        private void BindKeyboardAndGamepad()
        {
            // Keyboard + mouse (editor testing)
            Map["Move"].AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Map["Look"].AddBinding("<Mouse>/delta");
            Map["Jump"].AddBinding("<Keyboard>/space");
            Map["Sprint"].AddBinding("<Keyboard>/leftShift");
            Map["Attack"].AddBinding("<Mouse>/leftButton");
            Map["Heavy"].AddBinding("<Mouse>/rightButton");
            Map["Interact"].AddBinding("<Keyboard>/e");
            Map["Aim"].AddBinding("<Keyboard>/q");
            Map["Roar"].AddBinding("<Keyboard>/r");
            Map["EnterVehicle"].AddBinding("<Keyboard>/f");
            Map["Horn"].AddBinding("<Keyboard>/h");
            Map["CameraSwitch"].AddBinding("<Keyboard>/c");
            Map["Nitro"].AddBinding("<Keyboard>/leftCtrl");
            Map["Handbrake"].AddBinding("<Keyboard>/space");
            Map["Throttle"].AddBinding("<Keyboard>/w"); // used only while driving
            Map["Brake"].AddBinding("<Keyboard>/s");
            Map["Steering"].AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            Map["Pause"].AddBinding("<Keyboard>/escape");

            // Gamepad (Bluetooth controllers, section 2)
            Map["Move"].AddBinding("<Gamepad>/leftStick");
            Map["Look"].AddBinding("<Gamepad>/rightStick");
            Map["Jump"].AddBinding("<Gamepad>/buttonSouth");
            Map["Attack"].AddBinding("<Gamepad>/buttonWest");
            Map["Heavy"].AddBinding("<Gamepad>/buttonNorth");
            Map["Interact"].AddBinding("<Gamepad>/buttonEast");
            Map["Aim"].AddBinding("<Gamepad>/leftTrigger");
            Map["Roar"].AddBinding("<Gamepad>/rightTrigger");
            Map["EnterVehicle"].AddBinding("<Gamepad>/dpad/up");
            Map["Horn"].AddBinding("<Gamepad>/dpad/down");
            Map["CameraSwitch"].AddBinding("<Gamepad>/rightStickButton");
            Map["Nitro"].AddBinding("<Gamepad>/leftShoulder");
            Map["Handbrake"].AddBinding("<Gamepad>/rightShoulder");
            Map["Throttle"].AddBinding("<Gamepad>/rightTrigger");
            Map["Brake"].AddBinding("<Gamepad>/leftTrigger");
            Map["Steering"].AddBinding("<Gamepad>/leftStick/x");
            Map["Pause"].AddBinding("<Gamepad>/start");
        }

        public void Enable() => Map.Enable();
        public void Disable() => Map.Disable();
        public void Dispose() { Disable(); Map.Dispose(); }
    }
}
