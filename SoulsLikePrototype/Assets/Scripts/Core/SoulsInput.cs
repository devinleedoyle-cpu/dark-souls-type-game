using UnityEngine;
using UnityEngine.InputSystem;

namespace Souls
{
    /// <summary>
    /// Central input hub. Keyboard/mouse stays on the classic Input Manager while the
    /// gamepad reads come from the modern Input System (project input handling: Both),
    /// so an Xbox controller works first-class everywhere - gameplay, menus, pause.
    /// Add new bindings here, then let the Controls screen document them.
    /// </summary>
    public static class SoulsInput
    {
        public static bool HasGamepad => Gamepad.current != null;

        // ---- Gameplay --------------------------------------------------------

        /// <summary>True while an interactive object (bonfire, chest, shard) is in reach.
        /// The player's A-jump is suppressed while this is set so A acts as the prompt.</summary>
        public static bool InteractCueActive { get; set; }

        public static bool JumpRequested =>
            HasGamepad && Gamepad.current.buttonSouth.wasPressedThisFrame && !InteractCueActive;

        /// <summary>Dedicated gamepad roll (B button). Keyboard roll stays Shift+Space.</summary>
        public static bool RollRequested =>
            HasGamepad && Gamepad.current.buttonEast.wasPressedThisFrame;

        public static bool SprintHeld =>
            Input.GetKey(KeyCode.LeftShift) || (HasGamepad && Gamepad.current.leftShoulder.isPressed);

        public static bool LightAttackRequested =>
            Input.GetMouseButtonDown(0) || (HasGamepad && Gamepad.current.buttonWest.wasPressedThisFrame);

        public static bool HeavyAttackRequested =>
            Input.GetKeyDown(KeyCode.Q) || (HasGamepad && Gamepad.current.buttonNorth.wasPressedThisFrame);

        public static bool WeaponSkillRequested =>
            Input.GetKeyDown(KeyCode.R) || (HasGamepad && Gamepad.current.rightShoulder.wasPressedThisFrame);

        public static bool MountRequested =>
            Input.GetKeyDown(KeyCode.M) || (HasGamepad && Gamepad.current.leftStickButton.wasPressedThisFrame);

        public static bool LockOnRequested =>
            Input.GetKeyDown(KeyCode.C) || Input.GetMouseButtonDown(2) ||
            (HasGamepad && Gamepad.current.rightStickButton.wasPressedThisFrame);

        public static bool FlaskRequested =>
            Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftControl) ||
            (HasGamepad && Gamepad.current.dpad.up.wasPressedThisFrame);

        /// <summary>The keyboard key, or the gamepad interact button (A) when a prompt is live.</summary>
        public static bool InteractRequested(KeyCode keyboardKey) =>
            Input.GetKeyDown(keyboardKey) || (HasGamepad && Gamepad.current.buttonSouth.wasPressedThisFrame);

        /// <summary>Analog right-stick look, deadzoned and normalized toward 1.</summary>
        public static Vector2 RightStickLook
        {
            get
            {
                if (!HasGamepad) return Vector2.zero;
                Vector2 raw = Gamepad.current.rightStick.ReadValue();
                float mag = raw.magnitude;
                if (mag < 0.2f) return Vector2.zero;
                float scaled = (mag - 0.2f) / 0.8f;
                return raw.normalized * scaled;
            }
        }

        // ---- Menus -----------------------------------------------------------

        /// <summary>Open / toggle the pause menu: ESC or the Xbox Menu button.</summary>
        public static bool PausePressed =>
            Input.GetKeyDown(KeyCode.Escape) || (HasGamepad && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool MenuConfirmPressed =>
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            (HasGamepad && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool MenuBackPressed =>
            Input.GetKeyDown(KeyCode.Escape) || (HasGamepad && Gamepad.current.buttonEast.wasPressedThisFrame);

        /// <summary>Discrete menu navigation: -1/0/1 per axis. D-pad wins over the stick.</summary>
        public static Vector2 MenuNav
        {
            get
            {
                if (!HasGamepad) return Vector2.zero;
                Vector2 pad = Gamepad.current.dpad.ReadValue();
                if (pad != Vector2.zero) return new Vector2(Mathf.Sign(pad.x), Mathf.Sign(pad.y));

                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                float mag = stick.magnitude;
                if (mag > 0.6f)
                {
                    Vector2 n = stick.normalized;
                    return new Vector2(Mathf.Sign(n.x), Mathf.Sign(n.y));
                }
                return Vector2.zero;
            }
        }
    }
}