using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

namespace Aad {
// Prefixes route packages to the inventory only. A change requires both an
// exact entry in the local action catalogue and the separate Microsoft mode.
internal static class MicrosoftApps {
    internal const string Keyboard="com.touchtype.swiftkey",Link="com.microsoft.appmanager";
    internal static bool Matches(string p){
        if(String.IsNullOrEmpty(p))return false;
        return p=="com.hihonor.linktowindowsservice"||p.StartsWith("com.microsoft.",StringComparison.OrdinalIgnoreCase)||
            p.StartsWith("com.microsoftsdk.",StringComparison.OrdinalIgnoreCase)||
            p.StartsWith("com.skype.",StringComparison.OrdinalIgnoreCase)||
            p.StartsWith("com.swiftkey.",StringComparison.OrdinalIgnoreCase)||
            p=="com.linkedin.android"||p=="com.touchtype.swiftkey"||p=="com.touchtype.swiftkey.beta";
    }
    internal static bool Allowed(Catalog db,string p){
        // An exact catalogued ID is required. A Microsoft prefix only routes the item.
        return Matches(p)&&db.Names.ContainsKey(p)&&
            !db.Withheld.Contains(p)&&!Catalog.Banned(p)&&!WatchGuard.Known(p);
    }
    internal static string Origin(Scan s,string p){
        return s.SystemApps.Contains(p)?Ui.MsSystem:s.Provisioned.ContainsKey(p)?Ui.MsPreload:Ui.MsOther;
    }
}
internal sealed partial class Engine {
    void InspectMicrosoft(Scan s,HashSet<int> shared,CancellationToken ct){
        s.Microsoft.AddRange(s.Installed.Keys.Where(MicrosoftApps.Matches)
            .OrderBy(p=>Db.Display(p)).ThenBy(p=>p,StringComparer.Ordinal));
        if(s.Microsoft.Count==0)return;
        var keep=s.Microsoft.Any(p=>s.Active(p)&&Db.Browsers.Contains(p))?WebKeep(s,false):null;
        if(keep!=null)s.Protected.UnionWith(keep);
        foreach(string p in s.Microsoft){
            ct.ThrowIfCancellationRequested();
            int uid=s.Installed[p];
            string reason=null;
            if(!s.Active(p)&&!s.DisabledCandidate(p))reason=Ui.MsOff;
            else if(s.Accessory(p))reason=WatchGuard.Known(p)?Ui.WatchProtected:Ui.AccessoryProtected;
            else if(s.Protected.Contains(p)||Catalog.Banned(p))reason=Ui.ProtectedRole;
            else if(uid<10000||uid>=100000||shared.Contains(uid))reason=Ui.ProtectedId;
            else if(Db.Withheld.Contains(p))reason=Ui.Withheld;
            else if(!MicrosoftApps.Allowed(Db,p))reason=Ui.Unverified;
            else if(Db.Browsers.Contains(p)&&keep==null)reason=Ui.NoBrowser;
            else {
                var dump=OptionalRead(s.Device,"dumpsys package "+p);
                if(WatchGuard.Declared(dump)){s.Companions.Add(p);reason=Ui.AccessoryProtected;}
                else if(Sensitive(p,dump)||!ExtraRoleSafe(s.Device,p,dump))reason=Ui.MsSensitive;
                else if(EligibleState(s,p,dump,true)==null||!s.ManualEvidence(p,dump))reason=s.Disabled.Contains(p)?Ui.MsOff:Ui.CheckFailed;
            }
            if(reason==null)s.MicrosoftChoices.Add(p);
            s.MicrosoftInfo[p]=MicrosoftApps.Origin(s,p)+" "+(reason??(Ui.MsCanDisable+" "+s.ManualInfo(p)));
            s.Findings.Add(Db.Display(p)+" ("+p+") — "+s.MicrosoftInfo[p]);
        }
    }
}
}
