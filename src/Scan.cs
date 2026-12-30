using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Aad {
internal sealed partial class Catalog {
    internal const string NamePattern=@"[A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z0-9_]+)+";
    static readonly Regex words=new Regex(@"talkback|backtalk|sandfly|sreader|talkforward|ferda|accessib|tts|braille|voice|speak|speech|synth|screenreader|espeak|acapela|eloquence|vocalizer|wintalker|rhvoice|svox|cerence|nuance|ivona|cereproc|codefactory|readaloud|texttospeech|blind|jieshuo|commentary|loupe|narrat|nvaccess|magnif|a11y|selecttospeak|soundamplifier|audiblevision",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    public readonly Dictionary<string,string> Names=new Dictionary<string,string>(StringComparer.Ordinal);
    public int Total {get;private set;}
    public int Secondary {get;private set;}
    // Labels for display never grant permission to act on a package.
    readonly Dictionary<string,string> display=new Dictionary<string,string>(StringComparer.Ordinal);
    public string Display(string p) {
        string watch=WatchGuard.Name(p);
        if(watch!=null)return watch;
        string v;
        if(Names.TryGetValue(p,out v)||display.TryGetValue(p,out v))return v;
        return p;
    }
    public readonly HashSet<string> Optional=new HashSet<string>();
    public readonly Dictionary<string,string> Origin=new Dictionary<string,string>();
    // Keep an explicit veto independently of vendor strings, service state and database updates.
    internal const string HuaweiReader = "com.bjbyhd.screenreader_huawei";
    public static bool Banned(string s) {
        return string.Equals(s,HuaweiReader,StringComparison.OrdinalIgnoreCase) ||
            !Regex.IsMatch(s,"^"+NamePattern+@"\z") || (words.IsMatch(s)&&!Assistant(s)) ||
            Regex.IsMatch(s,@"screen[._]reader|text[._]to[._]speech",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    public readonly HashSet<string> ReviewOnly=new HashSet<string>(StringComparer.Ordinal);
    public readonly HashSet<string> Browsers=new HashSet<string>(StringComparer.Ordinal);
    public readonly int DistinctIds,WithSupplements;
    static readonly HashSet<string> assistants=new HashSet<string>(StringComparer.Ordinal) {
        "com.heytap.speechassist","com.coloros.speechassist","com.miui.voiceassist",
        "com.huawei.hiassistantoversea","com.huawei.vassistant","com.samsung.android.bixby.agent",
        "com.transsion.aivoiceassistant","com.zte.assistant","com.vivo.assistant",
        "com.hihonor.assistant","com.google.android.apps.bard","com.onyx.aiassistant",
        "com.google.android.apps.assistant","com.google.android.apps.googleassistant"
    };
    public static bool Assistant(string p){return assistants.Contains(p);}
    public static bool AppMarket(string p){return p=="com.heytap.market"||p=="com.oppo.market";}
    public static bool Social(string p){
        return p.StartsWith("com.facebook.",StringComparison.Ordinal)||p=="com.instagram.android";
    }
    static readonly HashSet<string> browserIds=new HashSet<string>(StringComparer.Ordinal){
        "com.heytap.browser","com.nearme.browser","com.mi.globalbrowser","com.sec.android.app.sbrowser",
        "com.sec.android.app.sbrowser.lite","com.vivo.browser","com.huawei.browser","com.microsoft.emmx",
        "com.tct.android.browser","com.zui.browser","cn.nubia.browser","com.yandex.browser"
    };
    // Do not infer safety from a database recommendation alone. These families
    // are excluded from generic expansion even on phones where they have icons.
    static readonly Regex critical=new Regex(
        @"^com\.android\.|^android\.|bixby|assistant|voicecontrol|phone(manager|master)|identity|antivirus|smartcard"+
        @"|\.eid\b|\.pay\b|codebook|fido|smartlock|auth|coreapp|child|parent|guard|policy|protection|qualityprotect"+
        @"|firewall|face(recognition|unlock)|safecenter|safesdk|\.admin|devicecare|testmode|engineer|apprecover"+
        @"|provision|\.access\b|\.alarm\b|trustzone|securepay|\.find\b|smartvolume|\.dolby|audioaccessory|\.sauhelper"+
        @"|\.oscenter|\.stdsp|\.dirrecord|eyeprotect|\.wearable|\.ocr|\.assistantmenu|hotword|gesture|privacy"+
        @"|screenmagnifier|hearing|soundamplifier|soundpicker|webview|trichrome|permissioncontroller|systemui"+
        @"|framework|launcher|inputmethod|keyboard|settings|setupwizard|accessibility|companiondevicemanager"+
        @"|credential|password|autofill|keyguard|deviceadmin|devicepolicy|provisioning|parental|familylink|supervision"+
        @"|account|authenticat|secure|security|safety|emergency|cellbroadcast|sosservice|backup|restore|findphone"+
        @"|findmy|finddevice|recovery|dialer|telecom|telephony|incall|contacts|messaging|\.mms\b|\.sms\b|camera"+
        @"|soundpicker|audioprocess|soundservice|bluetooth|\.nfc|wallet|payment|encryption|fingerprint|biometric"+
        @"|\.location|\.wifi|\.vpn|update|updater|overlay|\.provider|\.permission|\.ims\b|\.ota\b|\.sim\b|\.gms\b"+
        @"|\.gsf\b|\.vending\b|packageinstaller|documentsui|downloadprovider|accesscontrol|\.ime\b|\.engineermode"+
        @"|\.testmode|\.lockscreen",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex assistiveText=new Regex(
        @"screen[ _-]?reader|text[ _-]?to[ _-]?speech|speech synthesis|voice data|speech engine|accessibility service|talkback|\bTTS\b|braille|visually impaired",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex sensitiveText=new Regex(
        @"password manager|screen lock|anti[- ]?(virus|malware|trojan)|device security|security (service|features|center)|secure payment|parental control|authentication|device admin|hearing aid|emergency (call|service|alert)|smart card|system update|fingerprint|password autofill",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static bool Promotion(string p){
        return Regex.IsMatch(p,@"^com\.(?:aura\.oobe\.[\w.]+|dti\.[\w.]+|ironsource\.appcloud\.oobe(?:\.[\w.]+)?|playphone\.gamestore(?:\.loot)?)\z");
    }
    static string Label(string p,Entry a){
        string label=a==null?null:a.label;
        if(!string.IsNullOrEmpty(label)&&label!=p&&Regex.IsMatch(label,@"^[A-Za-z0-9][A-Za-z0-9 .&'()!+:/_-]{1,60}\z")&&!label.Contains("://"))return label;
        return Ui.OtherApp+" "+p;
    }
    public Catalog(byte[][] overlay=null) {
        var serializer=new JavaScriptSerializer {MaxJsonLength=8000000};
        var source=serializer.Deserialize<Dictionary<string,Entry>>(Files.Load("uad"));
        Total=source.Count;
        var secondary=new Dictionary<string,Entry>(StringComparer.Ordinal);
        foreach(string category in new[]{"aosp","carrier","google","misc","oem"})
            foreach(var e in serializer.Deserialize<Entry[]>(Files.Load("adl."+category)))secondary.Add(e.id,e);
        Secondary=secondary.Count;
        if(Secondary<2000)throw new InvalidDataException(Ui.SecondaryMissing);
        var names=Files.Load("names").Lines().Select(l=>l.Split('|'))
            .ToDictionary(fields=>fields[0],fields=>fields[1],StringComparer.Ordinal);
        var reviewed=new Dictionary<string,string>(StringComparer.Ordinal);
        var play=new HashSet<string>(StringComparer.Ordinal);
        var manualOnly=new HashSet<string>(StringComparer.Ordinal);
        foreach(var line in Files.Load("rules").Lines()){
            if(line.StartsWith("#"))continue;
            string[] row=line.Split('|');
            string label;
            if(!names.TryGetValue(row[0].TrimStart('+','?'),out label)||String.IsNullOrWhiteSpace(label))
                throw new InvalidDataException(Ui.DatabaseMissing);
            foreach(string p in row[1].Split(' ')){
                reviewed.Add(p,label);
                if(row[0].StartsWith("+"))play.Add(p);
                if(row[0].StartsWith("?"))manualOnly.Add(p);
            }
        }
        // Rules supply translations and reviewed defaults, never the outer loop.
        var ids=new HashSet<string>(source.Keys,StringComparer.Ordinal);
        ids.UnionWith(secondary.Keys);
        DistinctIds=ids.Count;
        ids.UnionWith(play);
        ids.UnionWith(manualOnly);
        ids.UnionWith(RealmePreloads.Games.Keys);
        WithSupplements=ids.Count;
        foreach(string p in ids){
            Entry e,a;
            bool u=source.TryGetValue(p,out e), adl=secondary.TryGetValue(p,out a);
            string caption;
            if(names.TryGetValue(p,out caption)||reviewed.TryGetValue(p,out caption))display[p]=caption;
            else if(adl&&Label(p,a)==a.label)display[p]=a.label;
            if(Banned(p)||p.Length>255)continue;
            bool keyboard=p==MicrosoftApps.Keyboard&&u&&e.removal=="Advanced"&&adl&&a.removal=="replace";
            bool optional=OemPreloads.OptionalMedia(p)&&u&&e.removal=="Advanced"&&(!adl||a.removal=="replace"||a.removal=="delete");
            bool theme=OemPreloads.Theme(p)&&u&&e.removal=="Advanced"&&adl&&a.removal=="caution"&&p=="com.samsung.android.themestore";
            bool video=p==RealmePreloads.Video&&u&&e.removal=="Recommended"&&adl&&a.removal=="replace"&&
                a.warning=="Using inbuilt screen recorder you won't be able to open the recorded video from the notification view.";
            if(u&&((e.removal!="Recommended"&&!optional&&!theme&&!keyboard)||e.neededBy==null||e.neededBy.Length!=0))continue;
            if(adl&&((a.removal!="delete"&&a.removal!="replace"&&!theme)||(a.required_by!=null&&a.required_by.Length!=0)||
                (!String.IsNullOrEmpty(a.warning)&&!keyboard&&!video&&p!="com.aura.oobe.samsung"&&p!="com.aura.oobe.samsung.gl")))continue;
            if(!u&&!adl&&!manualOnly.Contains(p)&&!play.Contains(p)&&!RealmePreloads.LocalOnly(p))continue;
            string label;
            bool manual=reviewed.TryGetValue(p,out label);
            if(RealmePreloads.LocalOnly(p))manual=names.TryGetValue(p,out label);
            bool assistant=Assistant(p);
            bool browser=browserIds.Contains(p)||(adl&&a.suggestions=="browsers");
            if(!manual&&!assistant&&critical.IsMatch(p))continue;
            var description=(u?e.description:"")+" "+(adl?a.label+" "+a.description:"");
            if(!manual&&(assistiveText.IsMatch(description)||sensitiveText.IsMatch(description)))continue;
            if(browser)Browsers.Add(p);
            if(manualOnly.Contains(p)||p=="com.google.android.apps.youtube.music"||p==ManualRules.GamePanel||theme||RealmePreloads.Media(p)||assistant||(!manual&&!browser&&!Promotion(p)))ReviewOnly.Add(p);
            if(adl&&a.removal=="replace")Optional.Add(p);
            if(names.ContainsKey(p))label=names[p];
            else if(!manual)label=Promotion(p)?Ui.Promotion:Label(p,a);
            Names.Add(p,label);
            Origin[p]=manualOnly.Contains(p)&&!u&&!adl?Ui.LocalReview:RealmePreloads.LocalOnly(p)?Ui.RealmeOrigin:(u?Ui.UadOrigin+e.removal:adl?Ui.AdlOnly+a.removal:Ui.PlayOrigin)+
                (u&&adl?Ui.AdlOrigin+a.removal:"")+".";
        }
        if(Total<1000||Names.Count<100)throw new InvalidDataException(Ui.DatabaseMissing);
        if(overlay!=null)Overlay(overlay,source,secondary);
    }
    public sealed class Entry {
        public string id {get;set;}
        public string label {get;set;}
        public string suggestions {get;set;}
        public string description {get;set;}
        public string removal {get;set;}
        public string warning {get;set;}
        public string[] required_by {get;set;}
        public string[] dependencies {get;set;}
        public string suppress {get;set;}
        public string[] neededBy {get;set;}
    }
}
internal sealed class Phone {
    public string Serial,Transport,Label,Key,NetworkId,Make;
    public int ApiLevel;
    public bool IsXiaomi,IsRealme;
    // Android 17 restricts per-user removal of system packages to root.
    public bool DisableOnly {get{return ApiLevel>=37;}}
    public bool Same(Phone b){return b!=null&&NetworkId==b.NetworkId&&Serial==b.Serial&&Transport==b.Transport&&Key==b.Key&&ApiLevel==b.ApiLevel;}
    public string Prefix {get{return "-t "+Transport+" shell ";}}
}
internal sealed partial class Scan {
    public Phone Device;
    public bool PictorialOffHint;
    internal readonly HashSet<string> Companions=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    internal bool Accessory(string p){return WatchGuard.Known(p)||Companions.Contains(p);}
    public HashSet<string> SystemApps,Disabled,Protected;
    public HashSet<string> SystemCopies=new HashSet<string>(StringComparer.Ordinal);
    public Dictionary<string,string> Provisioned=new Dictionary<string,string>();
    public Dictionary<string,int> Installed;
    public List<string> Offered;
    public readonly List<string> Review=new List<string>();
    internal readonly List<string> Microsoft=new List<string>();
    internal readonly HashSet<string> MicrosoftChoices=new HashSet<string>(StringComparer.Ordinal);
    internal readonly Dictionary<string,string> MicrosoftInfo=new Dictionary<string,string>(StringComparer.Ordinal);
    public readonly List<string> Findings=new List<string>();
    public bool RealmeSource(string p,string prefix){
        string origin;
        return Provisioned.TryGetValue(p,out origin)&&origin.StartsWith(prefix,StringComparison.Ordinal);
    }
    public bool InstantSettings;
    public bool Game(string p){return RealmeSource(p,RealmePreloads.Game);}
    public bool Partner(string p){return RealmeSource(p,RealmePreloads.Partner);}
    public bool FactoryApk(string p){return Partner(p)||Game(p);}
    public bool NeedsReview(Catalog db,string p){return Disabled.Contains(p)||db.ReviewOnly.Contains(p)||RealmeSource(p,RealmePreloads.Other);}
    public bool Available(string p){return Offer(p)||Review.Contains(p)||MicrosoftChoices.Contains(p);}
    public bool Offer(string p){return Offered.Contains(p);}
    public bool Active(string p){return Installed.ContainsKey(p)&&!Disabled.Contains(p);}
    // An application disabled explicitly by a user may be removed without starting it.
    internal readonly Dictionary<string,string> Versions=new Dictionary<string,string>();
    internal bool DisabledCandidate(string p){
        return Disabled.Contains(p)&&!Device.DisableOnly&&!AdCenter.IsService(p)&&
            (SystemApps.Contains(p)?SystemCopies.Contains(p):Provisioned.ContainsKey(p)||MicrosoftApps.Matches(p));
    }
    internal static string ExactVersion(string dump){
        var m=Regex.Matches(dump,@"(?m)^[ \t]*versionCode=([1-9][0-9]{0,17})(?:[ \t]|\r?$)");
        return m.Count==1?m[0].Groups[1].Value:null;
    }
    internal bool ManualEvidence(string p,string dump){
        if(!Device.DisableOnly)RecordErasure(p,dump);
        if(!SystemApps.Contains(p)&&!Device.DisableOnly){
            string v=ExactVersion(dump);
            if(v!=null)Versions[p]=v;
            else if(Disabled.Contains(p))return false;
        }
        return true;
    }
    internal string ManualInfo(string p){
        if(!CanRemoveSelected(p))return Ui.ManualOff;
        return (Disabled.Contains(p)?Ui.DisabledRemove:SystemApps.Contains(p)?Ui.ManualBoth:Ui.ManualNoCopy)+
            (SystemApps.Contains(p)?"":" "+Ui.NoCopyWarning);
    }
    internal bool SameRemoval(Scan live,string p){
        return CanRemoveSelected(p)&&live.CanRemoveSelected(p)&&Installed[p]==live.Installed[p]&&
            Active(p)==live.Active(p)&&SystemApps.Contains(p)==live.SystemApps.Contains(p)&&
            (SystemApps.Contains(p)||Versions[p]==live.Versions[p])&&
            Provisioned.ContainsKey(p)==live.Provisioned.ContainsKey(p)&&
            (!Provisioned.ContainsKey(p)||Provisioned[p]==live.Provisioned[p]);
    }
    internal bool CanRemoveSelected(string p){
        return !Device.DisableOnly && Available(p) &&
            !Protected.Contains(p)&&!Accessory(p)&&!Catalog.Banned(p)&&!AdCenter.IsService(p)&&
            Installed.ContainsKey(p)&&(SystemApps.Contains(p)?SystemCopies.Contains(p):
                (Provisioned.ContainsKey(p)||MicrosoftApps.Matches(p))&&Versions.ContainsKey(p));
    }
    public bool DisableOnly(string p){
        if(MicrosoftApps.Matches(p)||Review.Contains(p))return !CanRemoveSelected(p);
        return Device.DisableOnly||AdCenter.IsService(p)||(!SystemApps.Contains(p)&&!FactoryApk(p));
    }
    public bool DefaultDisable(string p){return Review.Contains(p)||MicrosoftChoices.Contains(p)||DisableOnly(p);}
}
internal sealed partial class Engine {
    readonly IAdb adb;
    public Catalog Db {get;private set;}
    internal void UseCatalog(Catalog db){Db=db;}
    public Engine(IAdb bridge,Catalog db){adb=bridge;Db=db;}
    static string Read(Result r,string context,bool allowEmpty=false) {
        if(!r.Ok||(!allowEmpty&&r.Out.Length==0))
            throw new PhoneError(context+" "+(r.Details.Length==0?Ui.NoReply:r.Details));
        return r.Out;
    }
    string Shell(Phone d,string arg,bool empty=false){
        return Read(adb.Run(d.Prefix+arg),Ui.MissingData,empty);
    }
    Phone Connected(){
        if(IsWifi)return Wireless.Read(adb,address,bound);
        var lines=Read(adb.Run("devices -l"),Ui.AdbFailed).Lines();
        if(lines.Length==0||!lines[0].StartsWith("List of devices attached"))throw new PhoneError(Ui.DeviceListError);
        if(lines.Length==1)throw new PhoneError(Ui.NoPhone);
        if(lines.Length!=2)throw new PhoneError(Ui.ManyPhones);
        var parts=Regex.Split(lines[1],@"\s+");
        if(parts.Length<2)throw new PhoneError(Ui.BadReply);
        if(parts[1]=="unauthorized"||parts[1]=="authorizing")throw new PhoneError(Ui.Unauthorised);
        if(parts[1]!="device")throw new PhoneError(Ui.Offline);
        Match m=Regex.Match(lines[1],@"\btransport_id:(\d+)(?:\s|$)");
        if(!m.Success||!Regex.IsMatch(parts[0],@"^[A-Za-z0-9._-]{2,128}$")||parts[0].StartsWith("emulator-")||
            Regex.IsMatch(parts[0],@"^0+$|^unknown$|^0123456789ABCDEF$",RegexOptions.IgnoreCase)||
            Read(adb.Run("-d get-serialno"),Ui.UsbOnly)!=parts[0])
            throw new PhoneError(Ui.AmbiguousPhone);
        return new Phone{Serial=parts[0],Transport=m.Groups[1].Value};
    }
    void Owner(Phone d){
        if(Shell(d,"am get-current-user")!="0")throw new PhoneError(Ui.PrimaryOnly);
    }
    int ReadApi(Phone d){
        int api;
        if(!Int32.TryParse(Shell(d,"getprop ro.build.version.sdk"),out api))
            throw new PhoneError(Ui.UnknownAndroid);
        if(api<28)throw new PhoneError(Ui.Unsupported);
        return api;
    }
    Phone Identify(){
        Phone d=Connected();Owner(d);
        d.ApiLevel=ReadApi(d);
        if(Shell(d,"getprop sys.boot_completed")!="1"||Shell(d,"settings --user 0 get secure user_setup_complete")!="1")
            throw new PhoneError(Ui.FinishSetup);
        string make=Shell(d,"getprop ro.product.manufacturer").SubstringSafe(40);
        d.Make=make.ToLowerInvariant();
        d.IsXiaomi=XiaomiAds.Manufacturer(make);
        d.IsRealme=String.Equals(make,"realme",StringComparison.OrdinalIgnoreCase);
        string model=Shell(d,"getprop ro.product.model").SubstringSafe(64);
        d.Label=(model.StartsWith(make,StringComparison.OrdinalIgnoreCase)?model:make+" "+model)+"  ·  Android "+Shell(d,"getprop ro.build.version.release").SubstringSafe(16);
        // Keep the 1.0 recovery key stable across Android updates.
        if(d.NetworkId!=null)d.Label+="  ·  Wi-Fi";
        d.Key=Files.Id(d.Serial+"\n"+make+"\n"+model+"\n0");
        return d;
    }
    void Check(Phone d){
        Phone live=Connected();
        if(live.Transport!=d.Transport||live.Serial!=d.Serial||live.NetworkId!=d.NetworkId)throw new PhoneError(Ui.ConnectionChanged);
        Owner(d);
        if(ReadApi(d)!=d.ApiLevel)throw new PhoneError(Ui.VersionChanged);
    }
    static readonly Regex package=new Regex(@"^package:(?<name>[a-zA-Z0-9_.]+)(?:\s+uid:(?<uid>\d+))?$");
    Dictionary<string,int> List(Phone d,string flags,bool empty=false) {
        string s=Shell(d,"pm list packages "+flags+"--user 0",empty);
        var map=new Dictionary<string,int>(StringComparer.Ordinal);
        foreach(var l in s.Lines()){
            var m=package.Match(l);int uid=0;
            if(!m.Success||map.ContainsKey(m.Groups["name"].Value)||
                (flags.Contains("-U")&&!Int32.TryParse(m.Groups["uid"].Value,out uid)))
                throw new PhoneError(Ui.PackageError);
            map[m.Groups["name"].Value]=uid;
        }
        if(!empty&&!map.ContainsKey("android"))throw new PhoneError(Ui.PartialSystemList);
        return map;
    }
    // A successful exit code alone cannot distinguish an empty list from a cut-off reply.
    // A package must be either enabled or disabled, and only if installed for user 0.
    static void CheckState(bool installed, bool enabled, bool disabled) {
        if ((enabled && disabled) || installed != (enabled || disabled))
            throw new PhoneError(Ui.StateMismatch);
    }

    void VerifyInventory(Scan s) {
        var enabled = List(s.Device, "-e ");
        foreach (var name in s.Installed.Keys)
            CheckState(true, enabled.ContainsKey(name), s.Disabled.Contains(name));
        if (enabled.Keys.Any(p => !s.Installed.ContainsKey(p)) ||
            s.Disabled.Any(p => !s.Installed.ContainsKey(p)) ||
            s.SystemApps.Any(p => !s.Installed.ContainsKey(p)))
            throw new PhoneError(Ui.InventoryChanged);
    }
    static void ParseComponents(HashSet<string> locked,string data,string none) {
        if(data==none)return;
        foreach(string row in data.Lines()){
            var m=Regex.Match(row,@"^([a-zA-Z0-9_.]+)/[a-zA-Z0-9_.$]+$");
            if(!m.Success)throw new PhoneError(Ui.IncompleteServices);
            locked.Add(m.Groups[1].Value);
        }
    }
    internal static bool InactiveListener(string enabled,string packageName){
        if(enabled=="null")return true;
        return enabled.Length>0&&enabled.Split(':').All(x=>component.IsMatch(x)&&!String.Equals(ComponentPackage(x),packageName,StringComparison.OrdinalIgnoreCase));
    }
    HashSet<string> Safety(Phone d,CancellationToken ct) {
        var locked=new HashSet<string>(StringComparer.OrdinalIgnoreCase){Catalog.HuaweiReader};
        foreach(string action in new[]{"android.accessibilityservice.AccessibilityService","android.intent.action.TTS_SERVICE","android.view.InputMethod","android.speech.RecognitionService","android.service.notification.NotificationListenerService"}){
            ct.ThrowIfCancellationRequested();
            string services=Shell(d,"cmd package query-services --components --query-flags 512 --user 0 -a "+action);
            if(action=="android.service.notification.NotificationListenerService"){
                var listeners=new HashSet<string>(StringComparer.Ordinal);
                ParseComponents(listeners,services,"No services found");
                string enabled=OptionalRead(d,"settings --user 0 get secure enabled_notification_listeners");
                foreach(string p in listeners){
                    // Nothing here can unprotect a previous accessibility or speech provider.
                    if(!OemPreloads.OptionalListener(p)||!InactiveListener(enabled,p)||
                        (p==RealmePreloads.Theme&&services.Lines().Any(l=>l.StartsWith(p+"/",StringComparison.Ordinal)&&l!=p+"/"+RealmePreloads.ThemeListener)))locked.Add(p);
                }
            }else if(action=="android.accessibilityservice.AccessibilityService"||action=="android.view.InputMethod"){
                // Only known, non-reader components can qualify. Active services remain locked below.
                var providers=new HashSet<string>(StringComparer.Ordinal);
                ParseComponents(providers,services,"No services found");
                foreach(var id in providers)
                    if(!ManualRules.IsOptionalService(action,id,services))locked.Add(id);
            }else ParseComponents(locked,services,"No services found");
        }
        foreach(string action in new[]{"android.speech.tts.engine.INSTALL_TTS_DATA","android.speech.tts.engine.CHECK_TTS_DATA","android.speech.tts.engine.GET_SAMPLE_TEXT"}){
            ct.ThrowIfCancellationRequested();
            var activities=Shell(d,"cmd package query-activities --components --query-flags 512 --user 0 -a "+action);
            ParseComponents(locked,activities,"No activities found");
        }
        foreach(string setting in new[]{"enabled_accessibility_services","tts_default_synth","default_input_method","accessibility_shortcut_target_service","voice_interaction_service","assistant","voice_recognition_service","enabled_notification_listeners"}){
            ct.ThrowIfCancellationRequested();
            string v=Shell(d,"settings --user 0 get secure "+setting,true);
            if(Regex.IsMatch(v,@"(?i)exception|permission denial|not allowed|access denied"))throw new PhoneError(Ui.AccessibilityError);
            foreach(Match m in Regex.Matches(v,Catalog.NamePattern))locked.Add(m.Value);
        }
        foreach(string intent in new[]{"android.intent.action.MAIN -c android.intent.category.HOME","android.intent.action.VIEW -d https://example.org","android.intent.action.DIAL","android.intent.action.SENDTO -d smsto:","android.media.action.IMAGE_CAPTURE"}){
            ct.ThrowIfCancellationRequested();
            var activity=Shell(d,"cmd package resolve-activity --components --user 0 -a "+intent);
            ParseComponents(locked,activity,"No activity found");
        }
        return locked;
    }
    // Do not infer provenance from the app's brand or the mere presence of a store.
    static readonly HashSet<string> Stores=new HashSet<string>{
        "com.android.vending","com.sec.android.app.samsungapps","com.heytap.market","com.oppo.market","com.xiaomi.mipicks",
        "com.huawei.appmarket","com.hihonor.appmarket","com.vivo.appstore","com.xiaomi.market","com.oneplus.store"};
    internal static bool IsPreload(string dump,string p,bool isDistributor){
        if(!dump.Contains("Package ["+p+"]")||Sensitive(p,dump))return false;
        // AOSP prints installReason either on the user row or on its next line.
        var m=Regex.Match(dump,@"(?m)^[ \t]*User 0:(?<user>[^\r\n]*)(?:\r?\n[ \t]*(?<why>installReason=\d+))?");
        if(!m.Success||!m.Value.Contains("installed=true")||Regex.IsMatch(m.Value,@"\b(hidden|quarantined|suspended|instant)=true\b"))return false;
        var reason=Regex.Match(m.Value,@"\binstallReason=(\d+)\b");
        if(reason.Success&&reason.Groups[1].Value!="0")return reason.Groups[1].Value=="3";
        return isDistributor||Regex.IsMatch(m.Value,@"\bvirtual=true\b");
    }
    Dictionary<string,string> Partners(Phone d,HashSet<string> factory,CancellationToken ct,string only=null){
        var result=new Dictionary<string,string>();
        FactoryApps(d,factory,result,ct,only);
        var trusted=new HashSet<string>(factory.Where(p=>Regex.IsMatch(p,@"^(?:com\.aura\.oobe\.[A-Za-z0-9._]+|com\.dti\.(?:[a-z]+|lenovo\.tablet)|com\.ironsource\.appcloud\.oobe(?:\.[a-z]+)?|com\.sec\.android\.preloadinstaller|com\.samsung\.preloadapp|com\.inmobi\.installer|com\.applovin\.array\.apphub\.vincere|com\.tct\.tctsmartapprecommend)$")));
        if(trusted.Count==0&&!factory.Overlaps(Stores))return result;
        var response=adb.Run(d.Prefix+"pm list packages -i --user 0");
        if(!response.Ok)return result;
        foreach(string row in response.Out.Lines()){
            ct.ThrowIfCancellationRequested();
            var pair=Regex.Match(row,@"^package:([a-zA-Z0-9_.]+)\s+installer=([a-zA-Z0-9_.]+)$");
            if(!pair.Success)continue;
            string p=pair.Groups[1].Value, installer=pair.Groups[2].Value;
            if(result.ContainsKey(p)){
                if(installer!="null")result.Remove(p);
                continue;
            }
            if((only!=null&&only!=p)||!Db.Names.ContainsKey(p)||factory.Contains(p)||!factory.Contains(installer))continue;
            if(XiaomiAds.IsService(p))continue;
            bool vendor=trusted.Contains(installer);
            if(!vendor&&!Stores.Contains(installer))continue;
            var dump=adb.Run(d.Prefix+"dumpsys package "+p);
            if(dump.Ok&&IsPreload(dump.Out,p,vendor))result[p]=installer;
        }
        return result;
    }
    public Scan Inspect(CancellationToken ct,Action<string> progress) {
        ct.ThrowIfCancellationRequested();Phone d=Identify();
        progress(d.Label+Ui.ReadingApps);
        var s=new Scan{Device=d,Installed=List(d,"-U "),SystemApps=new HashSet<string>(List(d,"-s ").Keys),Disabled=new HashSet<string>(List(d,"-d ",true).Keys)};
        ct.ThrowIfCancellationRequested();
        VerifyInventory(s);
        s.SystemCopies=new HashSet<string>(List(d,"-s -u ").Keys,StringComparer.Ordinal);
        progress(Ui.CheckingSpeech);
        s.Protected=Safety(d,ct);
        // Read service components only. No Bluetooth addresses, paired device names or account data.
        // A generic companion is only a hint to check for an actual watch profile.
        var companions=OptionalRead(d,"cmd package query-services --components --query-flags 512 --user 0 -a "+WatchGuard.CompanionAction);
        foreach(string row in companions.Lines()){
            string p=ComponentPackage(row);
            ct.ThrowIfCancellationRequested();
            if(p.Length>0&&s.Installed.ContainsKey(p)&&!s.Accessory(p)&&
                WatchGuard.Declared(OptionalRead(d,"dumpsys package "+p)))s.Companions.Add(p);
        }
        var shared=new HashSet<int>(s.Installed.Values.GroupBy(uid=>uid).Where(g=>g.Count()>1).Select(g=>g.Key));
        progress(Ui.Comparing);
        s.Provisioned=Partners(d,s.SystemApps,ct);
        s.Offered=Db.Names.Keys.Where(p=>!Db.Withheld.Contains(p)&&(s.SystemApps.Contains(p)||s.Provisioned.ContainsKey(p))&&(s.Active(p)||s.DisabledCandidate(p))&&!s.Protected.Contains(p)&&
              (!RealmePreloads.LocalOnly(p)||s.Game(p)||s.RealmeSource(p,RealmePreloads.Other))&&
            (!AdCenter.IsService(p)||AdCenter.Supported(s,p))&&
            !MicrosoftApps.Matches(p)&&!s.Accessory(p)&&!Catalog.Banned(p)&&s.Installed[p]>=10000&&s.Installed[p]<100000&&!shared.Contains(s.Installed[p]))
            .OrderBy(p=>Db.Names[p]).ThenBy(p=>p).ToList();
        foreach(var service in AdCenter.Targets(s)){
            ct.ThrowIfCancellationRequested();
            if(Before(s,service)==null)s.Offered.Remove(service);
        }
        Expand(s,ct);
        InspectMicrosoft(s,shared,ct);
        InspectErasure(s,ct);
        // A vendor hint, never a package state or an instruction to modify the setting.
        if(d.IsRealme&&s.SystemApps.Contains(RealmePreloads.Magazine)&&s.Active(RealmePreloads.Magazine))
            s.PictorialOffHint=OptionalRead(d,"settings --user 0 get system pictorial_enable")=="0";
        ct.ThrowIfCancellationRequested();Check(d);
        return s;
    }
}
}
