using Raylib_cs;

public static class UIInput
{
    private static bool _leftClickAvailable;

    public static bool HasUnconsumedLeftClick => _leftClickAvailable;

    public static void BeginFrame() =>
        _leftClickAvailable = Raylib.IsMouseButtonPressed(MouseButton.MOUSE_BUTTON_LEFT);

    public static void BeginFrame(bool leftClickPressed) =>
        _leftClickAvailable = leftClickPressed;

    public static bool TryConsumeClick()
    {
        if (!_leftClickAvailable)
            return false;

        _leftClickAvailable = false;
        return true;
    }

    public static void ConsumeClick() => _leftClickAvailable = false;
}
