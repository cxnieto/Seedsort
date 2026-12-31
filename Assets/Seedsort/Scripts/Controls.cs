using UnityEngine;
using UnityEngine.InputSystem;

public static class Controls
{
    static Keyboard K => Keyboard.current;
    static Gamepad G => Gamepad.current;
    /// The gamepad was the last thing touched, so the tags name its buttons.
    public static bool OnPad { get; private set; }
    /// The gamepad in use was unplugged or ran out of battery a moment ago.
    public static bool Lost { get; private set; }

    public static void Tick()
    {
        Lost = OnPad && G == null;
        if (Lost || K?.anyKey.wasPressedThisFrame == true || Moved || Mouse.current?.leftButton.wasPressedThisFrame == true) OnPad = false;
        else if (G is { } g && (g.leftStick.ReadValue().sqrMagnitude > 0.25f || g.dpad.ReadValue() != Vector2.zero || g.buttonSouth.isPressed || g.startButton.isPressed)) OnPad = true;
    }

    static bool Down(Key k) => K != null && K[k].wasPressedThisFrame;

    public static bool Left => Down(Key.A) || Down(Key.LeftArrow) || G is { } g && (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame);
    public static bool Right => Down(Key.D) || Down(Key.RightArrow) || G is { } g && (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame);
    public static bool Up => Down(Key.W) || Down(Key.UpArrow) || G is { } g && (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame);
    public static bool Low => Down(Key.S) || Down(Key.DownArrow) || G is { } g && (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame);
    public static bool Yes => Down(Key.Space) || Down(Key.Enter) || G is { } g && g.buttonSouth.wasPressedThisFrame;
    public static bool Pause => Down(Key.Escape) || G is { } g && g.startButton.wasPressedThisFrame;
    public static bool Back => Down(Key.Escape) || G is { } g && g.buttonEast.wasPressedThisFrame;

    /// The number that has been typed, or -1.
    public static int Digit
    {
        get
        {
            if (K == null) return -1;
            for (int i = 0; i < 10; i++) if (K[i == 0 ? Key.Digit0 : Key.Digit1 + (i - 1)].wasPressedThisFrame || K[Key.Numpad0 + i].wasPressedThisFrame) return i;
            return -1;
        }
    }

    public static bool Click(out Vector2 at)
    {
        at = Mouse.current != null ? Mouse.current.position.ReadValue() : default;
        return Mouse.current is { } m && m.leftButton.wasPressedThisFrame;
    }

    public static bool Moved => Mouse.current is { } m && m.delta.ReadValue().sqrMagnitude > 0.2f;
}
