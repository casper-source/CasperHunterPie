using System.Xml;

namespace HunterPie.Features.Languages.Repository;

/// <summary>
/// Texts that only exist in CasperHunterPie. The language files belong to HunterPie and are
/// replaced by its updater, so these are added after the files are loaded.
/// </summary>
internal static class CasperStrings
{
    private const string SETTINGS_PATH = "//Strings/Client/Settings";

    private static readonly (string Id, string Text, string Description)[] Settings =
    {
        ("DAMAGE_TAKEN_WIDGET_STRING", "Damage Taken Widget", "Damage Taken Widget configurations"),
        ("DAMAGE_TAKEN_SHOW_ONLY_SELF_STRING", "Hide other players", "If enabled, only you will be shown in the table."),
        ("DAMAGE_TAKEN_BLUR_NAMES_STRING", "Blur names", "If enabled, player names will be blurred."),
        ("DAMAGE_TAKEN_SHOW_TOTAL_STRING", "Show combined damage taken", "If enabled, the top of the table will show the combined damage taken by every player with known health."),
        ("DAMAGE_TAKEN_SHOW_HEALTH_STRING", "Show health numbers", "If enabled, each player's current and maximum health will be shown under their name."),
        ("DAMAGE_TAKEN_SHOW_HEALTH_BAR_STRING", "Show health bar", "If enabled, a health bar will be shown at the bottom of each row."),
        ("DAMAGE_TAKEN_SHOW_LAST_HIT_STRING", "Show last hit", "If enabled, the damage of the last hit each player took will be shown."),
        ("DAMAGE_TAKEN_MINIMUM_HIT_STRING", "Smallest last hit", "Health drops smaller than this are not shown as the last hit, which filters out poison and similar effects. They still count towards the total."),
        ("DEV_MOCK_DAMAGE_TAKEN_WIDGET_STRING", "Developer: Mock Damage Taken widget", "DO NOT ENABLE IF YOU DO NOT KNOW WHAT YOU ARE DOING."),
    };

    public static void AddTo(XmlDocument document)
    {
        if (document.SelectSingleNode(SETTINGS_PATH) is not { } settings)
            return;

        foreach ((string id, string text, string description) in Settings)
        {
            if (settings.SelectSingleNode($"Setting[@Id='{id}']") is not null)
                continue;

            XmlElement element = document.CreateElement("Setting");
            element.SetAttribute("Id", id);
            element.SetAttribute("String", text);
            element.SetAttribute("Description", description);
            settings.AppendChild(element);
        }
    }
}
