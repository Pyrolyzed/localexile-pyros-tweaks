// What the mod says in the game, in the language of its "language" setting. English is the key; settings and their
// descriptions, which Waypoint shows, are in settings.json and its translation (build.ps1).
using System.Globalization;

namespace PyrosTweaksShared;

public static class Texts
{
    public const string Setting = "language", SimplifiedChinese = "zh-Hans", English = "en";

    /// <summary>Set by each half when it loads.</summary>
    public static bool Chinese { get; set; }

    static readonly Dictionary<string, string> Translations = new(StringComparer.Ordinal)
    {
        // Gem Picker
        ["Choose a transfigured gem"] = "选择变异宝石",
        ["{0} becomes the gem you choose."] = "{0} 将变为你选择的宝石。",
        ["{0} becomes the gem you choose. Its own transfigured versions are first."] = "{0} 将变为你选择的宝石。它自身的变异版本排在最前。",
        ["Type part of the name"] = "输入名称的一部分",
        ["No gem has that in its name."] = "没有名称包含该内容的宝石。",
        ["Transfigure"] = "变异",
        ["Cancel"] = "取消",
        ["Not sent: {0}"] = "未能发送：{0}",
        ["The server did not answer."] = "服务器没有回应。",
        ["The gem was not changed. Put it into the font again and choose the craft once more."] = "宝石没有改变。请重新将其放入神圣之泉并再次选择该工艺。",
        // Auto-Level Gems
        ["{0} now levels up by itself."] = "{0} 现在会自动升级。",
        ["{0} no longer levels up by itself."] = "{0} 不再自动升级。",
        ["{0} is locked and no longer levels up by itself."] = "{0} 已锁定，不再自动升级。",
        ["Unmarked {0} gem(s)."] = "已取消 {0} 颗宝石的自动升级。",
        ["No gem levels up by itself. Shift+click a gem's level-up arrow to mark it."] = "没有自动升级的宝石。按住 Shift 点击宝石的升级箭头即可标记。",
        ["(gem not in that socket now)"] = "（该插槽中现在没有这颗宝石）",
        ["{0}: inventory {1}, socket {2}"] = "{0}：物品栏 {1}，插槽 {2}",
        ["/autolevel [clear]: lists the gems that level up by themselves, or unmarks them all"] = "/autolevel [clear]：列出自动升级的宝石，或全部取消标记",
        // Experience Multiplier
        ["/xp_mult <{0}-{1}> (kill experience multiplier, decimals allowed)"] = "/xp_mult <{0}-{1}>（击杀经验倍率，可用小数）",
        ["Usage: /xp_mult <{0}-{1}>, e.g. /xp_mult 1.5  now: x{2}"] = "用法：/xp_mult <{0}-{1}>，例如 /xp_mult 1.5，当前：x{2}",
        ["Kill experience is now x{0}."] = "击杀经验现在为 x{0}。",
    };

    public static string Of(string english, params object[] values)
    {
        string text = Chinese && Translations.TryGetValue(english, out string? chinese) ? chinese : english;
        return values.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, values);
    }
}
