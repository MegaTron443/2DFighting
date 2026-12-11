using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;

public class ShaderManager
{
    private readonly Dictionary<string, Shader> _shaders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(int shaderId, string uniform), int> _uniformLocations = new();
    private readonly Dictionary<uint, uint> _shaderGlobalUploadFrame = new();

    private string? _currentShaderId = null;
    private uint _currentShaderGpuId = 0;
    private uint _frameIndex = 0;
    private float _frameTime = 0f;
    private Vector2 _frameResolution;
    private Vector2 _frameCameraPos;
    private int _frameUniformUploadCount = 0;

    public string? CurrentShaderId => _currentShaderId;
    public int FrameUniformUploadCount => _frameUniformUploadCount;
    public bool IsSuspended { get; private set; }
    public int LoadedShaderCount => _shaders.Count;
    private readonly ModManager _modManager;
    private readonly CameraManager _cameraManager;

    public ShaderManager(ModManager modManager, CameraManager cameraManager)
    {
        _modManager = modManager;
        _cameraManager = cameraManager;
    }

    public void BeginFrame()
    {
        if (IsSuspended || PhysicsEngine.IsPresentationSuppressed)
            return;

        _frameIndex++;
        _frameTime = (float)Raylib.GetTime();
        _frameResolution = new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
        _frameCameraPos = _cameraManager.Target;
        _frameUniformUploadCount = 0;
    }

    public bool BeginShader(string shaderId, out Shader shader)
    {
        if (IsSuspended || PhysicsEngine.IsPresentationSuppressed)
        {
            shader = default;
            return false;
        }

        if (!TryGetShader(shaderId, out shader))
        {
            EndShader();
            return false;
        }

        if (_currentShaderGpuId == shader.id)
        {
            Rlgl.rlDrawRenderBatchActive();
            UploadGlobalUniformsOncePerFrame(shader);
            return true;
        }

        if (_currentShaderGpuId != 0)
        {
            Raylib.EndShaderMode();
        }

        Raylib.BeginShaderMode(shader);
        _currentShaderId = shaderId;
        _currentShaderGpuId = shader.id;
        UploadGlobalUniformsOncePerFrame(shader);
        return true;
    }

    public void EndShader()
    {
        if (_currentShaderGpuId != 0)
        {
            Raylib.EndShaderMode();
            _currentShaderId = null;
            _currentShaderGpuId = 0;
        }
    }

    public void UploadGlobalUniformsOncePerFrame(Shader shader)
    {
        if (_shaderGlobalUploadFrame.TryGetValue(shader.id, out uint lastFrame) && lastFrame == _frameIndex)
            return;

        _shaderGlobalUploadFrame[shader.id] = _frameIndex;
        SetFloat(shader, "u_Time", _frameTime);
        SetVec2(shader, "u_Resolution", _frameResolution);
        SetVec2(shader, "u_CameraPos", _frameCameraPos);
    }

    public void Initialize()
    {
        Dispose();
        if (IsSuspended || PhysicsEngine.IsHeadlessThread)
            return;
        RegisterBuiltInShaders();
    }

    public void SuspendForLogicOnlyMode()
    {
        IsSuspended = true;
        Dispose();
    }

    public void ResumeFromLogicOnlyMode()
    {
        if (!IsSuspended && _shaders.Count > 0)
            return;
        IsSuspended = false;
        Initialize();
    }

    public Shader LoadOrGet(string id, string? fragRelativePath = null, string? vertRelativePath = null)
    {
        if (IsSuspended || PhysicsEngine.IsPresentationSuppressed)
            return default;

        if (_shaders.TryGetValue(id, out Shader existing))
            return existing;

        string? fragPath = fragRelativePath != null
            ? (_modManager.ResolveFile(fragRelativePath) ?? (File.Exists(fragRelativePath) ? fragRelativePath : null))
            : (_modManager.ResolveFile("Assets", "Shaders", $"{id}.fs") ?? _modManager.ResolveFile("Shaders", $"{id}.fs"));

        string? vertPath = vertRelativePath != null
            ? (_modManager.ResolveFile(vertRelativePath) ?? (File.Exists(vertRelativePath) ? vertRelativePath : null))
            : null;

        if (fragPath != null && File.Exists(fragPath))
        {
            Shader loaded = Raylib.LoadShader(vertPath, fragPath);
            _shaders[id] = loaded;
            return loaded;
        }

        DiagnosticsLogger.LogSilentIssueOnce(
            $"missing_shader_{id}",
            $"Shader '{id}' not found on disk; returning default shader.",
            LogSeverity.Warning
        );

        return default;
    }

    public bool TryGetShader(string id, out Shader shader)
    {
        if (IsSuspended || PhysicsEngine.IsPresentationSuppressed)
        {
            shader = default;
            return false;
        }

        if (string.IsNullOrEmpty(id) || id.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            shader = default;
            return false;
        }

        if (_shaders.TryGetValue(id, out shader) && shader.id > 0)
            return true;

        shader = LoadOrGet(id);
        return shader.id > 0;
    }

    public int GetLocation(Shader shader, string uniformName)
    {
        var key = ((int)shader.id, uniformName);
        if (_uniformLocations.TryGetValue(key, out int loc))
            return loc;

        loc = Raylib.GetShaderLocation(shader, uniformName);
        _uniformLocations[key] = loc;
        return loc;
    }

    public unsafe void SetFloat(Shader shader, string name, float value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0)
        {
            Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_FLOAT);
            _frameUniformUploadCount++;
        }
    }

    public unsafe void SetVec2(Shader shader, string name, Vector2 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0)
        {
            Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC2);
            _frameUniformUploadCount++;
        }
    }

    public unsafe void SetVec3(Shader shader, string name, Vector3 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0)
        {
            Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC3);
            _frameUniformUploadCount++;
        }
    }

    public unsafe void SetVec4(Shader shader, string name, Vector4 value)
    {
        int loc = GetLocation(shader, name);
        if (loc >= 0)
        {
            Raylib.SetShaderValue(shader, loc, &value, ShaderUniformDataType.SHADER_UNIFORM_VEC4);
            _frameUniformUploadCount++;
        }
    }

    private void RegisterBuiltInShaders()
    {
        foreach (var (id, fallbackFragSource) in BuiltInShaders.FragmentSources)
        {
            string? overridePath = _modManager.ResolveFile("Assets", "Shaders", $"{id}.fs")
                                ?? _modManager.ResolveFile("Shaders", $"{id}.fs");

            if (overridePath != null && File.Exists(overridePath))
            {
                Shader custom = Raylib.LoadShader(null, overridePath);
                if (custom.id > 0)
                {
                    _shaders[id] = custom;
                    continue;
                }
            }

            _shaders[id] = Raylib.LoadShaderFromMemory(null, fallbackFragSource);
        }
    }

    public void Dispose()
    {
        EndShader();
        foreach (var kv in _shaders)
        {
            if (kv.Value.id > 0)
            {
                Raylib.UnloadShader(kv.Value);
            }
        }
        _shaders.Clear();
        _uniformLocations.Clear();
        _shaderGlobalUploadFrame.Clear();
    }
}
