using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace InfraVerseXR.Gameplay
{
public enum GameKey { Flag, Isolate, Restore, Reconnect, Protect, Verify, Restart, Hint, Use }

/// <summary>
/// Entrées clavier/souris compatibles Input System (nouveau) et Input Manager (ancien).
/// Les touches de déplacement sont physiques : WASD = ZQSD sur un clavier AZERTY. Les flèches fonctionnent aussi.
/// Blocked = vrai pendant un dialogue ou une transition : le jeu ne reçoit plus d'entrées (la souris est libre).
/// </summary>
public static class GameInput
{
    public static bool Blocked { get; set; }

    public static Vector2 Move() => Blocked ? Vector2.zero : RawMove();
    public static bool Jump() => !Blocked && RawJump();
    public static bool Sprint() => !Blocked && RawSprint();
    public static bool LookHeld() => !Blocked && RawLookHeld();
    public static Vector2 LookDelta() => Blocked ? Vector2.zero : RawLookDelta();
    public static float Scroll() => Blocked ? 0f : RawScroll();
    public static bool FreeCursorHeld() => RawFreeCursorHeld();
    public static bool EscapePressed() => RawEscapePressed();
    public static bool ClickPressed() => RawClickPressed();
    public static bool CameraCycle() => !Blocked && RawCameraCycle();
    public static int CameraDirect() => Blocked ? 0 : RawCameraDirect();
    public static bool Pressed(GameKey k) => !Blocked && RawPressed(k);

    /// <summary>Entrée / Entrée du pavé : valider un dialogue (fonctionne même quand le jeu est bloqué).</summary>
    public static bool SubmitPressed() => RawSubmit();

#if ENABLE_INPUT_SYSTEM
    private static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
    private static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }

    private static Vector2 RawMove()
    {
        float x = (Held(Key.D) || Held(Key.RightArrow) ? 1f : 0f) - (Held(Key.A) || Held(Key.LeftArrow) ? 1f : 0f);
        float y = (Held(Key.W) || Held(Key.UpArrow) ? 1f : 0f) - (Held(Key.S) || Held(Key.DownArrow) ? 1f : 0f);
        Vector2 v = new Vector2(x, y);
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }

    private static bool RawJump() { return Down(Key.Space); }
    private static bool RawSprint() { return Held(Key.LeftShift) || Held(Key.RightShift); }
    private static bool RawLookHeld() { return Mouse.current != null && Mouse.current.rightButton.isPressed; }
    private static Vector2 RawLookDelta() { return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero; }
    private static float RawScroll() { return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f; }
    private static bool RawFreeCursorHeld() { return Held(Key.LeftAlt) || Held(Key.RightAlt); }
    private static bool RawEscapePressed() { return Down(Key.Escape); }
    private static bool RawClickPressed() { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; }
    private static bool RawCameraCycle() { return Down(Key.Tab); }
    private static bool RawSubmit() { return Down(Key.Enter) || Down(Key.NumpadEnter); }

    private static int RawCameraDirect()
    {
        if (Down(Key.Digit1) || Down(Key.Numpad1)) return 1;
        if (Down(Key.Digit2) || Down(Key.Numpad2)) return 2;
        if (Down(Key.Digit3) || Down(Key.Numpad3)) return 3;
        if (Down(Key.Digit4) || Down(Key.Numpad4)) return 4;
        return 0;
    }

    private static bool RawPressed(GameKey k)
    {
        switch (k)
        {
            case GameKey.Flag: return Down(Key.F);
            case GameKey.Isolate: return Down(Key.I);
            case GameKey.Restore: return Down(Key.R);
            case GameKey.Reconnect: return Down(Key.C);
            case GameKey.Protect: return Down(Key.P);
            case GameKey.Restart: return Down(Key.G);
            case GameKey.Hint: return Down(Key.H);
            case GameKey.Use: return Down(Key.E);
            default: return Down(Key.V);
        }
    }
#else
    private static Vector2 RawMove()
    {
        Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }

    private static bool RawJump() { return Input.GetKeyDown(KeyCode.Space); }
    private static bool RawSprint() { return Input.GetKey(KeyCode.LeftShift); }
    private static bool RawLookHeld() { return Input.GetMouseButton(1); }
    private static Vector2 RawLookDelta() { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f; }
    private static float RawScroll() { return Input.mouseScrollDelta.y; }
    private static bool RawFreeCursorHeld() { return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt); }
    private static bool RawEscapePressed() { return Input.GetKeyDown(KeyCode.Escape); }
    private static bool RawClickPressed() { return Input.GetMouseButtonDown(0); }
    private static bool RawCameraCycle() { return Input.GetKeyDown(KeyCode.Tab); }
    private static bool RawSubmit() { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); }

    private static int RawCameraDirect()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return 3;
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) return 4;
        return 0;
    }

    private static bool RawPressed(GameKey k)
    {
        switch (k)
        {
            case GameKey.Flag: return Input.GetKeyDown(KeyCode.F);
            case GameKey.Isolate: return Input.GetKeyDown(KeyCode.I);
            case GameKey.Restore: return Input.GetKeyDown(KeyCode.R);
            case GameKey.Reconnect: return Input.GetKeyDown(KeyCode.C);
            case GameKey.Protect: return Input.GetKeyDown(KeyCode.P);
            case GameKey.Restart: return Input.GetKeyDown(KeyCode.G);
            case GameKey.Hint: return Input.GetKeyDown(KeyCode.H);
            case GameKey.Use: return Input.GetKeyDown(KeyCode.E);
            default: return Input.GetKeyDown(KeyCode.V);
        }
    }
#endif
}
}
