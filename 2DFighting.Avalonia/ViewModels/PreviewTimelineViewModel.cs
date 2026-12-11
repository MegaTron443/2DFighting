using System;
using System.Collections.Generic;
using Avalonia.Threading;
using TwoDFighting.Avalonia.Services;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.ViewModels;

public enum GizmoMode
{
    Hitbox,
    PartOffset,
    Hurtbox
}

/// <summary>
/// Manages timeline playback, facing direction, gizmo mode toggles, and preview frame state evaluation.
/// </summary>
public sealed class PreviewTimelineViewModel : ObservableObject
{
    private readonly DispatcherTimer? _playbackTimer;
    private readonly Func<CharacterIr> _getIr;
    private readonly Func<SkillIr?> _getSkill;

    private int _currentFrame;
    private int _totalFrames = 14;
    private bool _isPlaying;
    private bool _facingRight = true;
    private GizmoMode _activeGizmoMode = GizmoMode.Hitbox;
    private PreviewFrameState _previewState = new();

    public IReadOnlyList<GizmoMode> GizmoModes { get; } = new[]
    {
        GizmoMode.Hitbox,
        GizmoMode.PartOffset,
        GizmoMode.Hurtbox
    };

    public int CurrentFrame
    {
        get => _currentFrame;
        set
        {
            int clamped = Math.Clamp(value, 0, Math.Max(0, TotalFrames));
            if (SetProperty(ref _currentFrame, clamped))
                Refresh();
        }
    }

    public int TotalFrames
    {
        get => _totalFrames;
        private set
        {
            if (SetProperty(ref _totalFrames, Math.Max(1, value)))
                OnPropertyChanged(nameof(FrameDisplay));
        }
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (SetProperty(ref _isPlaying, value))
            {
                if (_playbackTimer != null)
                {
                    if (_isPlaying) _playbackTimer.Start();
                    else _playbackTimer.Stop();
                }
                OnPropertyChanged(nameof(PlayPauseLabel));
            }
        }
    }

    public bool FacingRight
    {
        get => _facingRight;
        set
        {
            if (SetProperty(ref _facingRight, value))
            {
                Refresh();
                OnPropertyChanged(nameof(FacingLabel));
            }
        }
    }

    public GizmoMode ActiveGizmoMode
    {
        get => _activeGizmoMode;
        set
        {
            if (SetProperty(ref _activeGizmoMode, value))
            {
                OnPropertyChanged(nameof(IsHitboxMode));
                OnPropertyChanged(nameof(IsPartMode));
                OnPropertyChanged(nameof(IsHurtboxMode));
            }
        }
    }

    public bool IsHitboxMode
    {
        get => _activeGizmoMode == GizmoMode.Hitbox;
        set { if (value) ActiveGizmoMode = GizmoMode.Hitbox; }
    }

    public bool IsPartMode
    {
        get => _activeGizmoMode == GizmoMode.PartOffset;
        set { if (value) ActiveGizmoMode = GizmoMode.PartOffset; }
    }

    public bool IsHurtboxMode
    {
        get => _activeGizmoMode == GizmoMode.Hurtbox;
        set { if (value) ActiveGizmoMode = GizmoMode.Hurtbox; }
    }

    public PreviewFrameState PreviewState
    {
        get => _previewState;
        private set => SetProperty(ref _previewState, value);
    }

    public string FrameDisplay => $"Frame {CurrentFrame} / {TotalFrames}";
    public string PlayPauseLabel => IsPlaying ? "Pause" : "Play";
    public string FacingLabel => FacingRight ? "Facing: Right" : "Facing: Left";

    public RelayCommand TogglePlayCommand { get; }
    public RelayCommand StepBackCommand { get; }
    public RelayCommand StepForwardCommand { get; }
    public RelayCommand FlipFacingCommand { get; }

    public PreviewTimelineViewModel(
        Func<CharacterIr> getIr,
        Func<SkillIr?> getSkill,
        bool enablePlaybackTimer)
    {
        _getIr = getIr;
        _getSkill = getSkill;

        TogglePlayCommand = new RelayCommand(() => IsPlaying = !IsPlaying);
        StepBackCommand = new RelayCommand(() => CurrentFrame = Math.Max(0, CurrentFrame - 1));
        StepForwardCommand = new RelayCommand(() => CurrentFrame = Math.Min(TotalFrames, CurrentFrame + 1));
        FlipFacingCommand = new RelayCommand(() => FacingRight = !FacingRight);

        if (enablePlaybackTimer)
        {
            try
            {
                _playbackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 30.0) };
                _playbackTimer.Tick += (_, _) =>
                {
                    if (!IsPlaying) return;
                    CurrentFrame = CurrentFrame >= TotalFrames ? 0 : CurrentFrame + 1;
                };
            }
            catch
            {
                // Ignore timer creation outside UI Dispatcher when run headless
            }
        }
    }

    public void ResetFrame()
    {
        _currentFrame = 0;
        OnPropertyChanged(nameof(CurrentFrame));
        OnPropertyChanged(nameof(FrameDisplay));
    }

    public void Refresh()
    {
        SkillIr? skill = _getSkill();
        TotalFrames = skill != null ? Math.Max(1, skill.StartupFrames + skill.ActiveFrames + skill.RecoveryFrames) : 14;
        if (_currentFrame > _totalFrames)
        {
            _currentFrame = _totalFrames;
            OnPropertyChanged(nameof(CurrentFrame));
        }
        PreviewState = SkillPreviewEvaluator.Evaluate(_getIr(), skill, CurrentFrame, FacingRight);
        OnPropertyChanged(nameof(FrameDisplay));
    }
}
