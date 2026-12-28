using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelSoul.Gameplay.Input
{
    public sealed class UnityInputSource : MonoBehaviour, IPlayerInputSource
    {
        private readonly SoulslikeInputResolver _resolver = new();
        public bool DebugResetPressed { get; private set; }
        public bool DebugToggleShieldPressed { get; private set; }
        public bool DebugCycleRollPressed { get; private set; }
        public bool DebugCycleLoadPressed { get; private set; }
        public bool DebugToggleHudPressed { get; private set; }
        public bool IsUsingGamepad { get; private set; }

        public PlayerInputSnapshot ReadFrameSnapshot()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            DebugResetPressed = keys?.f1Key.wasPressedThisFrame == true;
            DebugToggleShieldPressed = keys?.f3Key.wasPressedThisFrame == true;
            DebugCycleRollPressed = keys?.f4Key.wasPressedThisFrame == true;
            DebugCycleLoadPressed = keys?.f2Key.wasPressedThisFrame == true;
            DebugToggleHudPressed = keys?.f5Key.wasPressedThisFrame == true;

            if ((keys != null && keys.anyKey.wasPressedThisFrame) ||
                mouse?.leftButton.wasPressedThisFrame == true ||
                mouse?.rightButton.wasPressedThisFrame == true)
                IsUsingGamepad = false;
            else if (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.rightShoulder.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame ||
                pad.rightTrigger.ReadValue() >= .5f || pad.dpad.ReadValue().sqrMagnitude > .01f ||
                pad.leftStick.ReadValue().sqrMagnitude > .16f))
                IsUsingGamepad = true;

            float x = (keys?.dKey.isPressed == true ? 1f : 0f) - (keys?.aKey.isPressed == true ? 1f : 0f);
            if (x == 0f && pad != null)
            {
                x = pad.dpad.ReadValue().x;
                if (x == 0f) x = pad.leftStick.ReadUnprocessedValue().x;
            }

            float y = (keys?.wKey.isPressed == true ? 1f : 0f) - (keys?.sKey.isPressed == true ? 1f : 0f);
            if (y == 0 && pad != null) y = pad.leftStick.ReadValue().y;
            return _resolver.Resolve(new RawCombatInputState(
                moveX: x, climbAxis: y,
                shiftHeld: keys?.leftShiftKey.isPressed == true || keys?.rightShiftKey.isPressed == true,
                mouseLeftPressed: mouse?.leftButton.wasPressedThisFrame == true,
                mouseRightHeld: mouse?.rightButton.isPressed == true,
                spacePressed: keys?.spaceKey.wasPressedThisFrame == true,
                rPressed: keys?.rKey.wasPressedThisFrame == true,
                qPressed: keys?.qKey.wasPressedThisFrame == true,
                gamepadRBPressed: pad?.rightShoulder.wasPressedThisFrame == true,
                gamepadRT: pad?.rightTrigger.ReadValue() ?? 0f,
                gamepadLBHeld: pad?.leftShoulder.isPressed == true,
                gamepadBPressed: pad?.buttonEast.wasPressedThisFrame == true,
                gamepadXPressed: pad?.buttonWest.wasPressedThisFrame == true,
                gamepadYPressed: pad?.buttonNorth.wasPressedThisFrame == true,
                sHeld: keys?.sKey.isPressed == true,
                jumpKeyPressed: keys?.wKey.wasPressedThisFrame == true || keys?.kKey.wasPressedThisFrame == true,
                ePressed: keys?.eKey.wasPressedThisFrame == true,
                gamepadAPressed: pad?.buttonSouth.wasPressedThisFrame == true,
                gamepadDownHeld: pad != null && (pad.dpad.down.isPressed || pad.leftStick.ReadValue().y <= -.5f),
                gamepadInteractPressed: pad?.dpad.up.wasPressedThisFrame == true));
        }
    }
}
