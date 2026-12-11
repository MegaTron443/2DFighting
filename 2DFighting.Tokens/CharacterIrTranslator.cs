using System;
using System.Security.Cryptography;
using System.Text;

namespace TwoDFighting.Tokens;

/// <summary>
/// High-level facade for deterministic Bidirectional Character IR translation:
/// Lua &lt;-&gt; Tokens (CharacterIr / ActionBlock) &lt;-&gt; AvaloniaXML.
/// </summary>
public sealed class CharacterIrTranslator
{
    private readonly LuaToIrParser _luaParser = new();
    private readonly IrToLuaEmitter _luaEmitter = new();
    private readonly IrToAvaloniaXmlSerializer _axmlSerializer = new();
    private readonly AvaloniaXmlToIrDeserializer _axmlDeserializer = new();

    public CharacterIr LuaToIr(string luaSource) => _luaParser.Parse(luaSource);

    public string IrToLua(CharacterIr ir) => _luaEmitter.Emit(ir);

    public string IrToAvaloniaXml(CharacterIr ir) => _axmlSerializer.Serialize(ir);

    public CharacterIr AvaloniaXmlToIr(string axml) => _axmlDeserializer.Deserialize(axml);

    public string LuaToAvaloniaXml(string luaSource) => IrToAvaloniaXml(LuaToIr(luaSource));

    public string AvaloniaXmlToLua(string axml) => IrToLua(AvaloniaXmlToIr(axml));

    /// <summary>
    /// Computes a deterministic SHA-256 hex digest over both canonical AvaloniaXML and canonical Lua.
    /// Identical Token graphs produce identical hashes regardless of dictionary insertion order.
    /// </summary>
    public string ComputeCanonicalHash(CharacterIr ir)
    {
        ArgumentNullException.ThrowIfNull(ir);
        string combined = IrToAvaloniaXml(ir) + "\n---\n" + IrToLua(ir);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hash);
    }
}
