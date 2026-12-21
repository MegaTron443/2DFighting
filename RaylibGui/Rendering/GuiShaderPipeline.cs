using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Standalone shader registry and batched uniform uploader for RaylibGui.
/// Uploads global u_Time / u_Resolution once per frame and caches uniform locations.
/// </summary>
public sealed class GuiShaderPipeline : IDisposable
{
    private readonly IGuiAssetResolver _resolver;
    private readonly bool _isHeadless;
    private readonly Dictionary<string, Shader> _shaders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(uint ShaderId, string Uniform), int> _uniformLocations = new();
    private readonly Dictionary<uint, uint> _globalUploadFrame = new();

    private uint _currentShaderGpuId;
    private uint _frameIndex;
    private float _elapsedTime;
    private Vector2 _resolution = new(1280f, 720f);

    public int LoadedShaderCount => _shaders.Count;
    public string? ActiveShaderId { get; private set; }

    /// <summary>Creates a shader pipeline backed by the specified asset resolver.</summary>
    public GuiShaderPipeline(IGuiAssetResolver resolver, bool isHeadless = false)
    {
        _resolver = resolver;
        _isHeadless = isHeadless;
    }

    /// <summary>Compiles built-in GUI shaders (allowing optional on-disk overrides).</summary>
    public void Initialize()
    {
        Dispose();
        if (_isHeadless || !Raylib.IsWindowReady())
            return;

        foreach (var (id, fallbackSrc) in GuiBuiltInShaders.FragmentSources)
        {
            string? overridePath = _resolver.ResolveFile("Assets", "Shaders", $"{id}.fs")
                                ?? _resolver.ResolveFile("Shaders", $"{id}.fs");

            if (overridePath != null && File.Exists(overridePath))
            {
                Shader diskShader = Raylib.LoadShader(null, overridePath);
                if (diskShader.id > 0)
                {
                    _shaders[id] = diskShader;
                    continue;
                }
            }

            Shader memShader = Raylib.LoadShaderFromMemory(null, fallbackSrc);
            if (memShader.id > 0)
                _shaders[id] = memShader;
        }
    }

    /// <summary>Updates per-frame global time and resolution uniforms.</summary>
    public void BeginFrame(float elapsedTime, Vector2 resolution)
    {
        _frameIndex++;
        _elapsedTime = elapsedTime;
        _resolution = resolution;
    }

    /// <summary>Returns a cached shader by ID or loads it from disk if available.</summary>
    public Shader LoadOrGet(string id, string? fragPath = null, string? vertPath = null)
    {
        if (_isHeadless || !Raylib.IsWindowReady() || string.IsNullOrWhiteSpace(id))
            return default;

        if (_shaders.TryGetValue(id, out Shader existing) && existing.id > 0)
            return existing;

        string? resolvedFrag = fragPath != null
            ? (_resolver.ResolveFile(fragPath) ?? (File.Exists(fragPath) ? fragPath : null))
            : (_resolver.ResolveFile("Assets", "Shaders", $"{id}.fs") ?? _resolver.ResolveFile("Shaders", $"{id}.fs"));

        string? resolvedVert = vertPath != null
            ? (_resolver.ResolveFile(vertPath) ?? (File.Exists(vertPath) ? vertPath : null))
            : null;

        if (resolvedFrag != null && File.Exists(resolvedFrag))
        {
            Shader loaded = Raylib.LoadShader(resolvedVert, resolvedFrag);
            if (loaded.id > 0)
            {
                _shaders[id] = loaded;
                return loaded;
            }
        }

        return default;
    }

    /// <summary>Attempts to resolve an active shader by identifier.</summary>
    public bool TryGetShader(string id, out Shader shader)
    {
        if (_isHeadless || !Raylib.IsWindowReady() || string.IsNullOrEmpty(id) ||
            id.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            shader = default;
            return false;
        }

        if (_shaders.TryGetValue(id, out shader) && shader.id > 0)
            return true;

        shader = LoadOrGet(id);
        return shader.id > 0;
    }

    /// <summary>Activates a shader by ID, reusing the current batch when already bound.</summary>
    public bool BeginShader(string id, out Shader shader)
    {
        if (!TryGetShader(id, out shader))
        {
            EndShader();
            return false;
        }

        if (_currentShaderGpuId == shader.id)
        {
            Rlgl.rlDrawRenderBatchActive();
            UploadGlobalsOncePerFrame(shader);
            return true;
        }

        if (_currentShaderGpuId != 0)
            Raylib.EndShaderMode();

        Raylib.BeginShaderMode(shader);
        _currentShaderGpuId = shader.id;
        ActiveShaderId = id;
        UploadGlobalsOncePerFrame(shader);
        return true;
    }

    /// <summary>Deactivates any currently bound GUI shader.</summary>
    public void EndShader()
    {
        if (_currentShaderGpuId != 0 && !_isHeadless && Raylib.IsWindowReady())
        {
            Raylib.EndShaderMode();
        }
        _currentShaderGpuId = 0;
        ActiveShaderId = null;
    }

    private void UploadGlobalsOncePerFrame(Shader shader)
    {
        if (_globalUploadFrame.TryGetValue(shader.id, out uint last) && last == _frameIndex)
            return;

        _globalUploadFrame[shader.id] = _frameIndex;
        SetFloat(shader, "u_Time", _elapsedTime);
        SetVec2(shader, "u_Resolution", _resolution);
    }

    /// <summary>Returns the cached GPU location of a shader uniform.</summary>
    public int GetLocation(Shader shader, string uniformName)
    {
        var key = (shader.id, uniformName);
        if (_uniformLocations.TryGetValue(key, out int loc))
            return loc;

        loc = Raylib.GetShaderLocation(shader, uniformName);
        _uniformLocations[key] = loc;
        return loc;
    }

    /// <summary>Uploads a float uniform value to the given shader.</summary>
    public unsafe void SetFloat(Shader shader, string name, float value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0) Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_FLOAT);
    }

    /// <summary>Uploads a vec2 uniform value to the given shader.</summary>
    public unsafe void SetVec2(Shader shader, string name, Vector2 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0) Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC2);
    }

    /// <summary>Uploads a vec3 uniform value to the given shader.</summary>
    public unsafe void SetVec3(Shader shader, string name, Vector3 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0) Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC3);
    }

    /// <summary>Uploads a vec4 uniform value to the given shader.</summary>
    public unsafe void SetVec4(Shader shader, string name, Vector4 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0) Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC4);
    }

    /// <summary>Unloads all compiled GUI shaders and clears uniform caches.</summary>
    public void Dispose()
    {
        EndShader();
        if (!_isHeadless && Raylib.IsWindowReady())
        {
            foreach (var kv in _shaders)
            {
                if (kv.Value.id > 0) Raylib.UnloadShader(kv.Value);
            }
        }
        _shaders.Clear();
        _uniformLocations.Clear();
        _globalUploadFrame.Clear();
    }
}
