using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Aad {
// A promotion installer is not an ad blocker. Only fixed IDs on an exact OEM match
// can be offered here. Neither downloaded lists nor UI strings authorise a write.
internal static class AdCenter {
    internal const string Opos="com.opos.ads", Moto="com.aura.oobe.motorola",
        MotoDti="com.dti.motorola", Cloud="com.aura.oobe.samsung",
        CloudGl="com.aura.oobe.samsung.gl", SamsungDti="com.dti.samsung";
    internal const string Galaxy="com.sec.android.app.samsungapps", Weather="com.sec.android.daemonapp",
        Glance="com.glance.internet", VivoMagazine="com.vivo.magazine";
    static readonly string[] moto={Moto,MotoDti}, samsung={Cloud,CloudGl,SamsungDti},
        oppo={Opos}, none=new string[0];

    internal static bool Visible(Phone d){
        return d.IsXiaomi||d.Make=="motorola"||d.Make=="samsung"||d.Make=="realme"||
            d.Make=="oppo"||d.Make=="vivo";
    }
    static string[] Services(Phone d){
        switch(d.Make){
            case "motorola": return moto;
            case "samsung": return samsung;
            case "oppo": case "realme": return oppo;
            default: return none;
        }
    }
    internal static bool IsService(string p){
        return XiaomiAds.IsService(p)||oppo.Contains(p)||samsung.Contains(p)||moto.Contains(p);
    }
    internal static bool Supported(Scan s,string p){
        return XiaomiAds.Supported(s,p)||(Services(s.Device).Contains(p)&&s.SystemApps.Contains(p));
    }
    internal static string[] Targets(Scan s){
        if(s.Device.IsXiaomi)return XiaomiAds.Targets(s);
        return Services(s.Device).Where(p=>Supported(s,p)&&s.Offer(p)).ToArray();
    }
    // Never let an empty, stale or unrelated selection turn into "all".
    internal static string[] Selection(Scan s,IEnumerable<string> check){
        var valid=Targets(s);
        if(check==null)return valid;
        var ids=check.Distinct().ToArray();
        return ids.All(p=>valid.Contains(p))?ids:none;
    }
    internal static string Label(string p,Catalog db){
        switch(p){
            case Moto: return "MotoApps (Aura)";
            case Cloud: case CloudGl: return "AppCloud (Aura)";
            case SamsungDti: case MotoDti: return "Digital Turbine";
            default: return db.Names[p];
        }
    }
    // These are destinations for a settings screen only. No package in this list
    // can become an ad target, even when it also occurs in the general catalogue.
    internal static Dictionary<string,string> Apps(Scan s){
        var map=new Dictionary<string,string>();
        switch(s.Device.Make){
            case "samsung":
                map[Galaxy]="Galaxy Store"; map[Weather]=Ui.AdWeatherName; break;
            case "motorola":
                map[Glance]="Glance"; break;
            case "realme": case "oppo":
                map["com.heytap.market"]="App Market"; map["com.oppo.market"]="App Market";
                map[RealmePreloads.Magazine]=Ui.AdMagazineName; map[Glance]="Glance";
                map["com.oplus.themestore"]=Ui.AdThemesName; map["com.oplus.games"]=Ui.AdGamesName;
                map["com.nearme.gamecenter"]="Game Center"; break;
            case "vivo":
                map["com.vivo.appstore"]="V-Appstore"; map[VivoMagazine]=Ui.AdMagazineName; break;
        }
        if(s.Device.IsXiaomi){
            map["com.xiaomi.mipicks"]="GetApps"; map["com.xiaomi.market"]="Mi App Store";
            map["com.android.thememanager"]=Ui.AdThemesName;
            map["com.miui.player"]="Mi Music"; map["com.mi.globalbrowser"]="Mi Browser";
        }
        return map.Where(a=>s.SystemApps.Contains(a.Key)&&s.Installed.ContainsKey(a.Key))
                  .ToDictionary(a=>a.Key,a=>a.Value);
    }
    internal static bool CanOpen(Scan s,string p){
        return p!=null&&Apps(s).ContainsKey(p)&&s.Active(p)&&!s.Protected.Contains(p)&&!s.Accessory(p)&&
            s.Installed[p]>=10000&&s.Installed[p]<100000&&s.Installed.Values.Count(v=>v==s.Installed[p])==1;
    }
    internal static string Guide(Scan s,Catalog db){
        if(!Visible(s.Device))return "";
        var text=new StringBuilder();
        if(s.Device.IsXiaomi) text.AppendLine(XiaomiAds.Guide(s,db));
        else {
            text.AppendLine(s.Device.Label).AppendLine();
            var present=Services(s.Device).Where(p=>Supported(s,p)).ToArray();
            if(present.Length==0)text.AppendLine(Ui.AdsMissing);
            foreach(string p in present){
                string state=s.Disabled.Contains(p)?Ui.AdsAlreadyOff:s.Offer(p)?Ui.AdsAvailable:Ui.AdsProtected;
                text.AppendLine(Label(p,db)+". "+state).AppendLine(p);
            }
            if(present.Any(p=>p!=Opos))text.AppendLine(Ui.AdInstallers);
            if(Targets(s).Length>0)text.AppendLine().AppendLine(Ui.AdsScope);
            text.AppendLine().AppendLine(Ui.AdsLimits);
        }
        var apps=Apps(s);
        if(apps.Count>0){
            text.AppendLine().AppendLine(Ui.AdOther);
            foreach(var a in apps)
                text.AppendLine(a.Value+". "+(s.Active(a.Key)?Ui.AdAppPresent:Ui.AdsAlreadyOff));
        }
        text.AppendLine();
        switch(s.Device.Make){
            case "motorola": text.AppendLine(Ui.AdMotoGuide);break;
            case "samsung":
                if(s.Active(Galaxy)&&apps.ContainsKey(Galaxy))text.AppendLine(Ui.AdGalaxyGuide);
                if(s.Active(Weather)&&apps.ContainsKey(Weather))text.AppendLine(Ui.AdWeatherGuide);
                text.AppendLine(Ui.AdSamsungGuide); break;
            case "realme": case "oppo":
                text.AppendLine(Ui.AdColorGuide);
                if(s.Active(RealmePreloads.Magazine)&&apps.ContainsKey(RealmePreloads.Magazine)){
                    text.AppendLine(Ui.AdPictorialGuide);
                    if(s.PictorialOffHint)text.AppendLine(Ui.AdPictorialOff);
                }
                break;
            case "vivo": text.AppendLine(Ui.AdVivoGuide); break;
        }
        text.AppendLine(Ui.AdChannels);
        if(!s.Device.IsXiaomi)text.AppendLine(Ui.AdsRecovery);
        return text.ToString();
    }
}

internal sealed partial class Engine {
    // On the Galaxy A34 AppCloud declares exactly one post-setup HOME filter.
    // Only that particular filter is exempt from the HOME veto. AAD still checks
    // the real home, other protected roles, device identity and the package UID.
    const string homeIntent="android.intent.action.MAIN -c android.intent.category.HOME";
    const string oneUiHome="com.sec.android.app.launcher/.activities.LauncherActivity";
    const string postSetup=AdCenter.CloudGl+"/com.ironsource.appmanager.ui.activities.LauncherPostOOBEActivity";
    static readonly Regex setupFilter=new Regex(
        @"(?m)^[ \t]*[a-fA-F0-9]+ "+Regex.Escape(postSetup)+@" filter [a-fA-F0-9]+[ \t]*\r?\n"+
        @"[ \t]+Action: ""android\.intent\.action\.MAIN""[ \t]*\r?\n"+
        @"[ \t]+Category: ""android\.intent\.category\.DEFAULT""[ \t]*\r?\n"+
        @"[ \t]+Category: ""android\.intent\.category\.HOME""[ \t]*\r?$");
    string CheckSamsungSetup(Phone d,string p,string dump){
        if(p!=AdCenter.CloudGl||d.Make!="samsung"||!setupFilter.IsMatch(dump))return dump;
        if(!Regex.IsMatch(dump,@"(?im)^\s*(pkgFlags|flags)=\[[^\]\r\n]*\bSYSTEM\b")||
           OptionalRead(d,"settings get global device_provisioned")!="1"||
           OptionalRead(d,"settings --user 0 get secure user_setup_complete")!="1"||
           OptionalRead(d,"cmd package query-activities --components --query-flags 512 --user 0 -a "+homeIntent+" -p "+p)!=postSetup||
           OptionalRead(d,resolve+homeIntent)!=oneUiHome)return dump;
        // A second HOME declaration or another sensitive service still blocks the operation.
        return setupFilter.Replace(dump,"",1);
    }
    public void OpenAdNotifications(Scan previous,string p){
        if(!AdCenter.CanOpen(previous,p))throw new PhoneError(Ui.SettingsFailed);
        var d=Identify();
        if(!previous.Device.Same(d))throw new PhoneError(Ui.PhoneChanged);
        var apps=List(d,"-U ");
        var system=List(d,"-s ");
        if(!apps.ContainsKey(p)||apps[p]!=previous.Installed[p]||apps.Values.Count(x=>x==apps[p])!=1||
           !system.ContainsKey(p)||!system.ContainsKey("com.android.settings")||!List(d,"-e ").ContainsKey(p)||
           Safety(d,System.Threading.CancellationToken.None).Contains(p))throw new PhoneError(Ui.SettingsFailed);
        string intent="android.settings.APP_NOTIFICATION_SETTINGS --es android.provider.extra.APP_PACKAGE "+p+" -p com.android.settings";
        if(ComponentPackage(OptionalRead(d,resolve+intent))!="com.android.settings")throw new PhoneError(Ui.SettingsFailed);
        Check(d);
        string response=OptionalRead(d,"am start --user 0 -W -a "+intent);
        if(!Regex.IsMatch(response,@"(?m)^Status: ok\r?$")||
           !Regex.IsMatch(response,@"(?m)^Activity: com\.android\.settings/"))throw new PhoneError(Ui.SettingsFailed);
    }
}
}
