using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Reads the single input this game has - jump - and holds it until the physics step takes it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Presses are sampled in Update because a frame can pass without a physics step, and a press seen
    /// only in that frame would otherwise be dropped. The latch is cleared exclusively by
    /// <see cref="ConsumeJumpPress"/>, so exactly one jump comes out of one press.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        bool jumpPressLatched;
        bool jumpHeld;
        bool drivenHeld;

        /// <summary>
        /// True while the player keeps the jump input down, which the motor uses to cut a jump short.
        /// </summary>
        public bool JumpHeld => jumpHeld;

        void Update()
        {
            bool pressed = false;
            bool held = false;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                ButtonControl space = keyboard.spaceKey;
                pressed |= space.wasPressedThisFrame;
                held |= space.isPressed;
            }

            // Pointer covers the editor mouse and the device touchscreen alike, so the sample needs no
            // per-platform branch here.
            //
            // A press that lands on a button is not a press on the level. The whole screen is the jump
            // control, and the pause button sits inside it, so pressing pause used to pause the game and
            // jump at the same time - the character came back from the pause menu already in the air.
            Pointer pointer = Pointer.current;
            if (pointer != null && !OverButton())
            {
                ButtonControl press = pointer.press;
                pressed |= press.wasPressedThisFrame;
                held |= press.isPressed;
            }

            if (pressed)
            {
                jumpPressLatched = true;
            }

            jumpHeld = held || drivenHeld;
        }

        /// <summary>
        /// Whether the pointer is currently over something the UI will take.
        /// </summary>
        /// <remarks>
        /// Only the pause button raycasts: every readout is drawn with its raycast target off precisely
        /// so that the rest of the screen stays a jump control.
        /// </remarks>
        static bool OverButton()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>
        /// Drives the jump from somewhere other than a device. The automated bot uses it; nothing in the
        /// game does.
        /// </summary>
        /// <param name="pressed">whether a new press happened, latched like a device press</param>
        /// <param name="held">whether the jump is held down, kept until the next call</param>
        /// <remarks>
        /// <para>
        /// A test can drive the real devices instead, and the ones that measure the jump itself do. A bot
        /// playing for five minutes cannot: it presses and releases several times a second, and two
        /// events queued into the same frame arrive as a single state change with no press edge between
        /// them, so roughly one jump in a few hundred silently does not happen. On a device nobody can
        /// press and release inside one frame, so the game never meets this; in a five minute automated
        /// run it is the difference between crossing three kilometres and walking off the first ledge.
        /// </para>
        /// <para>
        /// It is a seam rather than a back door. Everything after this point - the latch, the buffer, the
        /// coyote window, the cut - is the same code the device path runs through.
        /// </para>
        /// </remarks>
        public void DriveJump(bool pressed, bool held)
        {
            if (pressed)
            {
                jumpPressLatched = true;
            }

            drivenHeld = held;
            jumpHeld = jumpHeld || held;
        }

        /// <summary>
        /// Returns true once per press and clears the latch.
        /// </summary>
        public bool ConsumeJumpPress()
        {
            if (!jumpPressLatched)
            {
                return false;
            }

            jumpPressLatched = false;
            return true;
        }

        void OnDisable()
        {
            // A latch left over from before a pause would fire a jump the player never asked for.
            jumpPressLatched = false;
            jumpHeld = false;
            drivenHeld = false;
        }
    }
}
