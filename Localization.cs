using System.Globalization;

namespace ControllerMouse;

/// <summary>Very small UI localization helper: Chinese (default) or English.</summary>
internal static class Localization
{
    public static bool English { get; private set; }

    /// <summary>language: "auto" (follow Windows display language), "zh" or "en".</summary>
    public static void Configure(string? language)
    {
        string lang = (language ?? "auto").Trim().ToLowerInvariant();
        English = lang switch
        {
            "en" => true,
            "zh" => false,
            _ => !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase),
        };
    }

    public static string T(string zh, string en) => English ? en : zh;
}
