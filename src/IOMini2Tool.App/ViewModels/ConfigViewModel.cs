using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IOMini2Tool.Models;
using IOMini2Tool.Services;

namespace IOMini2Tool.ViewModels;

/// <summary>
/// ViewModel for Config page - handles device configuration with auto-save
/// </summary>
public partial class ConfigViewModel : ViewModelBase, IDisposable
{
    private const int HaltechKeypadMode = 9;
    private const int BlinkKeypadMode = 10;
    private const int HaltechKeypadBMode = 11;
    private const int HaltechKeypadA8Mode = 12;
    private const int DefaultBlinkNodeId = 0x15;
    private readonly DeviceCommunicationService _communication;
    private readonly bool _supportsHaltechKeypadB;
    private readonly bool _supportsHaltechKeypad3x5A;
    private bool _isLoading = false; // Prevent auto-save during config load
    private int? _confirmedCanMode;
    private bool _supportsKeypad;
    private int _deviceCanSpeed = 1000;
    private bool _receivesCanSpeed;
    private bool _receivesBlinkSettings;
    private (int? NodeId, int? Brightness, int? StartupBrightness) _deviceBlink;
    private bool _blinkNodeEdited;
    private bool _blinkBrightnessEdited;
    private bool _blinkStartupBrightnessEdited;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditCanMode))]
    [NotifyCanExecuteChangedFor(nameof(ApplyKeypadCommand))]
    private bool _isConnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditCanMode))]
    [NotifyCanExecuteChangedFor(nameof(ApplyKeypadCommand))]
    private bool _isConfigBusy;

    [ObservableProperty]
    private string _canSafeState = "N/A";

    [ObservableProperty]
    private string _canSafeStateColor = "#000000";

    [ObservableProperty]
    private ObservableCollection<InputPullupItem> _inputPullups = new();

    [ObservableProperty]
    private ObservableCollection<InputPullupItem> _analogPullups = new();

    [ObservableProperty]
    private bool _hasAnalogPullups;

    [ObservableProperty]
    private ObservableCollection<OutputConfigItem> _outputConfigs = new();

    [ObservableProperty]
    private int _debounceMs = 20;

    [ObservableProperty]
    private bool _canSpeed1000 = true;

    [ObservableProperty]
    private bool _canSpeed500;

    [ObservableProperty]
    private bool _canSpeed250;

    [ObservableProperty]
    private bool _canSpeed125;

    [ObservableProperty]
    private string _canTxBaseId = "700";

    [ObservableProperty]
    private string _canRxBaseId = "640";

    [ObservableProperty]
    private int _canTxRate = 10;

    [ObservableProperty]
    private int _canRxTimeout = 2000;

    [ObservableProperty]
    private ObservableCollection<CanModeItem> _canModes = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowKeypadSettings), nameof(ShowBlinkStyle), nameof(ShowHaltechProfile), nameof(ShowGenericCanFields))]
    [NotifyCanExecuteChangedFor(nameof(ApplyKeypadCommand))]
    private int _selectedCanModeIndex = -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BlinkCanIds))]
    private int _keypadStyle;

    [ObservableProperty]
    private bool _hasBlinkNodeId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BlinkCanIds))]
    private string _blinkNodeIdText = DefaultBlinkNodeId.ToString(CultureInfo.InvariantCulture);

    [ObservableProperty]
    private bool _hasBlinkBrightness;

    [ObservableProperty]
    private string _blinkBrightnessText = string.Empty;

    [ObservableProperty]
    private string _blinkStartupBrightnessText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowHaltechProfile))]
    private bool _hasHaltechProfile;

    [ObservableProperty]
    private int _haltechProfile;

    [ObservableProperty]
    private bool _hasKeypadLighting;

    [ObservableProperty]
    private int _keypadLighting;

    [ObservableProperty]
    private bool _hasKeypadTrigger;

    [ObservableProperty]
    private string _keypadStatus = string.Empty;

    public bool CanEditCanMode => IsConnected && !IsConfigBusy;
    public bool ShowGenericCanFields => SelectedCanModeIndex is not (HaltechKeypadMode or BlinkKeypadMode or HaltechKeypadBMode or HaltechKeypadA8Mode);
    public bool ShowKeypadSettings => _supportsKeypad && !ShowGenericCanFields && SelectedCanModeIndex == _confirmedCanMode;
    public bool ShowBlinkStyle => ShowKeypadSettings && _confirmedCanMode == BlinkKeypadMode;
    public bool ShowHaltechProfile => HasHaltechProfile && ShowKeypadSettings && _confirmedCanMode == HaltechKeypadMode;
    public string BlinkCanIds
    {
        get
        {
            if (!TryGetBlinkNodeId(out int nodeId)) return BlinkNodeIdError;
            int buttons = 0x180 + nodeId;
            int heartbeat = 0x700 + nodeId;
            string buttonIds = KeypadStyle == 1
                ? $"Buttons: 0x{buttons:X3}, 0x{buttons + 0x20:X3}, 0x{buttons + 0x40:X3}"
                : $"PCLink button CAN ID: {buttons} (0x{buttons:X3})";
            return $"ID preview: {buttonIds} · Heartbeat: {heartbeat} (0x{heartbeat:X3})";
        }
    }

    public string BlinkDeviceValues => $"On device: node {_deviceBlink.NodeId ?? DefaultBlinkNodeId}"
        + (HasBlinkBrightness ? $" · Brightness {_deviceBlink.Brightness}, startup {_deviceBlink.StartupBrightness}" : string.Empty);

    private string BlinkNodeIdError => KeypadStyle == 1
        ? "Enter a CANLite node ID from 0 to 31 (decimal)."
        : "Enter a CANopen node ID from 1 to 127 (decimal).";

    private static bool IsValidBlinkNodeId(int nodeId, int style) => style == 1
        ? nodeId is >= 0 and <= 31 : nodeId is >= 1 and <= 127;

    private static int? ParseBlinkValue(string text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : null;

    private bool TryGetBlinkNodeId(out int nodeId)
    {
        nodeId = ParseBlinkValue(BlinkNodeIdText) ?? -1;
        return IsValidBlinkNodeId(nodeId, KeypadStyle);
    }

    private static string FormatBlinkValue(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    partial void OnBlinkNodeIdTextChanged(string value) =>
        _blinkNodeEdited = ParseBlinkValue(value) != (_deviceBlink.NodeId ?? DefaultBlinkNodeId);

    partial void OnBlinkBrightnessTextChanged(string value) =>
        _blinkBrightnessEdited = ParseBlinkValue(value) != _deviceBlink.Brightness;

    partial void OnBlinkStartupBrightnessTextChanged(string value) =>
        _blinkStartupBrightnessEdited = ParseBlinkValue(value) != _deviceBlink.StartupBrightness;

    public string KeypadPinNote => $"Local inputs: DI1–{InputPullups.Count} = 1–{InputPullups.Count}; "
        + $"AV1–{InputPullups.Count} = {InputPullups.Count + 1}–{KeypadKeys.Length - 1}.";
    public string[] KeypadKeys { get; }
    public ObservableCollection<KeypadRouteItem> KeypadRoutes { get; } = new();

    public ConfigViewModel(DeviceCommunicationService communication)
    {
        _communication = communication;
        _isConnected = _communication.IsConnected;

        // Size config rows to the connected device's actual channel counts (Mini2: 8/8, DTM2: 4/4)
        var info = _communication.ConnectedDeviceInfo;
        _supportsHaltechKeypadB = info?.Capabilities.Contains("haltechKeypadB") == true;
        _supportsHaltechKeypad3x5A = info?.Capabilities.Contains("haltechKeypad3x5A") == true;
        int digitalInCount = info?.DigitalIn > 0 ? info.DigitalIn : 8;
        int digitalOutCount = info?.DigitalOut > 0 ? info.DigitalOut : 8;
        // DTM2's additional analog readings are from the same DI pins, not extra buttons.
        KeypadKeys = new string[1 + 2 * digitalInCount];
        KeypadKeys[0] = "Unassigned";
        for (int i = 1; i <= digitalInCount; i++)
        {
            KeypadKeys[i] = $"DI{i}";
            KeypadKeys[digitalInCount + i] = $"AV{i}";
        }

        // Initialize input pullups
        for (int i = 0; i < digitalInCount; i++)
        {
            InputPullups.Add(new InputPullupItem { Channel = i + 1, Label = $"DI{i + 1} - [ ]", IsEnabled = false });
        }

        // Initialize analog input (AV1-4) external 1k pullups - DTM2 only. Gated on
        // OutputVoltageChannels (a DTM2-only hardware capability) rather than hardcoding 4,
        // so older DTM2 firmware that predates this field just hides the section.
        int analogPullupCount = (info?.OutputVoltageChannels ?? 0) > 0 ? 4 : 0;
        HasAnalogPullups = analogPullupCount > 0;
        for (int i = 0; i < analogPullupCount; i++)
        {
            AnalogPullups.Add(new InputPullupItem { Channel = i + 1, Label = $"AV{i + 1} - [ ]", IsEnabled = false });
        }

        // Initialize output configs
        for (int i = 0; i < digitalOutCount; i++)
        {
            OutputConfigs.Add(new OutputConfigItem 
            { 
                Channel = i + 1, 
                Label = $"DPO{i + 1}",
                SafeHigh = false,
                ActiveHigh = true,
                SerialOverride = false,
                FreqOverride = false,
                SafeOverride = false,
                ActiveOverride = false,
                Frequency = 300,
                Duty = 0
            });
        }

        // Initialize CAN modes (0-15)
        var canModeNames = new[]
        {
            "PT_Default1",
            "Haltech IO12A",
            "Haltech IO12B",
            "Haltech IO12A&B",
            "Haltech IO16A",
            "Haltech IO16B",
            "ECU Master CANSWB v3",
            "Motec E888",
            "Emtron",
            "reserved",
            "reserved",
            "reserved",
            "reserved",
            "reserved",
            "reserved",
            "reserved"
        };

        for (int i = 0; i < canModeNames.Length; i++)
        {
            if (i is not (HaltechKeypadMode or BlinkKeypadMode or HaltechKeypadBMode or HaltechKeypadA8Mode))
                CanModes.Add(new CanModeItem { Index = i, Name = $"{i} - {canModeNames[i]}" });
        }

        // Load config if connected - defer to avoid blocking
        if (_isConnected)
        {
            _ = LoadInitialConfigAsync();
            _ = SubscribeSafeAsync();
        }

        // Live DPO state (ACTIVE/INACTIVE, duty/freq, CAN safe-state) so the user can see
        // the effect of a config change without switching to the Dashboard tab.
        _communication.TelemetryReceived += OnTelemetryReceived;
    }

    private void OnTelemetryReceived(object? sender, DeviceData data)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            UpdateLiveCanSettings(data.Can);
            CanSafeState = data.Can.SafeState ? "YES" : "NO";
            CanSafeStateColor = data.Can.SafeState ? "#E81123" : "#107C10";

            for (int i = 0; i < OutputConfigs.Count && i < data.Outputs.Length; i++)
            {
                var output = data.Outputs[i];
                OutputConfigs[i].LiveStateText = output.IsSinking ? "ACTIVE" : "INACTIVE";

                bool dutyOverridden = output.KeypadSinking is null && (data.Can.DutyOverrideMask & (1 << i)) != 0;
                OutputConfigs[i].LiveDutyText = dutyOverridden && output.CanDuty != output.Duty
                    ? $"{output.Duty}% (CAN: {output.CanDuty}%)"
                    : $"{output.Duty}%";

                bool freqOverridden = (data.Can.FreqOverrideMask & (1 << i)) != 0;
                OutputConfigs[i].LiveFreqText = freqOverridden && output.CanFreq != output.Freq
                    ? $"{output.Freq} Hz (CAN: {output.CanFreq} Hz)"
                    : $"{output.Freq} Hz";
            }
        });
    }

    private void UpdateLiveCanSettings(CanStatus can)
    {
        if (_isLoading) return;
        if (can.Speed is 125 or 250 or 500 or 1000)
        {
            _receivesCanSpeed = true;
            ShowDeviceCanSpeed(can.Speed.Value);
        }
        if (_confirmedCanMode == BlinkKeypadMode && can.Mode == BlinkKeypadMode && can.BlinkNodeId is >= 0 and <= 127
            && can.BlinkBrightness is not (< 0 or > 63) && can.BlinkStartupBrightness is not (< 0 or > 63))
        {
            _receivesBlinkSettings = true;
            UpdateBlinkSettings((can.BlinkNodeId, can.BlinkBrightness, can.BlinkStartupBrightness));
        }
    }

    private void ShowDeviceCanSpeed(int speed)
    {
        _deviceCanSpeed = speed;
        CanSpeed1000 = speed == 1000;
        CanSpeed500 = speed == 500;
        CanSpeed250 = speed == 250;
        CanSpeed125 = speed == 125;
    }

    private void UpdateBlinkSettings((int? NodeId, int? Brightness, int? StartupBrightness) values, bool replaceEdits = false)
    {
        if (!replaceEdits && _deviceBlink == values) return;
        if (replaceEdits) _blinkNodeEdited = _blinkBrightnessEdited = _blinkStartupBrightnessEdited = false;
        _deviceBlink = values;
        HasBlinkNodeId = values.NodeId.HasValue;
        HasBlinkBrightness = values.Brightness.HasValue && values.StartupBrightness.HasValue;

        // Only untouched editors follow telemetry; a draft is kept until Apply.
        if (!_blinkNodeEdited)
            BlinkNodeIdText = FormatBlinkValue(values.NodeId ?? DefaultBlinkNodeId);
        if (!_blinkBrightnessEdited)
            BlinkBrightnessText = FormatBlinkValue(values.Brightness);
        if (!_blinkStartupBrightnessEdited)
            BlinkStartupBrightnessText = FormatBlinkValue(values.StartupBrightness);
        OnPropertyChanged(nameof(BlinkDeviceValues));
    }

    public void Dispose()
    {
        _communication.TelemetryReceived -= OnTelemetryReceived;
    }

    private async Task SubscribeSafeAsync()
    {
        // Fire-and-forget from the constructor - DashboardViewModel subscribes to the
        // same telemetry stream independently, so a race on reconnect (e.g. the device
        // not fully ready yet) can make this throw. Swallow it here instead of leaving
        // it unobserved, which otherwise surfaces later as a spurious
        // "Background task error" popup despite the app working fine.
        try
        {
            await _communication.SubscribeAsync(100);
        }
        catch
        {
            // Best effort - Dashboard's own subscribe (or a later retry) covers this.
        }
    }

    private async Task LoadInitialConfigAsync()
    {
        IsConfigBusy = true;
        try
        {
            await LoadConfigAsync();
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation during disconnect/navigation.
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load configuration: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsConfigBusy = false;
        }
    }

    private async Task LoadConfigAsync()
    {
        _isLoading = true;
        try
        {
            var config = await _communication.GetConfigAsync();

            // Update UI properties on UI thread
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                LoadKeypadConfig(config.Keypad);
                SetConfirmedCanMode(config.CanMode);

                // Load CAN speed
                ShowDeviceCanSpeed(config.CanSpeed);

                // Load CAN IDs and settings
                CanTxBaseId = config.TxBaseId.ToString("X");
                CanRxBaseId = config.RxBaseId.ToString("X");
                CanTxRate = config.TxRate;
                CanRxTimeout = config.RxTimeout;

                // Load debounce
                DebounceMs = config.DiDebounceMs;

                // Load input pullups
                for (int i = 0; i < InputPullups.Count; i++)
                {
                    bool enabled = (config.InputPullupMask & (1 << i)) != 0;
                    InputPullups[i].IsEnabled = enabled;
                    InputPullups[i].Label = $"DI{i + 1} - [{(enabled ? "x" : " ")}]";
                }

                // Load analog pullups (DTM2 only)
                for (int i = 0; i < AnalogPullups.Count; i++)
                {
                    bool enabled = (config.AnalogPullupMask & (1 << i)) != 0;
                    AnalogPullups[i].IsEnabled = enabled;
                    AnalogPullups[i].Label = $"AV{i + 1} - [{(enabled ? "x" : " ")}]";
                }

                // Load output configs
                for (int i = 0; i < OutputConfigs.Count; i++)
                {
                    bool safeHigh = (config.SafeMask & (1 << i)) != 0;
                    bool activeHigh = (config.ActiveMask & (1 << i)) != 0;
                    bool dutyOverride = (config.DutyOverrideMask & (1 << i)) != 0;
                    bool freqOverride = (config.FreqOverrideMask & (1 << i)) != 0;
                    bool safeOverride = (config.SafeOverrideMask & (1 << i)) != 0;
                    bool activeOverride = (config.ActiveOverrideMask & (1 << i)) != 0;
                    OutputConfigs[i].SafeHigh = safeHigh;
                    OutputConfigs[i].ActiveHigh = activeHigh;
                    OutputConfigs[i].SerialOverride = dutyOverride;
                    OutputConfigs[i].FreqOverride = freqOverride;
                    OutputConfigs[i].SafeOverride = safeOverride;
                    OutputConfigs[i].ActiveOverride = activeOverride;
                    if (i < config.OutFreq.Length)
                    {
                        OutputConfigs[i].Frequency = config.OutFreq[i];
                    }
                    if (i < config.OutDuty.Length)
                    {
                        OutputConfigs[i].Duty = (int)Math.Round(config.OutDuty[i]);
                    }
                }

                if (config.OutFreqFallbackMask != 0)
                {
                    var outputs = OutputConfigs.Where(o => (config.OutFreqFallbackMask & (1 << (o.Channel - 1))) != 0);
                    MessageBox.Show($"At startup, the device used the 300 Hz default for {string.Join(", ", outputs.Select(o => o.Label))} because the saved PWM frequency was outside 1–20,000 Hz. Re-enter the required frequency in the Hz column.",
                        "Saved PWM frequency out of range", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            });
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void LoadKeypadConfig(KeypadConfig? keypad)
    {
        if (keypad is not null && (keypad.Style is not (0 or 1) || keypad.Routes.Length != OutputConfigs.Count
            || keypad.Lighting is < 0 or > 2
            || keypad.HaltechProfile is < 0 or > 3
            || (keypad.BlinkNodeId is int nodeId && !IsValidBlinkNodeId(nodeId, keypad.Style))
            || keypad.BlinkBrightness is < 0 or > 63 || keypad.BlinkStartupBrightness is < 0 or > 63
            || (keypad.TriggerHighMask is int mask && (mask < 0 || mask >= (1 << OutputConfigs.Count)))
            || keypad.Routes.Any(route => route <= -KeypadKeys.Length || route >= KeypadKeys.Length)))
            throw new InvalidOperationException("Device returned invalid keypad settings for its physical channels.");

        bool supportsProfiles = keypad?.HaltechProfile is not null;
        if (_supportsKeypad != (keypad is not null) || HasHaltechProfile != supportsProfiles)
        {
            for (int i = CanModes.Count - 1; i >= 0; i--)
            {
                if (CanModes[i].Index is >= HaltechKeypadMode and <= HaltechKeypadA8Mode)
                    CanModes.RemoveAt(i);
            }
            _supportsKeypad = keypad is not null;
            HasHaltechProfile = supportsProfiles;
            if (_supportsKeypad)
            {
                string aFormat = _supportsHaltechKeypad3x5A ? "3x5, 0x18C" : $"{(_supportsHaltechKeypadB ? 15 : 8)}-key, 0x18A";
                string haltechName = supportsProfiles ? "9 - Haltech CAN Keypad" : $"9 - Haltech Keypad A ({aFormat})";
                CanModes.Insert(HaltechKeypadMode, new CanModeItem { Index = HaltechKeypadMode, Name = haltechName });
                CanModes.Insert(BlinkKeypadMode, new CanModeItem { Index = BlinkKeypadMode, Name = "10 - Blink Marine Keypad (15 CAN keys)" });
                if (!supportsProfiles)
                {
                    int next = HaltechKeypadBMode;
                    if (_supportsHaltechKeypadB)
                        CanModes.Insert(next++, new CanModeItem { Index = HaltechKeypadBMode, Name = "11 - Haltech Keypad B (15-key format)" });
                    if (_supportsHaltechKeypad3x5A)
                        CanModes.Insert(next, new CanModeItem { Index = HaltechKeypadA8Mode, Name = "12 - Haltech Keypad A (2x4, 0x18A)" });
                }
            }
        }

        KeypadStatus = string.Empty;
        KeypadRoutes.Clear();
        HasKeypadLighting = keypad?.Lighting is not null;
        KeypadLighting = keypad?.Lighting ?? 0;
        HasKeypadTrigger = keypad?.TriggerHighMask is not null;
        HaltechProfile = keypad?.HaltechProfile ?? 0;
        UpdateBlinkSettings((keypad?.BlinkNodeId, keypad?.BlinkBrightness, keypad?.BlinkStartupBrightness), replaceEdits: true);
        if (keypad is null) return;

        KeypadStyle = keypad.Style;
        for (int i = 0; i < keypad.Routes.Length; i++)
        {
            int route = keypad.Routes[i];
            KeypadRoutes.Add(new KeypadRouteItem
            {
                Label = OutputConfigs[i].Label,
                KeyNumber = Math.Abs(route),
                BehaviorIndex = route < 0 ? 1 : 0,
                TriggerIndex = ((keypad.TriggerHighMask ?? 0) >> i) & 1
            });
        }
    }

    private void SetConfirmedCanMode(int? mode)
    {
        _confirmedCanMode = mode;
        SelectedCanModeIndex = mode is int index && CanModes.Any(item => item.Index == index) ? index : -1;
        OnPropertyChanged(nameof(ShowKeypadSettings));
        OnPropertyChanged(nameof(ShowBlinkStyle));
        OnPropertyChanged(nameof(ShowHaltechProfile));
        ApplyKeypadCommand.NotifyCanExecuteChanged();
    }

    private bool CanApplyKeypad() => CanEditCanMode && ShowKeypadSettings;

    private bool TryGetBlinkWrites(out int? nodeId, out int? brightness, out int? startupBrightness)
    {
        nodeId = brightness = startupBrightness = null;
        if (!ShowBlinkStyle) return true;
        if (HasBlinkNodeId)
        {
            if (!TryGetBlinkNodeId(out int node))
            {
                KeypadStatus = BlinkNodeIdError;
                return false;
            }
            if (_blinkNodeEdited) nodeId = node;
        }
        if (HasBlinkBrightness)
        {
            int? current = ParseBlinkValue(BlinkBrightnessText);
            int? startup = ParseBlinkValue(BlinkStartupBrightnessText);
            if (current is null or < 0 or > 63 || startup is null or < 0 or > 63)
            {
                KeypadStatus = "Enter whole indicator brightness levels from 0 to 63.";
                return false;
            }
            if (_blinkBrightnessEdited) brightness = current;
            if (_blinkStartupBrightnessEdited) startupBrightness = startup;
        }
        return true;
    }

    private void CompleteBlinkWrites(KeypadConfig sent)
    {
        // Older firmware doesn't report live settings. Otherwise use the latest device snapshot,
        // not what we sent: CAN might already have applied another value after the USB write.
        if (!_receivesBlinkSettings)
            UpdateBlinkSettings((sent.BlinkNodeId ?? _deviceBlink.NodeId, sent.BlinkBrightness ?? _deviceBlink.Brightness,
                sent.BlinkStartupBrightness ?? _deviceBlink.StartupBrightness));

        if (sent.BlinkNodeId.HasValue)
        {
            _blinkNodeEdited = false;
            BlinkNodeIdText = FormatBlinkValue(_deviceBlink.NodeId);
        }
        if (sent.BlinkBrightness.HasValue)
        {
            _blinkBrightnessEdited = false;
            BlinkBrightnessText = FormatBlinkValue(_deviceBlink.Brightness);
        }
        if (sent.BlinkStartupBrightness.HasValue)
        {
            _blinkStartupBrightnessEdited = false;
            BlinkStartupBrightnessText = FormatBlinkValue(_deviceBlink.StartupBrightness);
        }
    }

    [RelayCommand(CanExecute = nameof(CanApplyKeypad))]
    private async Task ApplyKeypad()
    {
        if (!CanApplyKeypad()) return;

        if (KeypadStyle is not (0 or 1) || (ShowHaltechProfile && HaltechProfile is < 0 or > 3)
            || KeypadRoutes.Count != OutputConfigs.Count
            || (HasKeypadLighting && KeypadLighting is not (0 or 1 or 2))
            || KeypadRoutes.Any(row => row.KeyNumber < 0 || row.KeyNumber >= KeypadKeys.Length
                || row.BehaviorIndex is not (0 or 1) || (HasKeypadTrigger && row.TriggerIndex is not (0 or 1))))
        {
            KeypadStatus = "Check the keypad profile, lighting, and each output's button, behavior, and trigger level.";
            return;
        }

        if (!TryGetBlinkWrites(out int? blinkNodeId, out int? brightness, out int? startupBrightness)) return;

        IsConfigBusy = true;
        KeypadStatus = "Applying keypad settings…";
        try
        {
            int triggerHighMask = 0;
            for (int i = 0; i < KeypadRoutes.Count; i++)
            {
                if (KeypadRoutes[i].KeyNumber > 0 && KeypadRoutes[i].TriggerIndex == 1)
                    triggerHighMask |= 1 << i;
            }
            var routes = KeypadRoutes.Select(row => row.BehaviorIndex == 1 ? -row.KeyNumber : row.KeyNumber).ToArray();
            var request = new KeypadConfig(KeypadStyle, routes)
            {
                Lighting = HasKeypadLighting ? KeypadLighting : null,
                TriggerHighMask = HasKeypadTrigger ? triggerHighMask : null,
                HaltechProfile = ShowHaltechProfile ? HaltechProfile : null,
                BlinkNodeId = blinkNodeId,
                BlinkBrightness = brightness,
                BlinkStartupBrightness = startupBrightness
            };
            await _communication.SetKeypadConfigAsync(request);
            CompleteBlinkWrites(request);
            KeypadStatus = "Keypad settings applied.";
        }
        catch (Exception ex)
        {
            KeypadStatus = $"Keypad settings were not confirmed: {ex.Message}";
        }
        finally
        {
            IsConfigBusy = false;
        }
    }

    [RelayCommand]
    private async Task ToggleInputPullup(InputPullupItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetInputPullupAsync(item.Channel, item.IsEnabled);
            item.Label = $"DI{item.Channel} - [{(item.IsEnabled ? "x" : " ")}]";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set input pullup: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ToggleAnalogPullup(InputPullupItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetAnalogPullupAsync(item.Channel, item.IsEnabled);
            item.Label = $"AV{item.Channel} - [{(item.IsEnabled ? "x" : " ")}]";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set analog pullup: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputSafeChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetSafeAsync(item.Channel, item.SafeHigh);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set safe state: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputActiveChanged(OutputConfigItem item)
    {
        if (!IsConnected || _isLoading) return;

        try
        {
            await _communication.SetActiveAsync(item.Channel, item.ActiveHigh);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not confirm active polarity: {ex.Message}\nReconnect to read the saved setting before using the output.", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputOverrideChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetOverrideAsync("duty", item.Channel, item.SerialOverride);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set duty override: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputFreqOverrideChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            bool enabled = item.FreqOverride;
            await _communication.SetOverrideAsync("freq", item.Channel, enabled);
            if (OutputConfigs.Count == 8 && _communication.ConnectedDeviceInfo?.Capabilities.Contains("pairedFrequencyLock") == true)
                OutputConfigs[(item.Channel - 1) ^ 1].FreqOverride = enabled;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set frequency override: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputSafeOverrideChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetOverrideAsync("safe", item.Channel, item.SafeOverride);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set safe-state override: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputActiveOverrideChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetOverrideAsync("active", item.Channel, item.ActiveOverride);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set active-polarity override: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public async Task SetOutputFrequencyAsync(OutputConfigItem item, int frequency)
    {
        if (!IsConnected || _isLoading) return;

        try
        {
            await _communication.SetOutputFreqAsync(item.Channel, frequency);
            item.Frequency = frequency;
            if (OutputConfigs.Count == 8) // Mini2 pairs share a timer.
                OutputConfigs[(item.Channel - 1) ^ 1].Frequency = frequency;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set output frequency: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task OutputDutyChanged(OutputConfigItem item)
    {
        if (!IsConnected) return;

        try
        {
            await _communication.SetOutputAsync(item.Channel, item.Duty);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set output duty: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task CanSpeedChanged(string speed)
    {
        if (!CanEditCanMode || _isLoading || !int.TryParse(speed, out int speedValue)) return;

        IsConfigBusy = true;
        try
        {
            await _communication.SetCanConfigAsync(canSpeed: speedValue);
            if (!_receivesCanSpeed) ShowDeviceCanSpeed(speedValue);
        }
        catch (Exception ex)
        {
            ShowDeviceCanSpeed(_deviceCanSpeed);
            MessageBox.Show($"Failed to set CAN speed: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsConfigBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetDefaults()
    {
        if (!CanEditCanMode) return;

        var result = MessageBox.Show("Reset all configuration to factory defaults?", "Confirm Reset",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        IsConfigBusy = true;
        try
        {
            await _communication.ResetDefaultsAsync();
            SetConfirmedCanMode(null);
            LoadKeypadConfig(null);
            await LoadConfigAsync(); // Reload to show new values
            MessageBox.Show("Configuration reset to defaults", "Success",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to reset defaults: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsConfigBusy = false;
        }
    }

    partial void OnDebounceMsChanged(int value)
    {
        if (_isLoading || !_isConnected) return;
        _ = SaveDebounceAsync();
    }

    private async Task SaveDebounceAsync()
    {
        try
        {
            await _communication.SetDebounceAsync(DebounceMs);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to set debounce: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    partial void OnCanTxBaseIdChanged(string value)
    {
        if (_isLoading || !_isConnected || !ShowGenericCanFields) return;
        _ = SaveCanBaseIdAsync();
    }

    partial void OnCanRxBaseIdChanged(string value)
    {
        if (_isLoading || !_isConnected || !ShowGenericCanFields) return;
        _ = SaveCanBaseIdAsync();
    }

    partial void OnCanTxRateChanged(int value)
    {
        if (_isLoading || !_isConnected || !ShowGenericCanFields) return;
        _ = SaveCanTxRateAsync();
    }

    partial void OnCanRxTimeoutChanged(int value)
    {
        if (_isLoading || !_isConnected) return;
        _ = SaveCanRxTimeoutAsync();
    }

    partial void OnSelectedCanModeIndexChanged(int value)
    {
        if (!CanEditCanMode || value == _confirmedCanMode || !CanModes.Any(item => item.Index == value)) return;
        _ = SaveCanModeAsync(value);
    }

    private async Task SaveCanBaseIdAsync()
    {
        try
        {
            int txBaseId = Convert.ToInt32(CanTxBaseId, 16);
            int rxBaseId = Convert.ToInt32(CanRxBaseId, 16);
            await _communication.SetCanConfigAsync(txBaseId: txBaseId, rxBaseId: rxBaseId);
        }
        catch
        {
            // Invalid hex value, ignore
        }
    }

    private async Task SaveCanTxRateAsync()
    {
        try
        {
            await _communication.SetCanConfigAsync(txRate: CanTxRate);
        }
        catch { }
    }

    private async Task SaveCanRxTimeoutAsync()
    {
        try
        {
            await _communication.SetCanConfigAsync(rxTimeout: CanRxTimeout);
        }
        catch { }
    }

    private async Task SaveCanModeAsync(int mode)
    {
        IsConfigBusy = true;
        KeypadStatus = string.Empty;
        try
        {
            await _communication.SetCanConfigAsync(canMode: mode);
            SetConfirmedCanMode(mode);
        }
        catch (Exception ex)
        {
            // The write may have reached the device even if its acknowledgement did not.
            await System.Windows.Threading.Dispatcher.Yield();
            SetConfirmedCanMode(null);
            try
            {
                var config = await _communication.GetConfigAsync();
                LoadKeypadConfig(config.Keypad);
                SetConfirmedCanMode(config.CanMode);
            }
            catch
            {
                // Leave the selection unknown and the keypad hidden if readback also fails.
            }

            MessageBox.Show($"CAN mode change was not confirmed: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsConfigBusy = false;
        }
    }
}

public partial class InputPullupItem : ObservableObject
{
    public int Channel { get; set; }

    [ObservableProperty]
    private string _label = string.Empty;

    [ObservableProperty]
    private bool _isEnabled;
}

public partial class OutputConfigItem : ObservableObject
{
    public int Channel { get; set; }

    [ObservableProperty]
    private string _label = string.Empty;

    [ObservableProperty]
    private bool _safeHigh;

    [ObservableProperty]
    private bool _activeHigh;

    [ObservableProperty]
    private bool _serialOverride;

    [ObservableProperty]
    private bool _freqOverride;

    [ObservableProperty]
    private bool _safeOverride;

    [ObservableProperty]
    private bool _activeOverride;

    [ObservableProperty]
    private int _frequency;

    [ObservableProperty]
    private int _duty;

    // Live telemetry display only - not editable, not sent to the device.
    [ObservableProperty]
    private string _liveStateText = "-";

    [ObservableProperty]
    private string _liveDutyText = "-";

    [ObservableProperty]
    private string _liveFreqText = "-";
}

public class CanModeItem
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
}

public partial class KeypadRouteItem : ObservableObject
{
    public string Label { get; init; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasKey))]
    private int _keyNumber;

    [ObservableProperty]
    private int _behaviorIndex;

    [ObservableProperty]
    private int _triggerIndex;

    public bool HasKey => KeyNumber > 0;
}
