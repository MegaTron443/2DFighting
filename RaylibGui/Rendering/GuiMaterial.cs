using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Declarative shader + uniform binding bag used by GUI panels, bars, and custom elements.
/// </summary>
public sealed class GuiMaterial
{
    public string ShaderId { get; set; } = "none";
    public BlendMode BlendMode { get; set; } = BlendMode.BLEND_ALPHA;

    public Dictionary<string, float> FloatUniforms { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Vector2> Vec2Uniforms { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Vector3> Vec3Uniforms { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Vector4> Vec4Uniforms { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool HasShader =>
        !string.IsNullOrEmpty(ShaderId) && !ShaderId.Equals("none", StringComparison.OrdinalIgnoreCase);

    /// <summary>Sets a float shader uniform.</summary>
    public GuiMaterial SetFloat(string name, float value)
    {
        FloatUniforms[name] = value;
        return this;
    }

    /// <summary>Sets a vec2 shader uniform from components.</summary>
    public GuiMaterial SetVec2(string name, float x, float y)
    {
        Vec2Uniforms[name] = new Vector2(x, y);
        return this;
    }

    /// <summary>Sets a vec2 shader uniform.</summary>
    public GuiMaterial SetVec2(string name, Vector2 value)
    {
        Vec2Uniforms[name] = value;
        return this;
    }

    /// <summary>Sets a vec3 shader uniform.</summary>
    public GuiMaterial SetVec3(string name, Vector3 value)
    {
        Vec3Uniforms[name] = value;
        return this;
    }

    /// <summary>Sets a vec4 shader uniform.</summary>
    public GuiMaterial SetVec4(string name, Vector4 value)
    {
        Vec4Uniforms[name] = value;
        return this;
    }

    /// <summary>Sets an RGB vec3 color uniform, auto-normalizing 0..255 inputs.</summary>
    public GuiMaterial SetColor(string name, float r, float g, float b)
    {
        Vec3Uniforms[name] = (r > 1f || g > 1f || b > 1f)
            ? new Vector3(r / 255f, g / 255f, b / 255f)
            : new Vector3(r, g, b);
        return this;
    }

    /// <summary>Sets an RGBA vec4 color uniform from a Raylib Color.</summary>
    public GuiMaterial SetColor(string name, Color color)
    {
        Vec4Uniforms[name] = new Vector4(color.r / 255f, color.g / 255f, color.b / 255f, color.a / 255f);
        return this;
    }

    /// <summary>Creates a deep copy of this material and its uniform dictionaries.</summary>
    public GuiMaterial Clone()
    {
        var copy = new GuiMaterial { ShaderId = ShaderId, BlendMode = BlendMode };
        foreach (var kv in FloatUniforms) copy.FloatUniforms[kv.Key] = kv.Value;
        foreach (var kv in Vec2Uniforms) copy.Vec2Uniforms[kv.Key] = kv.Value;
        foreach (var kv in Vec3Uniforms) copy.Vec3Uniforms[kv.Key] = kv.Value;
        foreach (var kv in Vec4Uniforms) copy.Vec4Uniforms[kv.Key] = kv.Value;
        return copy;
    }

    /// <summary>Binds blend mode, activates the shader, and uploads all stored uniforms.</summary>
    public bool Begin(GuiShaderPipeline shaders)
    {
        if (BlendMode != BlendMode.BLEND_ALPHA)
        {
            shaders.EndShader();
            Raylib.BeginBlendMode(BlendMode);
        }

        if (!HasShader || !shaders.BeginShader(ShaderId, out Shader shader))
        {
            shaders.EndShader();
            return false;
        }

        foreach (var kv in FloatUniforms) shaders.SetFloat(shader, kv.Key, kv.Value);
        foreach (var kv in Vec2Uniforms) shaders.SetVec2(shader, kv.Key, kv.Value);
        foreach (var kv in Vec3Uniforms) shaders.SetVec3(shader, kv.Key, kv.Value);
        foreach (var kv in Vec4Uniforms) shaders.SetVec4(shader, kv.Key, kv.Value);
        return true;
    }

    /// <summary>Ends shader and custom blend modes after drawing.</summary>
    public void End(GuiShaderPipeline shaders, bool shaderWasStarted, bool keepShaderBound = false)
    {
        if (shaderWasStarted && (!keepShaderBound || BlendMode != BlendMode.BLEND_ALPHA))
            shaders.EndShader();

        if (BlendMode != BlendMode.BLEND_ALPHA)
            Raylib.EndBlendMode();
    }
}
