using System;
using UnityEngine;

namespace PixelSoul.Gameplay.Input
{
    public readonly struct PlayerInputSnapshot
    {
        public readonly Vector2 Move;
        public readonly bool GuardHeld;
        public readonly bool CrouchHeld;
        public readonly bool LightAttackPressed;
        public readonly bool HeavyAttackPressed;
        public readonly bool RollPressed;
        public readonly bool JumpPressed;
        public readonly bool HealPressed;
        public readonly bool InteractPressed;
        public readonly bool QuickDropPressed;

        public readonly bool SwapWeaponPressed;

        public PlayerInputSnapshot(Vector2 move, bool guardHeld, bool crouchHeld, bool lightAttackPressed,
            bool heavyAttackPressed, bool rollPressed, bool jumpPressed, bool healPressed,
            bool interactPressed, bool quickDropPressed)
            : this(move, guardHeld, crouchHeld, lightAttackPressed, heavyAttackPressed, rollPressed,
                jumpPressed, healPressed, interactPressed, quickDropPressed, swapWeaponPressed: false) { }

        public PlayerInputSnapshot(
            Vector2 move,
            bool guardHeld,
            bool crouchHeld,
            bool lightAttackPressed,
            bool heavyAttackPressed,
            bool rollPressed,
            bool jumpPressed,
            bool healPressed,
            bool interactPressed,
            bool quickDropPressed,
            bool swapWeaponPressed)
        {
            Move = move;
            GuardHeld = guardHeld;
            CrouchHeld = crouchHeld;
            LightAttackPressed = lightAttackPressed;
            HeavyAttackPressed = heavyAttackPressed;
            RollPressed = rollPressed;
            JumpPressed = jumpPressed;
            HealPressed = healPressed;
            InteractPressed = interactPressed;
            QuickDropPressed = quickDropPressed;
            SwapWeaponPressed = swapWeaponPressed;
        }
    }

    public readonly struct RawCombatInputState
    {
        public readonly float MoveX;
        public readonly bool ShiftHeld;
        public readonly bool MouseLeftPressed;
        public readonly bool MouseRightHeld;
        public readonly bool SpacePressed;
        public readonly bool RPressed;
        public readonly bool QPressed;
        public readonly bool GamepadRBPressed;
        public readonly float GamepadRT;
        public readonly bool GamepadLBHeld;
        public readonly bool GamepadBPressed;
        public readonly bool GamepadXPressed;
        public readonly bool GamepadYPressed;
        public readonly bool GamepadDPadRightPressed;

        public RawCombatInputState(
            float moveX = 0f,
            bool shiftHeld = false,
            bool mouseLeftPressed = false,
            bool mouseRightHeld = false,
            bool spacePressed = false,
            bool rPressed = false,
            bool qPressed = false,
            bool gamepadRBPressed = false,
            float gamepadRT = 0f,
            bool gamepadLBHeld = false,
            bool gamepadBPressed = false,
            bool gamepadXPressed = false,
            bool gamepadYPressed = false,
            bool gamepadDPadRightPressed = false)
        {
            MoveX = moveX;
            ShiftHeld = shiftHeld;
            MouseLeftPressed = mouseLeftPressed;
            MouseRightHeld = mouseRightHeld;
            SpacePressed = spacePressed;
            RPressed = rPressed;
            QPressed = qPressed;
            GamepadRBPressed = gamepadRBPressed;
            GamepadRT = gamepadRT;
            GamepadLBHeld = gamepadLBHeld;
            GamepadBPressed = gamepadBPressed;
            GamepadXPressed = gamepadXPressed;
            GamepadYPressed = gamepadYPressed;
            GamepadDPadRightPressed = gamepadDPadRightPressed;
        }
    }

    public sealed class SoulslikeInputResolver
    {
        private bool _rtHeld;

        public PlayerInputSnapshot Resolve(in RawCombatInputState raw)
        {
            // Flat ground uses only X. Apply the deadzone once, without rescaling.
            float x = raw.MoveX;
            x = Math.Abs(x) >= .2f ? Math.Max(-1f, Math.Min(1f, x)) : 0f;

            bool rtPressed = !_rtHeld && raw.GamepadRT >= .5f;
            if (rtPressed) _rtHeld = true;
            else if (raw.GamepadRT < .25f) _rtHeld = false;

            bool heavy = rtPressed || (raw.ShiftHeld && raw.MouseLeftPressed);
            return new PlayerInputSnapshot(
                move: new Vector2(x, 0f),
                guardHeld: raw.MouseRightHeld || raw.GamepadLBHeld,
                crouchHeld: false,
                lightAttackPressed: !heavy && (raw.MouseLeftPressed || raw.GamepadRBPressed),
                heavyAttackPressed: heavy,
                rollPressed: raw.SpacePressed || raw.GamepadBPressed,
                jumpPressed: false,
                healPressed: raw.RPressed || raw.GamepadXPressed,
                interactPressed: false,
                quickDropPressed: false,
                swapWeaponPressed: raw.QPressed || raw.GamepadYPressed || raw.GamepadDPadRightPressed);
        }
    }

    /// <summary>
    /// 玩家输入抽象：运行时由 Unity New Input System 实现，单测中可注入 FakeInputSource 重放操作。
    /// </summary>
    public interface IPlayerInputSource
    {
        PlayerInputSnapshot ReadFrameSnapshot();
    }
}
