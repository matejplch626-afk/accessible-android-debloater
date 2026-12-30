using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Aad {
internal sealed partial class Engine {
    static readonly Regex component = new Regex(@"^("+Catalog.NamePattern+@")/[A-Za-z0-9_.$]+\z");
    const string resolve="cmd package resolve-activity --components --user 0 -a ";
    const string viewWeb=resolve+"android.intent.action.VIEW -c android.intent.category.BROWSABLE -d ";
    const string launcherQuery="cmd package query-activities --components --user 0 -a android.intent.action.MAIN -c android.intent.category.LAUNCHER";
    // These are optional sources. A missing or malformed answer must never be treated as permission.
    string OptionalRead(Phone d,string arg){
        var r=adb.Run(d.Prefix+arg);
        return r.Ok && r.Err.Length==0 ? r.Out : "";
    }
    HashSet<string> Launchers(Phone d,bool includeDisabled=false){
        var apps=new HashSet<string>(StringComparer.Ordinal);
        var data=OptionalRead(d,includeDisabled?launcherQuery.Replace("--user","--query-flags 512 --user"):launcherQuery);
        if(data.Length==0)return apps;
        try{ParseComponents(apps,data,"No activities found");}
        catch(PhoneError){apps.Clear();}
        return apps;
    }
    static string ComponentPackage(string value) {
        var m=component.Match(value);
        return m.Success?m.Groups[1].Value:"";
    }
    // A verified, enabled handler is kept even if it is itself in either catalogue.
    HashSet<string> WebKeep(Scan s,bool fresh){
        var d=s.Device;
        var a=OptionalRead(d,viewWeb+"https://example.org");
        var b=OptionalRead(d,viewWeb+"http://example.org");
        var handler=ComponentPackage(a);
        if(handler==""||handler!=ComponentPackage(b)||!s.Active(handler)||
            Regex.IsMatch(a+" "+b,"ResolverActivity|ChooserActivity|IntentForwarder|FallbackActivity",RegexOptions.IgnoreCase))return null;
        string data=OptionalRead(d,"dumpsys webviewupdate");
        var current=Regex.Match(data,@"(?im)^\s*Current WebView package[^:\r\n]*:\s*\(("+Catalog.NamePattern+@"),");
        if(!current.Success)return null;
        var keep=new HashSet<string>(StringComparer.Ordinal){handler,current.Groups[1].Value};
        if(!s.Active(current.Groups[1].Value)||(fresh&&!keep.IsSubsetOf(List(d,"-e ").Keys)))return null;
        return keep;
    }
    // Voice assistants are an exact set. They must be distinct from the current
    // assistant, recogniser, accessibility and TTS providers. No role is changed.
    static bool SameAssistant(string p,string other){
        if(p==other)return true;
        if(p.StartsWith("com.google.android.apps.",StringComparison.Ordinal))
            return other.StartsWith("com.google.android.",StringComparison.Ordinal);
        if(p=="com.heytap.speechassist"||p=="com.coloros.speechassist")
            return other=="com.heytap.speechassist"||other=="com.coloros.speechassist"||other.StartsWith("com.oplus.ovoicemanager",StringComparison.Ordinal);
        if(p.StartsWith("com.huawei.",StringComparison.Ordinal))return other=="com.huawei.hiassistantoversea"||other=="com.huawei.vassistant";
        if(p=="com.samsung.android.bixby.agent")return other.StartsWith("com.samsung.android.bixby",StringComparison.Ordinal);
        return false;
    }
    bool InactiveAssistant(Scan s,string p){
        string other=null;
        foreach(string setting in new[]{"assistant","voice_interaction_service","voice_recognition_service"}){
            string v=OptionalRead(s.Device,"settings --user 0 get secure "+setting);
            if(v=="null")continue;
            if(v.Length==0)return false;
            string current=ComponentPackage(v);
            if(current==""||SameAssistant(p,current))return false;
            if(setting!="voice_recognition_service"&&s.Active(current))other=current;
        }
        var result=OptionalRead(s.Device,resolve+"android.intent.action.ASSIST");
        string resolved=ComponentPackage(result);
        if(result!="No activity found"&&(resolved==""||SameAssistant(p,resolved)))return false;
        return other!=null&&List(s.Device,"-e ").ContainsKey(other);
    }
    bool RoleSafe(Scan s,string p){
        if(Db.Browsers.Contains(p)){
            var keep=WebKeep(s,true);
            if(keep==null||keep.Contains(p))return false;
        }
        if(Catalog.Assistant(p))return InactiveAssistant(s,p);
        if(OemPreloads.OptionalListener(p)&&!InactiveListener(OptionalRead(s.Device,"settings --user 0 get secure enabled_notification_listeners"),p))return false;
        return MicrosoftApps.Matches(p)||ManualRules.Background(p)||(!s.NeedsReview(Db,p)&&!NeedsIcon(s,p))||Launchers(s.Device,s.Disabled.Contains(p)).Contains(p);
    }
    static bool NeedsIcon(Scan s,string p){
        return s.FactoryApk(p)&&p!=RealmePreloads.AmazonService;
    }
    const string instantIntent="com.nearme.instant.quickapp.management -p com.nearme.instant.platform";
    const string instantTarget="com.nearme.instant.platform/.setting.ui.QuickAppManageActivity";
    bool InstantAvailable(Phone d){
        return OptionalRead(d,resolve+instantIntent)==instantTarget;
    }
    public void OpenInstantSettings(Scan s){
        var d=Identify();
        if(!s.InstantSettings||!s.Device.Same(d)||!InstantAvailable(d)||
            !List(d,"-s ").ContainsKey(RealmePreloads.Instant)||!List(d,"-e ").ContainsKey(RealmePreloads.Instant))
            throw new PhoneError(Ui.InstantUnavailable);
        Check(d);
        string response=OptionalRead(d,"am start --user 0 -W -a "+instantIntent);
        if(!Regex.IsMatch(response,@"(?m)^Status: ok\r?$")||
            !Regex.IsMatch(response,@"(?m)^Activity: "+Regex.Escape(instantTarget)+@"\r?$"))
            throw new PhoneError(Ui.InstantUnavailable);
    }
    void Expand(Scan s,CancellationToken ct){
        var pool=s.Offered;
        s.Offered=new List<string>();
        var launchers=pool.Any(p=>NeedsIcon(s,p)||(s.NeedsReview(Db,p)&&!Catalog.Assistant(p))) ?
            Launchers(s.Device) : new HashSet<string>();
        var offIcons=pool.Any(s.Disabled.Contains)?Launchers(s.Device,true):new HashSet<string>();
        var keep=pool.Any(Db.Browsers.Contains)?WebKeep(s,false):null;
        if(keep!=null)s.Protected.UnionWith(keep);
        foreach(var p in pool){
            ct.ThrowIfCancellationRequested();
            if(s.Protected.Contains(p))continue;
            bool assistant=Catalog.Assistant(p), browser=Db.Browsers.Contains(p), review=s.NeedsReview(Db,p);
            if(browser&&keep==null)continue;
            if((NeedsIcon(s,p)||review)&&!assistant&&!ManualRules.Background(p)&&!(s.Disabled.Contains(p)?offIcons:launchers).Contains(p)){
                s.Findings.Add(Db.Display(p)+" ("+p+") — "+Ui.NoIcon);
                continue;
            }
            if(p==RealmePreloads.Instant&&s.SystemApps.Contains(p)){
                s.InstantSettings=InstantAvailable(s.Device);
                if(s.InstantSettings||s.Device.Label.StartsWith("realme RMX5171 ",StringComparison.OrdinalIgnoreCase)){
                    s.Findings.Add(Db.Names[p]+" ("+p+") — "+(s.InstantSettings?Ui.InstantHelp:Ui.InstantUnavailable));
                    continue;
                }
            }
            if(assistant&&!InactiveAssistant(s,p))continue;
            // Some watch apps request the profile without exposing a queryable service.
            // Ad targets have just passed the same manifest check in Before.
            bool inspect=review||browser||Catalog.Social(p)||Catalog.AppMarket(p)||s.FactoryApk(p)||p==RealmePreloads.Magazine||OemPreloads.Theme(p);
            var dump=inspect||!AdCenter.IsService(p)?OptionalRead(s.Device,"dumpsys package "+p):"";
            if(WatchGuard.Declared(dump)){s.Companions.Add(p);continue;}
            if(inspect||!AdCenter.IsService(p)){
                if(EligibleState(s,p,CheckSamsungSetup(s.Device,p,dump))==null||!ExtraRoleSafe(s.Device,p,dump)){
                    if(p!=RealmePreloads.Magazine)s.Findings.Add(Db.Display(p)+" ("+p+") — "+Ui.CheckFailed);
                    if(p==RealmePreloads.Magazine)s.Findings.Add(Db.Names[p]+" ("+p+") — "+
                        (dump.Contains("android.intent.category.HOME")?Ui.HomeGuard:Ui.CheckFailed));
                    continue;
                }
                if(s.FactoryApk(p))s.Findings.Add(Db.Names[p]+" ("+p+") — "+(s.Game(p)?Ui.GameMatch:Ui.PartnerMatch)+Ui.InMain);
                if(OemPreloads.Theme(p))s.Findings.Add(Db.Names[p]+" ("+p+") — "+(review?Ui.InReview:Ui.InMain)+" "+Ui.ThemeWarning);
                if(RealmePreloads.Media(p))s.Findings.Add(Db.Names[p]+" ("+p+") — "+Ui.InReview+" "+(OemPreloads.Video(p)?Ui.VideoWarning:Ui.RecorderWarning));
            }
            if(!s.ManualEvidence(p,dump))continue;
            if(review)s.Review.Add(p);else s.Offered.Add(p);
        }
        foreach(var p in s.Installed.Keys.OrderBy(x=>x,StringComparer.Ordinal)){
            if(MicrosoftApps.Matches(p)||!Db.Names.ContainsKey(p)||(!Db.Browsers.Contains(p)&&!Catalog.Assistant(p)&&!Catalog.Social(p)&&!Catalog.AppMarket(p)))continue;
            string reason=s.Disabled.Contains(p)&&s.CanRemoveSelected(p)?s.ManualInfo(p):!s.Active(p)?Ui.Disabled:s.Protected.Contains(p)?Ui.ProtectedRole:
                s.Offer(p)?Ui.InMain:s.Review.Contains(p)?Ui.InReview:
                !s.SystemApps.Contains(p)&&!s.Provisioned.ContainsKey(p)?Ui.NoPreload:
                Db.Browsers.Contains(p)?Ui.NoBrowser:Catalog.Assistant(p)?Ui.NoAssistant:Ui.CheckFailed;
            if(s.Offer(p)&&s.RealmeSource(p,RealmePreloads.Stub))reason=Ui.FactoryStub+" "+reason;
            s.Findings.Add(Db.Names[p]+" ("+p+") — "+reason);
        }
    }
}
}
