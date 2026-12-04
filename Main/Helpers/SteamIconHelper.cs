using System.Net;
using Microsoft.AspNetCore.Html;

namespace Main.Helpers;

/// <summary>
/// Bộ icon SVG nét dập theo phong cách Steam — thay cho Lucide/emoji ngẫu nhiên.
/// Dùng: @SteamIconHelper.Icon("search", "h-4 w-4")
/// </summary>
public static class SteamIconHelper
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["steam"] = "<circle cx='12' cy='12' r='9'/><circle cx='12' cy='12' r='3.2'/><path d='M12 3v5.8M20.2 8.2l-5.2 3M20.2 15.8l-5.2-3'/>",
        ["search"] = "<circle cx='11' cy='11' r='6'/><path d='m16 16 4.5 4.5'/>",
        ["windows"] = "<path d='M3 5.5 10.5 4.5v6H3v-5Zm0 6h7.5v6L3 16.5v-5Zm8.5-6L21 3v7h-9.5v-6Zm0 7H21v7l-9.5-1.5v-5.5Z' fill='currentColor' stroke='none'/>",
        ["apple"] = "<path d='M15.5 3.5c-.9 1-1.4 2.1-1.3 3.4 1.3.1 2.5-.6 3.2-1.5.8-.9 1.2-2.1 1.1-3.2-1.2.1-2.3.7-3 1.3ZM19 12.4c0-2.3 1.9-3.4 2-3.5-1.1-1.6-2.8-1.8-3.4-1.8-1.5-.2-2.8.8-3.6.8-.8 0-1.9-.8-3.1-.8-1.6 0-3.1.9-4 2.4-1.7 3-.4 7.4 1.2 9.8.8 1.2 1.7 2.5 3 2.4 1.2 0 1.7-.8 3.1-.8 1.5 0 1.9.8 3.1.8 1.3 0 2.2-1.2 3-2.4.9-1.4 1.3-2.8 1.3-2.9-.1 0-2.6-1-2.6-4Z' fill='currentColor' stroke='none'/>",
        ["linux"] = "<path d='M12 3c-2 0-3 1.6-3 4 0 2-2 3.6-2 6.2C7 16.4 9 18 12 18s5-1.6 5-4.8c0-2.6-2-4.2-2-6.2 0-2.4-1-4-3-4Z'/><path d='M9 21c.8-1 1.8-1.5 3-1.5s2.2.5 3 1.5M9 8h.01M15 8h.01M10 12h4'/>",
        ["bell"] = "<path d='M18 9a6 6 0 0 0-12 0c0 6-2 7-2 7h16s-2-1-2-7'/><path d='M10 20h4'/>",
        ["download"] = "<path d='M12 3v12m0 0 4-4m-4 4-4-4'/><path d='M4 17v3h16v-3'/>",
        ["cart"] = "<circle cx='9' cy='20' r='1.4'/><circle cx='18' cy='20' r='1.4'/><path d='M3 4h2l2.4 11h10.2l2.4-8H6'/>",
        ["cart-plus"] = "<circle cx='9' cy='20' r='1.4'/><circle cx='18' cy='20' r='1.4'/><path d='M3 4h2l2.4 11h10.2l2.4-8H6M11 7v6M8 10h6'/>",
        ["star"] = "<path d='m12 3 2.8 5.7 6.2.9-4.5 4.4 1 6.2-5.5-2.9-5.5 2.9 1-6.2L3 9.6l6.2-.9L12 3Z' fill='currentColor' stroke='none'/>",
        ["sparkle"] = "<path d='M12 3v6m0 6v6M3 12h6m6 0h6M6 6l3 3m6 6 3 3M18 6l-3 3m-6 6-3 3'/>",
        ["receipt"] = "<path d='M6 3h12v18l-3-2-3 2-3-2-3 2V3Z'/><path d='M9 8h6M9 12h6M9 16h4'/>",
        ["chevron-down"] = "<path d='m6 9 6 6 6-6'/>",
        ["chevron-left"] = "<path d='m15 5-7 7 7 7'/>",
        ["chevron-right"] = "<path d='m9 5 7 7-7 7'/>",
        ["menu"] = "<path d='M4 7h16M4 12h16M4 17h16'/>",
        ["gift"] = "<rect x='3' y='9' width='18' height='12' rx='1'/><path d='M3 13h18M12 9v12'/><path d='M12 9S9 4 6.5 5.5 9 9 12 9Zm0 0s3-5 5.5-3.5S15 9 12 9Z'/>",
        ["play"] = "<path d='M8 5v14l11-7L8 5Z' fill='currentColor' stroke='none'/>",
        ["settings"] = "<circle cx='12' cy='12' r='3'/><path d='M12 2v3m0 14v3M4.2 4.2l2.1 2.1m11.4 11.4 2.1 2.1M2 12h3m14 0h3M4.2 19.8l2.1-2.1M17.7 6.3l2.1-2.1'/>",
        ["heart"] = "<path d='M12 20s-7-4.6-9-9C1 7 4 4 7 5.5 9 6.6 12 9 12 9s3-2.4 5-3.5C20 4 23 7 21 11c-2 4.4-9 9-9 9Z'/>",
        ["check"] = "<path d='m5 12 4 4L19 6'/>",
        ["check-circle"] = "<circle cx='12' cy='12' r='9'/><path d='m8 12 3 3 5-6'/>",
        ["x"] = "<path d='M6 6l12 12M18 6 6 18'/>",
        ["x-circle"] = "<circle cx='12' cy='12' r='9'/><path d='m9 9 6 6m0-6-6 6'/>",
        ["thumbs-up"] = "<path d='M7 10v10H4V10h3Zm0 0 4-7a2 2 0 0 1 2 2v3h5a2 2 0 0 1 2 2l-1 6a2 2 0 0 1-2 2H7'/>",
        ["thumbs-down"] = "<path d='M7 14V4H4v10h3Zm0 0 4 7a2 2 0 0 0 2-2v-3h5a2 2 0 0 0 2-2l-1-6a2 2 0 0 0-2-2H7'/>",
        ["funny"] = "<circle cx='12' cy='12' r='9'/><path d='M8 14s1.5 2 4 2 4-2 4-2'/><path d='M9 9h.01M15 9h.01'/>",
        ["award"] = "<circle cx='12' cy='9' r='5'/><path d='m9 14-2 7 5-3 5 3-2-7'/>",
        ["shield"] = "<path d='M12 3 4 6v6c0 5 8 9 8 9s8-4 8-9V6l-8-3Z'/>",
        ["logout"] = "<path d='M15 12H4m0 0 4-4m-4 4 4 4'/><path d='M14 4h5v16h-5'/>",
        ["key"] = "<circle cx='8' cy='15' r='4'/><path d='m11 12 8-8m-3 3 2 2m-4-4 2 2'/>",
        ["wallet"] = "<rect x='3' y='6' width='18' height='14' rx='2'/><path d='M3 10h18M16 15h2'/>",
        ["coins"] = "<ellipse cx='9' cy='7' rx='6' ry='3'/><path d='M3 7v5c0 1.7 2.7 3 6 3s6-1.3 6-3V7'/><path d='M9 15v2c0 1.7 2.7 3 6 3s6-1.3 6-3v-5c0-1.3-1.6-2.4-4-2.8'/>",
        ["dashboard"] = "<rect x='3' y='3' width='8' height='8' rx='1'/><rect x='13' y='3' width='8' height='5' rx='1'/><rect x='13' y='10' width='8' height='11' rx='1'/><rect x='3' y='13' width='8' height='8' rx='1'/>",
        ["gamepad"] = "<path d='M7 8h10a4 4 0 0 1 4 4v1a3 3 0 0 1-5 2l-2-2h-4l-2 2a3 3 0 0 1-5-2v-1a4 4 0 0 1 4-4Z'/><path d='M7 11v4M5 13h4'/>",
        ["percent"] = "<circle cx='7' cy='7' r='2'/><circle cx='17' cy='17' r='2'/><path d='M19 5 5 19'/>",
        ["globe"] = "<circle cx='12' cy='12' r='9'/><path d='M3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18'/>",
        ["tag"] = "<path d='M3 12V4h8l10 10-8 8L3 12Z'/><circle cx='7.5' cy='8' r='1'/>",
        ["support"] = "<path d='M4 13v-1a8 8 0 0 1 16 0v1'/><rect x='3' y='13' width='4' height='6' rx='1'/><rect x='17' y='13' width='4' height='6' rx='1'/><path d='M19 19v1a3 3 0 0 1-3 3h-2'/>",
        ["trending"] = "<path d='M3 17 9 11l4 4 8-8'/><path d='M15 7h6v6'/>",
        ["file"] = "<path d='M6 3h8l4 4v14H6V3Z'/><path d='M14 3v5h5'/>",
        ["trophy"] = "<path d='M7 4h10v5a5 5 0 0 1-10 0V4Z'/><path d='M7 6H4v2a3 3 0 0 0 3 3m10-5h3v2a3 3 0 0 1-3 3M12 14v4m-3 3h6'/>",
        ["clock"] = "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>",
        ["trash"] = "<path d='M4 7h16M9 7V4h6v3m3 0-1 14H7L6 7'/>",
        ["edit"] = "<path d='M4 20h4L19 9l-4-4L4 16v4Z'/><path d='m14 6 4 4'/>",
        ["eye"] = "<path d='M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6-10-6-10-6Z'/><circle cx='12' cy='12' r='2.5'/>",
        ["eye-off"] = "<path d='M3 3l18 18'/><path d='M10.6 6.2A10.6 10.6 0 0 1 12 6c6.5 0 10 6 10 6a17 17 0 0 1-3 3.5M6 8.5A17 17 0 0 0 2 12s3.5 6 10 6a10 10 0 0 0 3-.5'/>",
        ["save"] = "<path d='M4 4h13l3 3v13H4V4Z'/><path d='M8 4v5h8V4M8 20v-6h8v6'/>",
        ["arrow-left"] = "<path d='M20 12H4m0 0 5-5m-5 5 5 5'/>",
        ["arrow-up-right"] = "<path d='M7 17 17 7M8 7h9v9'/>",
        ["external"] = "<path d='M14 4h6v6M20 4l-9 9'/><path d='M18 14v6H4V6h6'/>",
        ["refresh"] = "<path d='M20 11a8 8 0 1 0-2 6'/><path d='M20 5v6h-6'/>",
        ["qr"] = "<rect x='3' y='3' width='7' height='7'/><rect x='14' y='3' width='7' height='7'/><rect x='3' y='14' width='7' height='7'/><path d='M14 14h3v3h-3zm7 0v3m-4 4h4v3'/>",
        ["user-x"] = "<circle cx='9' cy='8' r='3.5'/><path d='M3 20c0-3.5 2.7-6 6-6s6 2.5 6 6'/><path d='m17 9 4 4m0-4-4 4'/>",
        ["alert"] = "<path d='M12 4 2 20h20L12 4Z'/><path d='M12 10v4m0 3h.01'/>",
        ["user"] = "<circle cx='12' cy='8' r='3.5'/><path d='M5 20c0-4 3-7 7-7s7 3 7 7'/>",
        ["youtube"] = "<rect x='2' y='5' width='20' height='14' rx='4'/><path d='m10 9 5 3-5 3V9Z' fill='currentColor' stroke='none'/>",
        ["twitter"] = "<path d='M4 4h4l12 16h-4L4 4Z'/><path d='M20 4 4 20'/>",
        ["facebook"] = "<path d='M14 8h3V4h-3a4 4 0 0 0-4 4v3H7v4h3v5h4v-5h3l1-4h-4V8a1 1 0 0 1 1-1Z'/>"
    };

    public static IHtmlContent Icon(string name, string cssClass = "")
    {
        if (!Paths.TryGetValue(name, out var path))
            path = Paths["star"];

        var cls = WebUtility.HtmlEncode(cssClass);
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' class='{cls}' " +
                  "fill='none' stroke='currentColor' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round' " +
                  "aria-hidden='true'>" + path + "</svg>";

        return new HtmlString(svg);
    }
}
