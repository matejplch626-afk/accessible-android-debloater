using System;
using System.Linq;
using System.Text;

namespace Aad {
// AAD can verify the package state, but it cannot count ads inside unrelated apps.
internal static class XiaomiAds {
    internal const string Global = "com.miui.msa.global";
    internal const string System = "com.miui.systemAdSolution";
    static readonly string[] services = { Global, System };

    internal static bool Manufacturer(string make) {
        return string.Equals(make, "Xiaomi", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(make, "Redmi", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(make, "POCO", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsService(string package) {
        return package == Global || package == System;
    }

    internal static bool Supported(Scan s, string package) {
        return s.Device.IsXiaomi && IsService(package) && s.SystemApps.Contains(package);
    }

    // Intersect the two IDs with the same vetted list used by the normal batch.
    // Never use the contents of the guide or the checkboxes as command input.
    internal static string[] Targets(Scan s) {
        return services.Where(p => Supported(s,p) && s.Offer(p)).ToArray();
    }

    internal static string Guide(Scan s, Catalog db) {
        if (!s.Device.IsXiaomi) return "";
        var text = new StringBuilder();
        text.AppendLine(s.Device.Label).AppendLine();
        var found = services.Where(p => Supported(s,p)).ToArray();
        if (found.Length == 0) text.AppendLine(Ui.AdsMissing);
        foreach (var p in found) {
            string state = s.Disabled.Contains(p) ? Ui.AdsAlreadyOff :
                s.Offer(p) ? Ui.AdsAvailable : Ui.AdsProtected;
            text.AppendLine(db.Names[p] + " — " + state).AppendLine(p);
        }
        if (Targets(s).Length > 0) text.AppendLine().AppendLine(Ui.AdsScope);
        text.AppendLine().AppendLine(Ui.AdsLimits).AppendLine();
        text.AppendLine(Ui.AdsManual);
        if (s.Active("com.miui.securitycenter") || s.Active("com.miui.cleanmaster"))
            text.AppendLine(Ui.AdsSecurity);
        if (s.Active("com.android.thememanager")) text.AppendLine(Ui.AdsThemes);
        if (s.Active("com.miui.player")) text.AppendLine(Ui.AdsMusic);
        if (s.Active("com.android.providers.downloads.ui")) text.AppendLine(Ui.AdsDownloads);
        if (s.Active("com.mi.globalbrowser") || s.Active("com.android.browser"))
            text.AppendLine(Ui.AdsBrowser);
        text.AppendLine().AppendLine(Ui.AdsRecovery);
        return text.ToString();
    }
}
}
