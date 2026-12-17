using System;
using OffDuty.Play;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OffDuty.Game
{
    // Unity binding for the portable PlayerIntent. Buttons are events (two
    // transitions can occur inside one frame), mouse delta is read once per Update.
    internal sealed class UnityIntentSource : IDisposable
    {
        private readonly InputActionMap map;
        private readonly InputAction move, look;
        private readonly IntentBuffer buffer = new IntentBuffer();
        private readonly long roundId;
        private int sequence;
        private bool skipLook = true, releaseGrip;

        internal UnityIntentSource(InputActionAsset controls, long round, int sequence, bool release, Action cancelRequested)
        {
            roundId = round;
            this.sequence = sequence;
            releaseGrip = release;
            map = controls.FindActionMap("Office", true).Clone();
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            Bind("Grab", buffer.SetGrab);
            Bind("Use", buffer.SetUse);
            Bind("Brake", buffer.SetBrake);
            Bind("Recover", buffer.SetRecover);
            Bind("Cancel", held => {
                if (cancelRequested == null) buffer.SetCancel(held);
                else if (held) cancelRequested();
            });
            map.Enable();
        }

        private void Bind(string name, Action<bool> set)
        {
            var action = map.FindAction(name, true);
            action.performed += _ => set(true);
            action.canceled += _ => set(false);
        }

        internal void Capture(float radiansPerPixel)
        {
            var axes = move.ReadValue<Vector2>();
            var pixels = look.ReadValue<Vector2>();
            buffer.Forward = Mathf.Clamp(axes.y, -1, 1);
            buffer.Strafe = Mathf.Clamp(axes.x, -1, 1);
            if (!skipLook) buffer.Look(pixels.x * radiansPerPixel, pixels.y * radiansPerPixel);
            skipLook = false;
        }

        internal PlayerIntent Read(int slot, bool tap)
        {
            if (releaseGrip)
            {
                // A hold-mode release may have happened outside the game.
                // Submit a real edge first, then drain any fresh clicks.
                releaseGrip = false;
                return new PlayerIntent(roundId, slot, ++sequence) { GrabReleased = true };
            }
            buffer.TapMode = tap;
            return buffer.Read(roundId, slot, ++sequence);
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
