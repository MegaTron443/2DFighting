using System;
using System.Collections.Generic;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Draggable modal Season 1 Leaderboard window featuring GuiRadioGroup tabs, GuiInputBox filter,
/// paginated character pills, sortable headers, and GuiScrollArea row list.
/// </summary>
public sealed class LeaderboardOverlay : GuiScreen
{
    private const int MaxDisplayedRows = 50;
    private const int FightersPerPillPage = 8;

    private readonly GuiContext _ctx;
    private readonly EngineServices _services;
    private readonly GuiRadioGroup _filterTabs;
    private readonly GuiInputBox _searchBox;
    private readonly GuiContainer _pillRow;
    private readonly GuiScrollArea _rowList;
    private readonly GuiLabel _footerLabel;

    private readonly GuiButton _ratingHeaderBtn;
    private readonly GuiButton _wlHeaderBtn;
    private readonly GuiButton _comboHeaderBtn;
    private readonly GuiButton _divHeaderBtn;

    private ModFilterMode _selectedFilter = ModFilterMode.VanillaAndMods;
    private string _selectedCharacterId = "ALL";
    private LeaderboardSortMode _sortMode = LeaderboardSortMode.Rating;
    private string _searchQuery = "";
    private int _pillPage;

    private int _cachedDbVersion = -1;
    private int _cachedCatalogVersion = -1;
    private bool _dirty = true;

    public bool IsOpen => IsVisible;

    public LeaderboardOverlay(GuiContext ctx, EngineServices services)
        : base(GUIEngine.LeaderboardScreenId, zIndex: 80)
    {
        _ctx = ctx;
        _services = services;
        IsModal = true;
        BlocksInputBehind = true;
        DrawModalBackdrop = true;
        IsVisible = false;
        CanFocus = true;
        BringToFrontOnClick = true;

        AsWindow(GuiLength.Vw(80f), GuiLength.Vh(80f), GuiAnchor.Center);
        UseShaderFocus = true;
        Root.Style.Display = GuiDisplay.Column;
        Root.Style.DrawBackground = true;
        Root.Style.UseShaderPanel = true;
        Root.Style.BackgroundColor = new Color(16, 21, 34, 248);
        Root.Style.BorderColor = new Color(255, 204, 64, 235);
        Root.Style.AccentColor = new System.Numerics.Vector3(1.0f, 0.80f, 0.25f);
        Root.Style.BorderThickness = 2.2f;
        Root.Style.Padding = GuiEdges.All(2f);
        Root.Style.Overflow = GuiOverflow.Clip;

        var header = ctx.Factory.DraggableHeader("SEASON 1 LEADERBOARDS", _ => Close());
        header.Subtitle = "ESC TO CLOSE";

        var body = ctx.Factory.Column()
            .Height(GuiLength.Fill())
            .Padding(14f)
            .Gap(8f);

        var controlsRow = ctx.Factory.Row().Gap(10f).Height(GuiLength.Vh(4.8f)).MinSize(GuiLength.Auto, GuiLength.Px(36f)).Align(GuiAlign.Center);
        _filterTabs = ctx.Factory.RadioGroup(
            new[] { "VANILLA ONLY", "VANILLA + MODS", "MODS ONLY" },
            selectedIndex: 1,
            style: GuiRadioStyle.TabButton,
            layout: GuiDisplay.Row,
            onChanged: (_, idx, _) =>
            {
                _selectedFilter = idx switch { 0 => ModFilterMode.VanillaOnly, 2 => ModFilterMode.ModsOnly, _ => ModFilterMode.VanillaAndMods };
                _pillPage = 0;
                _dirty = true;
            })
            .Size(GuiLength.Pct(62f), GuiLength.Fill());
        _filterTabs.Style.FontSize = GuiLength.Vh(1.75f);

        _searchBox = ctx.Factory.InputBox("Filter player or fighter...", "", (_, txt) =>
        {
            _searchQuery = txt ?? "";
            _dirty = true;
        }).Size(GuiLength.Fill(), GuiLength.Fill()).FontSize(GuiLength.Vh(1.85f));
        controlsRow.AddRange(_filterTabs, _searchBox);

        _pillRow = ctx.Factory.Row().Gap(5f).Height(GuiLength.Vh(4.2f)).MinSize(GuiLength.Auto, GuiLength.Px(32f)).Align(GuiAlign.Center);

        var headerRow = ctx.Factory.Row()
            .Height(GuiLength.Vh(4.2f))
            .MinSize(GuiLength.Auto, GuiLength.Px(32f))
            .ShaderPanel(false)
            .Bg(new Color(26, 35, 54, 240))
            .Border(new Color(95, 130, 185, 165), 1f)
            .Padding(2f, 8f)
            .Gap(4f)
            .Align(GuiAlign.Center);

        headerRow.AddChild(HeaderLabel(ctx, "RANK", 8f));
        headerRow.AddChild(HeaderLabel(ctx, "PLAYER (STEAM ID)", 28f));
        headerRow.AddChild(HeaderLabel(ctx, "FIGHTER", 16f));
        _ratingHeaderBtn = SortButton(ctx, "RATING v", 12f, LeaderboardSortMode.Rating);
        _wlHeaderBtn = SortButton(ctx, "W / L", 12f, LeaderboardSortMode.WinRate);
        _comboHeaderBtn = SortButton(ctx, "MAX COMBO", 12f, LeaderboardSortMode.MaxCombo);
        _divHeaderBtn = SortButton(ctx, "DIVERSITY", 12f, LeaderboardSortMode.Diversity);
        headerRow.AddRange(_ratingHeaderBtn, _wlHeaderBtn, _comboHeaderBtn, _divHeaderBtn);

        _rowList = ctx.Factory.ScrollArea().Height(GuiLength.Fill()).Padding(4f).Gap(3f);

        var footer = ctx.Factory.Row().Height(GuiLength.Vh(4.8f)).MinSize(GuiLength.Auto, GuiLength.Px(36f)).Align(GuiAlign.Center).Justify(GuiJustify.SpaceBetween);
        _footerLabel = ctx.Factory.Label("").TextColor(Color.LIGHTGRAY).FontSize(GuiLength.Vh(1.75f)).Width(GuiLength.Fill());
        var closeBtn = ctx.Factory.Button("CLOSE", _ => Close()).Size(GuiLength.Px(116f), GuiLength.Fill()).Accent(1f, 0.80f, 0.25f);
        footer.AddRange(_footerLabel, closeBtn);

        body.AddRange(controlsRow, _pillRow, headerRow, _rowList, footer);
        AddRange(header, body);
    }

    private static GuiLabel HeaderLabel(GuiContext ctx, string text, float weight) =>
        ctx.Factory.Label(text).Width(GuiLength.Fill(weight)).TextColor(new Color(255, 214, 110, 240)).FontSize(GuiLength.Vh(1.7f)).TextAlign(GuiTextAlign.Left);

    private GuiButton SortButton(GuiContext ctx, string text, float weight, LeaderboardSortMode mode) =>
        ctx.Factory.Button(text, _ =>
        {
            if (_sortMode == mode) return;
            _sortMode = mode;
            _dirty = true;
            UpdateSortHeaders();
        })
        .Size(GuiLength.Fill(weight), GuiLength.Fill())
        .FontSize(GuiLength.Vh(1.65f))
        .ShaderPanel(true);

    public void Open(ModFilterMode activeFilter)
    {
        _selectedFilter = activeFilter;
        _filterTabs.Select(activeFilter switch { ModFilterMode.VanillaOnly => 0, ModFilterMode.ModsOnly => 2, _ => 1 }, null, false);
        _pillPage = 0;
        _rowList.ScrollToTop();
        _dirty = true;
        _ctx.Screens.SetVisible(this, true, _ctx, focus: true);
    }

    public void Close() => _ctx.Screens.SetVisible(this, false, _ctx, focus: false);

    public void Toggle(ModFilterMode activeFilter)
    {
        if (IsVisible) Close();
        else Open(activeFilter);
    }

    public void SelectFilter(ModFilterMode filter)
    {
        _selectedFilter = filter;
        _filterTabs.Select(filter switch { ModFilterMode.VanillaOnly => 0, ModFilterMode.ModsOnly => 2, _ => 1 }, null, false);
        _pillPage = 0;
        _dirty = true;
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_ESCAPE) && ctx.Input.FocusedElement != _searchBox)
        {
            ctx.Input.ConsumeKeyboard();
            Close();
            return;
        }

        if (_dirty || _cachedDbVersion != _services.LeaderboardDatabase.Version || _cachedCatalogVersion != _services.ModManager.CatalogVersion)
            RebuildContent();

        base.OnUpdate(ctx);
    }

    private void UpdateSortHeaders()
    {
        _ratingHeaderBtn.Text = _sortMode == LeaderboardSortMode.Rating ? "RATING v" : "RATING";
        _wlHeaderBtn.Text = _sortMode == LeaderboardSortMode.WinRate ? "W / L v" : "W / L";
        _comboHeaderBtn.Text = _sortMode == LeaderboardSortMode.MaxCombo ? "MAX COMBO v" : "MAX COMBO";
        _divHeaderBtn.Text = _sortMode == LeaderboardSortMode.Diversity ? "DIVERSITY v" : "DIVERSITY";
        _ratingHeaderBtn.IsSelected = _sortMode == LeaderboardSortMode.Rating;
        _wlHeaderBtn.IsSelected = _sortMode == LeaderboardSortMode.WinRate;
        _comboHeaderBtn.IsSelected = _sortMode == LeaderboardSortMode.MaxCombo;
        _divHeaderBtn.IsSelected = _sortMode == LeaderboardSortMode.Diversity;
    }

    private void RebuildContent()
    {
        _dirty = false;
        _cachedDbVersion = _services.LeaderboardDatabase.Version;
        _cachedCatalogVersion = _services.ModManager.CatalogVersion;
        UpdateSortHeaders();
        RebuildPills();
        RebuildRows();
    }

    private void RebuildPills()
    {
        _pillRow.ClearChildren(dispose: true);
        var chars = new List<string>();
        foreach (string c in _services.ModManager.GetFilteredFighters(_selectedFilter))
            if (!string.IsNullOrWhiteSpace(c) && !chars.Exists(x => string.Equals(x, c, StringComparison.OrdinalIgnoreCase))) chars.Add(c);
        foreach (string c in _services.LeaderboardDatabase.GetDistinctCharacterIds(_selectedFilter))
            if (!string.IsNullOrWhiteSpace(c) && !chars.Exists(x => string.Equals(x, c, StringComparison.OrdinalIgnoreCase))) chars.Add(c);

        if (!string.Equals(_selectedCharacterId, "ALL", StringComparison.OrdinalIgnoreCase) &&
            !chars.Exists(x => string.Equals(x, _selectedCharacterId, StringComparison.OrdinalIgnoreCase)))
            _selectedCharacterId = "ALL";

        bool paginate = chars.Count > FightersPerPillPage + 1;
        int maxPage = paginate ? Math.Max(0, (chars.Count - 1) / FightersPerPillPage) : 0;
        _pillPage = Math.Clamp(_pillPage, 0, maxPage);
        int start = paginate ? _pillPage * FightersPerPillPage : 0;
        int count = paginate ? Math.Min(FightersPerPillPage, chars.Count - start) : chars.Count;

        var allBtn = _ctx.Factory.Button("ALL", _ => { _selectedCharacterId = "ALL"; _dirty = true; })
            .Size(GuiLength.Fill(1.3f), GuiLength.Fill()).FontSize(GuiLength.Vh(1.6f)).Accent(1f, 0.80f, 0.25f);
        allBtn.IsSelected = string.Equals(_selectedCharacterId, "ALL", StringComparison.OrdinalIgnoreCase);
        _pillRow.AddChild(allBtn);

        for (int i = 0; i < count; i++)
        {
            string id = chars[start + i];
            var btn = _ctx.Factory.Button(id.ToUpperInvariant(), _ => { _selectedCharacterId = id; _dirty = true; })
                .Size(GuiLength.Fill(), GuiLength.Fill()).FontSize(GuiLength.Vh(1.55f));
            btn.IsSelected = string.Equals(_selectedCharacterId, id, StringComparison.OrdinalIgnoreCase);
            _pillRow.AddChild(btn);
        }

        if (paginate)
        {
            _pillRow.AddChild(_ctx.Factory.Button("<", _ => { _pillPage = _pillPage > 0 ? _pillPage - 1 : maxPage; _dirty = true; }).Size(GuiLength.Px(28f), GuiLength.Fill()));
            _pillRow.AddChild(_ctx.Factory.Button(">", _ => { _pillPage = _pillPage < maxPage ? _pillPage + 1 : 0; _dirty = true; }).Size(GuiLength.Px(28f), GuiLength.Fill()));
        }
    }

    private void RebuildRows()
    {
        _rowList.ClearChildren(dispose: true);
        List<LeaderboardEntry> entries = _services.LeaderboardDatabase.GetTopEntries(_selectedFilter, _selectedCharacterId, _sortMode, MaxDisplayedRows);
        string query = _searchQuery.Trim();

        int shown = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            LeaderboardEntry e = entries[i];
            string persona = string.IsNullOrWhiteSpace(e.PersonaName) ? "Player" : e.PersonaName.Trim();
            string fighter = string.IsNullOrWhiteSpace(e.CharacterId) ? "UNKNOWN" : e.CharacterId.ToUpperInvariant();
            if (query.Length > 0 && !persona.Contains(query, StringComparison.OrdinalIgnoreCase) && !fighter.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;

            int rank = i + 1;
            Color rankCol = rank switch { 1 => Color.GOLD, 2 => new Color(215, 224, 240, 255), 3 => new Color(215, 145, 95, 255), _ => Color.LIGHTGRAY };
            string playerLabel = e.SteamId != 0 ? $"{persona} ({e.SteamId})" : $"{persona} (LOCAL)";
            int divPct = (int)MathF.Round(Math.Clamp(e.SkillDiversityScore, 0f, 1f) * 100f);

            var row = _ctx.Factory.Row()
                .Height(GuiLength.Vh(4.0f))
                .MinSize(GuiLength.Auto, GuiLength.Px(30f))
                .Padding(0f, 8f)
                .Gap(4f)
                .Align(GuiAlign.Center)
                .ShaderPanel(false)
                .Bg(shown % 2 == 0 ? new Color(20, 27, 43, 215) : new Color(15, 21, 35, 215));

            row.AddRange(
                Cell(_ctx, $"#{rank}", 8f, rankCol),
                Cell(_ctx, playerLabel, 28f, e.SteamId != 0 ? Color.RAYWHITE : new Color(220, 232, 248, 255)),
                Cell(_ctx, fighter, 16f, Color.SKYBLUE),
                Cell(_ctx, $"{e.Rating}", 12f, Color.GOLD),
                Cell(_ctx, $"{e.Wins}W - {e.Losses}L", 12f, Color.RAYWHITE),
                Cell(_ctx, $"{e.BestCombo} HITS", 12f, new Color(255, 165, 95, 255)),
                Cell(_ctx, $"{divPct}%", 12f, new Color(120, 240, 175, 255)));
            _rowList.AddChild(row);
            shown++;
        }

        if (shown == 0)
        {
            _rowList.AddChild(_ctx.Factory.Label("No recorded matches match this filter yet.")
                .Height(GuiLength.Px(60f)).TextAlign(GuiTextAlign.Center).TextColor(Color.LIGHTGRAY).FontSize(GuiLength.Vh(1.8f)));
        }

        int recentCount = _services.LeaderboardDatabase.GetRecentMatches(2000).Count;
        string filterTxt = _selectedFilter switch { ModFilterMode.VanillaOnly => "VANILLA ONLY", ModFilterMode.ModsOnly => "MODS ONLY", _ => "VANILLA + MODS" };
        _footerLabel.Text = $"{shown} RANKED ENTRIES ({filterTxt} | {_selectedCharacterId.ToUpperInvariant()})  |  {recentCount} MATCH TELEMETRY LOGS";
    }

    private static GuiLabel Cell(GuiContext ctx, string text, float weight, Color col) =>
        ctx.Factory.Label(text).Width(GuiLength.Fill(weight)).TextColor(col).FontSize(GuiLength.Vh(1.85f)).TextAlign(GuiTextAlign.Left);
}
