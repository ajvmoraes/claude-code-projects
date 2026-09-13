using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeivoSSH.Storage;

/// <summary>Windows counterpart of the Mac/iOS apps' terminal appearance settings
/// (font family/size, text/background color). One setting, applied to every open
/// session live, persisted as JSON in %AppData%.</summary>
public sealed class TerminalAppearance : INotifyPropertyChanged
{
    public static readonly string[] AvailableFonts = { "Cascadia Mono", "Consolas", "Lucida Console", "Courier New" };
    public const string DefaultFontName = "Cascadia Mono";
    public const double DefaultFontSize = 14;
    public const double MinFontSize = 9;
    public const double MaxFontSize = 28;
    public const string DefaultForeground = "#D4D4D4";
    public const string DefaultBackground = "#1E1E1E";

    public event PropertyChangedEventHandler? PropertyChanged;

    private string _fontName = DefaultFontName;
    public string FontName
    {
        get => _fontName;
        set { _fontName = value; Notify(); Save(); }
    }

    private double _fontSize = DefaultFontSize;
    public double FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Notify(); Save(); }
    }

    private string _foregroundHex = DefaultForeground;
    public string ForegroundHex
    {
        get => _foregroundHex;
        set { _foregroundHex = value; Notify(); Save(); }
    }

    private string _backgroundHex = DefaultBackground;
    public string BackgroundHex
    {
        get => _backgroundHex;
        set { _backgroundHex = value; Notify(); Save(); }
    }

    private static string SettingsPath => Path.Combine(AppPaths.AppDataDir, "appearance.json");

    public TerminalAppearance()
    {
        Load();
    }

    public void ZoomIn() => FontSize = Math.Min(MaxFontSize, FontSize + 1);
    public void ZoomOut() => FontSize = Math.Max(MinFontSize, FontSize - 1);

    public void ResetToDefault()
    {
        _fontName = DefaultFontName;
        _fontSize = DefaultFontSize;
        _foregroundHex = DefaultForeground;
        _backgroundHex = DefaultBackground;
        Notify(nameof(FontName));
        Notify(nameof(FontSize));
        Notify(nameof(ForegroundHex));
        Notify(nameof(BackgroundHex));
        Save();
    }

    private void Notify([System.Runtime.CompilerServices.CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class Dto
    {
        [JsonPropertyName("fontName")] public string FontName { get; set; } = DefaultFontName;
        [JsonPropertyName("fontSize")] public double FontSize { get; set; } = DefaultFontSize;
        [JsonPropertyName("foregroundHex")] public string ForegroundHex { get; set; } = DefaultForeground;
        [JsonPropertyName("backgroundHex")] public string BackgroundHex { get; set; } = DefaultBackground;
    }

    private void Load()
    {
        if (!File.Exists(SettingsPath)) return;
        try
        {
            var dto = JsonSerializer.Deserialize<Dto>(File.ReadAllText(SettingsPath));
            if (dto is null) return;
            _fontName = dto.FontName;
            _fontSize = dto.FontSize;
            _foregroundHex = dto.ForegroundHex;
            _backgroundHex = dto.BackgroundHex;
        }
        catch
        {
            // Ignore corrupt settings file; defaults already set.
        }
    }

    private void Save()
    {
        try
        {
            var dto = new Dto { FontName = FontName, FontSize = FontSize, ForegroundHex = ForegroundHex, BackgroundHex = BackgroundHex };
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(dto));
        }
        catch
        {
            // Best-effort; a failed write just means the setting won't persist across launches.
        }
    }
}
