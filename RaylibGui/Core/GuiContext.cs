using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Root runtime context for a standalone RaylibGui instance.
/// Owns input, shader/sprite/font pipelines, theme, factory, screen manager, and typed host services.
/// </summary>
public sealed class GuiContext : IDisposable
{
    private readonly Dictionary<Type, object> _services = new();

    public IGuiAssetResolver AssetResolver { get; set; }
    public bool IsHeadless { get; }
    public GuiTheme Theme { get; set; }
    public GuiInputState Input { get; } = new();
    public GuiShaderPipeline Shaders { get; }
    public GuiSpritePipeline Sprites { get; }
    public GuiFontPipeline Fonts { get; }
    public GuiFactory Factory { get; }
    public GuiScreenManager Screens { get; }

    public float ViewportWidth { get; private set; } = 1280f;
    public float ViewportHeight { get; private set; } = 720f;
    public float DeltaTime { get; private set; } = 1f / 60f;
    public float ElapsedTime { get; private set; }
    public bool IsPointerOverUi { get; internal set; }

    public Action? OnClickSound { get; set; }
    public Action? OnHoverSound { get; set; }

    /// <summary>Creates a new standalone GUI context with optional asset resolver, theme, and headless mode.</summary>
    public GuiContext(
        IGuiAssetResolver? assetResolver = null,
        GuiTheme? theme = null,
        bool isHeadless = false)
    {
        AssetResolver = assetResolver ?? new FileSystemGuiAssetResolver();
        Theme = theme ?? GuiTheme.DarkDefault();
        IsHeadless = isHeadless;

        Shaders = new GuiShaderPipeline(AssetResolver, isHeadless);
        Sprites = new GuiSpritePipeline(AssetResolver, Shaders, isHeadless);
        Fonts = new GuiFontPipeline(isHeadless);
        Factory = new GuiFactory(this);
        Screens = new GuiScreenManager();
    }

    /// <summary>Initializes GPU shaders and font resources for the active Raylib window.</summary>
    public void Initialize()
    {
        if (IsHeadless || !Raylib.IsWindowReady())
            return;

        ViewportWidth = MathF.Max(1f, Raylib.GetScreenWidth());
        ViewportHeight = MathF.Max(1f, Raylib.GetScreenHeight());
        Shaders.Initialize();
        Fonts.Initialize(AssetResolver);
    }

    /// <summary>Advances frame timing, viewport size, input polling, and shader globals.</summary>
    public void BeginFrame(float? dtOverride = null, float? viewportW = null, float? viewportH = null)
    {
        if (!IsHeadless && Raylib.IsWindowReady())
        {
            DeltaTime = dtOverride ?? MathF.Max(0f, Raylib.GetFrameTime());
            ViewportWidth = viewportW ?? MathF.Max(1f, Raylib.GetScreenWidth());
            ViewportHeight = viewportH ?? MathF.Max(1f, Raylib.GetScreenHeight());
            Input.BeginFrame(DeltaTime);
        }
        else
        {
            DeltaTime = dtOverride ?? (1f / 60f);
            if (viewportW.HasValue) ViewportWidth = MathF.Max(1f, viewportW.Value);
            if (viewportH.HasValue) ViewportHeight = MathF.Max(1f, viewportH.Value);
        }

        ElapsedTime += DeltaTime;
        IsPointerOverUi = false;
        Shaders.BeginFrame(ElapsedTime, new Vector2(ViewportWidth, ViewportHeight));
    }

    /// <summary>Registers a host service instance accessible to callbacks by type.</summary>
    public void SetService<T>(T value) where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        _services[typeof(T)] = value;
    }

    /// <summary>Retrieves a registered host service or throws if missing.</summary>
    public T GetService<T>() where T : class
    {
        if (_services.TryGetValue(typeof(T), out object? obj) && obj is T typed)
            return typed;
        throw new InvalidOperationException($"GuiContext service of type '{typeof(T).Name}' is not registered.");
    }

    /// <summary>Attempts to retrieve a registered host service by type.</summary>
    public bool TryGetService<T>(out T value) where T : class
    {
        if (_services.TryGetValue(typeof(T), out object? obj) && obj is T typed)
        {
            value = typed;
            return true;
        }
        value = null!;
        return false;
    }

    /// <summary>Unregisters a host service of the specified type.</summary>
    public void RemoveService<T>() where T : class => _services.Remove(typeof(T));

    /// <summary>Runs layout, focus routing, and widget updates across all visible screens.</summary>
    public void Update() => Screens.Update(this);

    /// <summary>Renders all visible screens back-to-front in screen space.</summary>
    public void Draw() => Screens.Draw(this);

    /// <summary>Disposes all screens, cached sprites, fonts, shaders, and service references.</summary>
    public void Dispose()
    {
        Screens.Dispose();
        Sprites.Dispose();
        Fonts.Dispose();
        Shaders.Dispose();
        _services.Clear();
    }
}
