using System;
using System.Collections.Generic;
using System.IO;
#if ENABLE_STEAMWORKS
using Steamworks;
#endif

public class SteamWorkshopManager
{
    private readonly HashSet<ulong> _subscribedIds = new();
    public IReadOnlyCollection<ulong> SubscribedIds => _subscribedIds;

    private readonly SteamWrapper _steamWrapper;
    private SteamManager SteamManager => _steamWrapper.SteamManager;
    private readonly EngineServices EngineServices;

#if ENABLE_STEAMWORKS
    private Callback<ItemInstalled_t>? _itemInstalledCallback;
    private Callback<DownloadItemResult_t>? _downloadItemResultCallback;
    private readonly HashSet<ulong> _activeDownloads = new();
#endif

    public SteamWorkshopManager(SteamWrapper steamWrapper, EngineServices engineServices)
    {
        _steamWrapper = steamWrapper;
        EngineServices = engineServices;
    }

    public void Initialize()
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || _itemInstalledCallback != null) return;

        _itemInstalledCallback = Callback<ItemInstalled_t>.Create(OnItemInstalled);
        _downloadItemResultCallback = Callback<DownloadItemResult_t>.Create(OnDownloadItemResult);
        RefreshSubscribedItems();
#endif
    }

    public void Shutdown()
    {
#if ENABLE_STEAMWORKS
        _itemInstalledCallback?.Dispose();
        _itemInstalledCallback = null;
        _downloadItemResultCallback?.Dispose();
        _downloadItemResultCallback = null;
        _activeDownloads.Clear();
#endif
        _subscribedIds.Clear();
    }

    public void RefreshSubscribedItems()
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized) return;

        _subscribedIds.Clear();
        uint count = SteamUGC.GetNumSubscribedItems();
        if (count == 0) return;

        var items = new PublishedFileId_t[count];
        uint fetched = SteamUGC.GetSubscribedItems(items, count);
        for (uint i = 0; i < fetched; i++)
        {
            ulong id = items[i].m_PublishedFileId;
            if (id == 0UL) continue;
            _subscribedIds.Add(id);
            TryEnsureInstalledItemRegistered(id);
        }
#endif
    }

    public bool IsItemInstalled(ulong publishedFileId)
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || publishedFileId == 0UL) return false;
        uint state = SteamUGC.GetItemState(new PublishedFileId_t(publishedFileId));
        return (state & (uint)EItemState.k_EItemStateInstalled) != 0;
#else
        _ = publishedFileId;
        return false;
#endif
    }

    public bool IsItemDownloading(ulong publishedFileId)
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || publishedFileId == 0UL) return false;
        uint state = SteamUGC.GetItemState(new PublishedFileId_t(publishedFileId));
        bool ugcDownloading = (state & ((uint)EItemState.k_EItemStateDownloading | (uint)EItemState.k_EItemStateDownloadPending)) != 0;
        return ugcDownloading || _activeDownloads.Contains(publishedFileId);
#else
        _ = publishedFileId;
        return false;
#endif
    }

    public bool TryEnsureInstalledItemRegistered(ulong publishedFileId)
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || publishedFileId == 0UL) return false;

        var fileId = new PublishedFileId_t(publishedFileId);
        uint state = SteamUGC.GetItemState(fileId);
        if ((state & (uint)EItemState.k_EItemStateInstalled) == 0)
            return false;

        if (SteamUGC.GetItemInstallInfo(fileId, out _, out string folder, 2048, out _) &&
            !string.IsNullOrWhiteSpace(folder) &&
            Directory.Exists(folder))
        {
            return EngineServices.ModManager.RegisterWorkshopDirectory(publishedFileId, folder);
        }

        return false;
#else
        _ = publishedFileId;
        return false;
#endif
    }

    public bool DownloadWorkshopItem(ulong publishedFileId, bool subscribe)
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || publishedFileId == 0UL) return false;

        var fileId = new PublishedFileId_t(publishedFileId);
        if (subscribe)
        {
            SteamUGC.SubscribeItem(fileId);
            _subscribedIds.Add(publishedFileId);
        }

        bool started = SteamUGC.DownloadItem(fileId, bHighPriority: true);
        if (started)
        {
            _activeDownloads.Add(publishedFileId);
        }
        return started;
#else
        _ = publishedFileId;
        _ = subscribe;
        return false;
#endif
    }

    public float GetDownloadProgress(ulong publishedFileId)
    {
#if ENABLE_STEAMWORKS
        if (!SteamManager.IsInitialized || publishedFileId == 0UL) return 0f;

        var fileId = new PublishedFileId_t(publishedFileId);
        if (SteamUGC.GetItemDownloadInfo(fileId, out ulong downloaded, out ulong total) && total > 0UL)
        {
            return Math.Clamp((float)((double)downloaded / total), 0f, 1f);
        }

        if (IsItemInstalled(publishedFileId) && !IsItemDownloading(publishedFileId))
            return 1f;

        return 0f;
#else
        _ = publishedFileId;
        return 0f;
#endif
    }

#if ENABLE_STEAMWORKS
    private void OnItemInstalled(ItemInstalled_t callback)
    {
        if (callback.m_unAppID != SteamUtils.GetAppID()) return;

        ulong id = callback.m_nPublishedFileId.m_PublishedFileId;
        _activeDownloads.Remove(id);
        bool registered = TryEnsureInstalledItemRegistered(id);
        Console.WriteLine($"[SteamWorkshopManager] Item installed: {id} (registered={registered})");
        _steamWrapper.LobbyManager.OnWorkshopItemReady(id, succeeded: registered);
    }

    private void OnDownloadItemResult(DownloadItemResult_t callback)
    {
        if (callback.m_unAppID != SteamUtils.GetAppID()) return;

        ulong id = callback.m_nPublishedFileId.m_PublishedFileId;
        _activeDownloads.Remove(id);

        if (callback.m_eResult == EResult.k_EResultOK)
        {
            bool registered = TryEnsureInstalledItemRegistered(id);
            Console.WriteLine($"[SteamWorkshopManager] Item downloaded: {id} (registered={registered})");
            _steamWrapper.LobbyManager.OnWorkshopItemReady(id, succeeded: registered);
        }
        else
        {
            Console.WriteLine($"[SteamWorkshopManager] Download failed for item {id}: {callback.m_eResult}");
            _steamWrapper.LobbyManager.OnWorkshopItemReady(id, succeeded: false);
        }
    }
#endif
}
