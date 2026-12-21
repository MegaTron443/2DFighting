using System;
using System.Collections.Generic;
using System.Numerics;
using RaylibGui;

/// <summary>
/// Reusable paginated fighter roster grid widget built on RaylibGui.GuiContainer, GuiButton, and GuiSprite.
/// </summary>
public sealed class PaginatedRosterWidget : GuiContainer
{
    private readonly GuiContext _ctx;
    private readonly EngineServices _services;
    private readonly GuiContainer _grid;
    private readonly GuiLabel _emptyLabel;
    private readonly GuiButton _prevButton;
    private readonly GuiButton _nextButton;
    private readonly GuiLabel _pageLabel;
    private readonly Dictionary<string, GuiSprite> _thumbnails = new(StringComparer.OrdinalIgnoreCase);

    private string[] _fighters = Array.Empty<string>();
    private Action<string, GameGuiSession>? _onSelect;
    private int _currentPage;

    public int Columns { get; }
    public int Rows { get; }
    public int ItemsPerPage => Math.Max(1, Columns * Rows);
    public int CurrentPage => _currentPage;
    public int TotalPages => Math.Max(1, (int)MathF.Ceiling(_fighters.Length / (float)ItemsPerPage));
    public string? SelectedFighterId { get; set; }

    public Vector3 AccentColor
    {
        get => Style.AccentColor;
        set
        {
            Style.AccentColor = value;
            _prevButton.Style.AccentColor = value;
            _nextButton.Style.AccentColor = value;
            for (int i = 0; i < _grid.Children.Count; i++)
                _grid.Children[i].Style.AccentColor = value;
        }
    }

    public PaginatedRosterWidget(GuiContext ctx, EngineServices services, int columns, int rows)
        : base(GuiDisplay.Column, drawBackground: true)
    {
        _ctx = ctx;
        _services = services;
        Columns = Math.Max(1, columns);
        Rows = Math.Max(1, rows);

        Style.UseShaderPanel = true;
        Style.BackgroundColor = _ctx.Theme.PanelBg;
        Style.BorderColor = _ctx.Theme.Border;
        Style.Padding = GuiEdges.All(8f);
        Style.Gap = 6f;

        var bodyStack = _ctx.Factory.Stack().Height(GuiLength.Fill());
        _grid = _ctx.Factory.Grid(Columns, Rows, gap: 6f)
            .Size(GuiLength.Fill(), GuiLength.Fill());
        _emptyLabel = _ctx.Factory.Label("NO FIGHTERS MATCH FILTER")
            .Size(GuiLength.Fill(), GuiLength.Fill())
            .TextAlign(GuiTextAlign.Center)
            .TextColor(Raylib_cs.Color.LIGHTGRAY)
            .FontSize(GuiLength.Vh(2.2f))
            .Visible(false);
        _emptyLabel.MinFontSize = 14;
        bodyStack.AddRange(_grid, _emptyLabel);

        var navRow = _ctx.Factory.Row()
            .Height(GuiLength.Vh(4.2f))
            .MinSize(GuiLength.Auto, GuiLength.Px(28f))
            .Align(GuiAlign.Center)
            .Justify(GuiJustify.SpaceBetween);

        _prevButton = _ctx.Factory.Button("< PREV", _ => ChangePage(-1))
            .Size(GuiLength.Pct(24f), GuiLength.Fill())
            .MaxSize(GuiLength.Px(120f), GuiLength.Auto)
            .FontSize(GuiLength.Vh(1.85f));

        _pageLabel = _ctx.Factory.Label("PAGE 1 / 1")
            .TextAlign(GuiTextAlign.Center)
            .Width(GuiLength.Fill())
            .FontSize(GuiLength.Vh(2.0f));

        _nextButton = _ctx.Factory.Button("NEXT >", _ => ChangePage(1))
            .Size(GuiLength.Pct(24f), GuiLength.Fill())
            .MaxSize(GuiLength.Px(120f), GuiLength.Auto)
            .FontSize(GuiLength.Vh(1.85f));

        navRow.AddRange(_prevButton, _pageLabel, _nextButton);
        AddChild(bodyStack);
        AddChild(navRow);
    }

    public void TryLoadPanelSprite(string fileName)
    {
        string? path = _services.ModManager.ResolveFile("Assets", "UI", fileName);
        if (path != null)
            BackgroundSprite = _ctx.Factory.Sprite(path);
    }

    public void SetFighters(string[] fighters, Action<string, GameGuiSession> onSelect, string? selectedId = null)
    {
        _fighters = fighters ?? Array.Empty<string>();
        _onSelect = onSelect;
        if (selectedId != null)
            SelectedFighterId = selectedId;

        LoadMissingThumbnails(_fighters);
        _currentPage = Math.Clamp(_currentPage, 0, TotalPages - 1);
        RebuildPageButtons();
    }

    public void ReloadThumbnails()
    {
        _thumbnails.Clear();
        LoadMissingThumbnails(_fighters);
        RebuildPageButtons();
    }

    public void ChangePage(int delta)
    {
        int next = Math.Clamp(_currentPage + delta, 0, TotalPages - 1);
        if (next != _currentPage)
        {
            _currentPage = next;
            RebuildPageButtons();
        }
    }

    public void SetSelectedFighter(string? fighterId)
    {
        if (string.Equals(SelectedFighterId, fighterId, StringComparison.OrdinalIgnoreCase))
            return;

        SelectedFighterId = fighterId;
        SyncSelectionStates();
    }

    private void RebuildPageButtons()
    {
        _grid.ClearChildren(dispose: true);
        _pageLabel.Text = $"PAGE {_currentPage + 1} / {TotalPages}";
        _prevButton.IsVisible = _currentPage > 0;
        _nextButton.IsVisible = _currentPage < TotalPages - 1;

        if (_fighters.Length == 0)
        {
            _grid.IsVisible = false;
            _emptyLabel.IsVisible = true;
            return;
        }

        _grid.IsVisible = true;
        _emptyLabel.IsVisible = false;

        int start = _currentPage * ItemsPerPage;
        int end = Math.Min(_fighters.Length, start + ItemsPerPage);
        for (int i = start; i < end; i++)
        {
            string id = _fighters[i];
            string label = char.ToUpper(id[0]) + id[1..];
            GuiButton btn = _ctx.Factory.Button(label, ctx =>
            {
                SelectedFighterId = id;
                SyncSelectionStates();
                if (ctx.TryGetService(out GameGuiSession session))
                    _onSelect?.Invoke(id, session);
            })
            .FontSize(GuiLength.Vh(1.9f))
            .Accent(Style.AccentColor.X, Style.AccentColor.Y, Style.AccentColor.Z);

            btn.Tag = id;
            btn.Style.VerticalTextAlign = GuiVerticalAlign.Bottom;
            if (_thumbnails.TryGetValue(id, out GuiSprite? thumb))
                btn.Icon = thumb;

            _grid.Add(btn);
        }

        SyncSelectionStates();
    }

    private void SyncSelectionStates()
    {
        for (int i = 0; i < _grid.Children.Count; i++)
        {
            if (_grid.Children[i] is GuiButton btn && btn.Tag is string id)
                btn.IsSelected = string.Equals(id, SelectedFighterId, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void LoadMissingThumbnails(string[] fighters)
    {
        foreach (string fighter in fighters)
        {
            if (_thumbnails.ContainsKey(fighter)) continue;

            string? path = _services.ModManager.ResolveFile("Assets", "Characters", fighter, "Roaster.png")
                        ?? _services.ModManager.ResolveFile("Characters", "assets", fighter, "Roaster.png");
            if (path == null) continue;

            GuiSprite? sprite = _ctx.Factory.Sprite(path);
            if (sprite != null)
                _thumbnails[fighter] = sprite;
        }
    }

    public override void Dispose()
    {
        _thumbnails.Clear();
        base.Dispose();
    }
}
