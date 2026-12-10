using UnityEngine;
using UnityEngine.InputSystem;

namespace BaoThep
{
    public struct InputFrame
    {
        public float x;
        public bool up, down, fire, jumpPressed, lockAim, pausePressed, startPressed, backPressed;
    }

    /// <summary>
    /// Ban phim: A/D chay, W ngam len, S nam/ngam xuong, J ban, K nhay, L khoa chan, Esc tam dung, Enter bat dau.
    /// Phim mui ten + Z (ban) + X/Space (nhay) cung dung duoc. Tay cam: cần trai/D-pad, X ban, A nhay, RB khoa, Start.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Thay ban phim bang nguon khac (test tu dong, che do demo). null = doc ban phim/tay cam.</summary>
        public static System.Func<InputFrame> Override;

        public static InputFrame Read()
        {
            if (Override != null)
                return Override();
            var f = new InputFrame();
            float x = 0;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
                f.up |= k.wKey.isPressed || k.upArrowKey.isPressed;
                f.down |= k.sKey.isPressed || k.downArrowKey.isPressed;
                f.fire |= k.jKey.isPressed || k.zKey.isPressed;
                f.jumpPressed |= k.kKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                f.lockAim |= k.lKey.isPressed || k.leftShiftKey.isPressed;
                f.pausePressed |= k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
                f.backPressed |= k.escapeKey.wasPressedThisFrame;
                f.startPressed |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 s = g.leftStick.ReadValue() + g.dpad.ReadValue();
                if (Mathf.Abs(s.x) > 0.4f) x += Mathf.Sign(s.x);
                f.up |= s.y > 0.5f;
                f.down |= s.y < -0.5f;
                f.fire |= g.buttonWest.isPressed || g.rightTrigger.isPressed;
                f.jumpPressed |= g.buttonSouth.wasPressedThisFrame;
                f.lockAim |= g.rightShoulder.isPressed;
                f.pausePressed |= g.startButton.wasPressedThisFrame;
                f.backPressed |= g.selectButton.wasPressedThisFrame;
                f.startPressed |= g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame;
            }
            f.x = Mathf.Clamp(x, -1f, 1f);
            return f;
        }
    }
}
