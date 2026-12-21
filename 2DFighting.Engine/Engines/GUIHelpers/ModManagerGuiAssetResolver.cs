using System.Collections.Generic;
using RaylibGui;

/// <summary>
/// Adapts 2DFighting's ModManager (Base + Mods overlay) to RaylibGui's standalone IGuiAssetResolver.
/// </summary>
public sealed class ModManagerGuiAssetResolver : IGuiAssetResolver
{
    private readonly ModManager _modManager;

    public ModManagerGuiAssetResolver(ModManager modManager)
    {
        _modManager = modManager;
    }

    public string? ResolveFile(params string[] relativeSegments)
    {
        if (relativeSegments == null || relativeSegments.Length == 0)
            return null;

        return _modManager.ResolveFile(relativeSegments);
    }

    public IReadOnlyList<string> ResolveDirectories(params string[] relativeSegments)
    {
        if (relativeSegments == null || relativeSegments.Length == 0)
            return System.Array.Empty<string>();

        return _modManager.ResolveDirectories(relativeSegments);
    }
}
