using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;

namespace Aad {
internal sealed class Fake:IAdb {
    public string Serial="RTEST829",Transport="41",State="device",Model="RMX-Test",Vendor="realme",User="0",Setup="1",Api="36",Release="16";
    public string Access="com.google.android.marvin.talkback/.Reader",Tts="com.google.android.tts/.Output",TtsData="No activities found",DefaultVoice="com.google.android.tts",DefaultHome="com.android.launcher/.Home";
    public bool Many,Invisible,Unplug,FailRestore,Corrupt,RootOnly;
    public Action<string> After;
    public Func<string,Result> Override;
    public readonly Dictionary<string,int> Apps=new Dictionary<string,int>();
    public readonly Dictionary<string,string> Source=new Dictionary<string,string>();
    public readonly HashSet<string> Explicit=new HashSet<string>();
    public readonly HashSet<string> SystemSet=new HashSet<string>(),Disabled=new HashSet<string>(),Removed=new HashSet<string>(),FailDelete=new HashSet<string>(),FailOff=new HashSet<string>(),Policy=new HashSet<string>(),HiddenService=new HashSet<string>(),FakeSuccess=new HashSet<string>();
    public readonly List<string> Writes=new List<string>();
    public void Add(string p,bool factory=true,int uid=0){Apps[p]=uid==0?10010+Apps.Count:uid;if(factory)SystemSet.Add(p);}
    public Fake(params string[] ids){
        Add("android",true,1000);Add("com.android.launcher");Add("com.google.android.marvin.talkback");Add("com.google.android.tts");
        foreach(string p in ids)Add(p);
    }
    static Result R(string text){return new Result(0,text);}
    public Result Run(string line) {
        if(Invisible&&line=="devices -l")return R("List of devices attached\r\n");
        if(line=="devices -l")return R("List of devices attached\n"+Serial+" "+State+" product:X transport_id:"+Transport+(Many?"\nB234 device transport_id:5":""));
        if(line=="-d get-serialno")return R(Serial);
        var pre="-t "+Transport+" shell ";
        if(!line.StartsWith(pre))return new Result(1,"","wrong transport");
        var c=line.Substring(pre.Length);string p=c.Split(' ').Last();
        if(Override!=null){
            var answer=Override(c);
            if(answer!=null)return answer;
        }
        if(c=="am get-current-user")return R(User);
        if(c=="getprop ro.build.version.sdk")return R(Api);
        if(c=="getprop sys.boot_completed")return R("1");
        if(c=="getprop ro.product.manufacturer")return R(Vendor);
        if(c=="getprop ro.product.model")return R(Model);
        if(c=="getprop ro.build.version.release")return R(Release);
        if(c=="settings --user 0 get system pictorial_enable")return R("null");
        if(c=="cmd package query-activities --components --user 0 -a android.intent.action.MAIN -c android.intent.category.LAUNCHER")return R("No activities found");
        if(c.StartsWith("settings --user 0 get secure "))return R(p=="user_setup_complete"?Setup:p=="tts_default_synth"?DefaultVoice:"null");
        if(c.StartsWith("cmd package query-services --components --query-flags 512 --user 0 -a "))return R(p.EndsWith("AccessibilityService")?Access:p.EndsWith("TTS_SERVICE")?Tts:"No services found");
        if(c.StartsWith("cmd package query-activities --components --query-flags 512 --user 0 -a "))return R(TtsData);
        if(c.StartsWith("cmd package resolve-activity --components --user 0 -a "))return R(p.EndsWith(".HOME")?DefaultHome:"No activity found");
        if(c.StartsWith("pm list packages ")&&c.EndsWith("--user 0")){
            if(Unplug)throw new PhoneError("Disconnected");
            if(Corrupt)return R("package:com.test uid:malformed");
            return R(string.Join("\r\n",Apps.Keys.Where(x=>(!Removed.Contains(x)||c.Contains(" -u "))&&
              (!c.Contains(" -s ")||SystemSet.Contains(x))&&(!c.Contains(" -d ")||Disabled.Contains(x))&&
              (!c.Contains(" -e ")||!Disabled.Contains(x)))
              .Select(x=>"package:"+x+(c.Contains(" -U ")?" uid:"+Apps[x]:"")+(c.Contains(" -i ")?"  installer="+(Source.ContainsKey(x)?Source[x]:"null"):""))));
        }
        if(c.StartsWith("dumpsys package "))return R("  Package ["+p+"] (bbfd):\n    flags=[ "+(SystemSet.Contains(p)?"SYSTEM ":"")+"HAS_CODE ]\n    User 0: ceDataInode=236 installed=true hidden=false suspended=false stopped=false enabled="+(Explicit.Contains(p)?"1":"0")+"\n"+(HiddenService.Contains(p)?"android.permission.BIND_ACCESSIBILITY_SERVICE":""));
        if(!Apps.ContainsKey(p))throw new Exception("Unknown command "+c);
        Writes.Add(c);
        if(c=="pm uninstall -k --user 0 "+p||c=="pm uninstall -k --user 0 --versionCode 70 "+p){
            if(RootOnly)return new Result(1,"Failure [only root can delete system app for a particular user]");
            if(Policy.Contains(p))return new Result(1,"Failure [DELETE_FAILED_DEVICE_POLICY_MANAGER]");
            if(FailDelete.Contains(p))return new Result(1,"Failure [DELETE_FAILED_INTERNAL_ERROR]");
            if(!FakeSuccess.Contains(p))Removed.Add(p);
        }else if(c=="pm disable-user --user 0 "+p){
            if(FailOff.Contains(p))return new Result(1,"Error: not allowed by device policy");
            if(!FakeSuccess.Contains(p))Disabled.Add(p);
        }else if(c=="cmd package install-existing --user 0 "+p){
            if(FailRestore)return new Result(1,"Error");
            Removed.Remove(p);
        }else if(c=="pm default-state --user 0 "+p||c=="pm enable --user 0 "+p)Disabled.Remove(p);
        else throw new Exception("Dangerous or unrecognised command "+c);
        if(After!=null)After(c);
        return R("Success");
    }
}
internal static partial class Tests {
    const string Game="com.king.candycrushsaga",Ordinary="com.coloros.operationtips",Office="com.microsoft.office.word",Promo="com.aura.oobe.samsung";
    const string SampleApp="com.tripadvisor.tripadvisor";
    static int checks;static Catalog db;
    static void Check(bool ok,string msg){if(!ok)throw new Exception("FAIL "+msg);checks++;Console.WriteLine("OK "+msg);}
    static Scan View(Engine e){return e.Inspect(CancellationToken.None,_=>{});}
    static Report Batch(Engine e,Scan s,IEnumerable<string> packages,bool restore=false){return e.Batch(s,packages,restore,CancellationToken.None,_=>{});}
    static void Block(Fake f,string what){
        try{View(new Engine(f,db));}catch(PhoneError){Check(f.Writes.Count==0,what);return;}
        throw new Exception("Not blocked: "+what);
    }
    static string Fresh(){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sandbox",Guid.NewGuid().ToString("N"));}
    static IEnumerable<Control> Children(Control c){
        foreach(Control child in c.Controls){yield return child;foreach(var nested in Children(child))yield return nested;}
    }
    static void Android17(){
        Files.Root=Fresh();
        Block(new Fake{Api=""},"missing API blocks scan");
        Block(new Fake{Api="37-test"},"malformed API blocks scan");
        var f=new Fake(Ordinary,Game,SampleApp){Api="37",Release="17"};
        f.FailOff.Add(Game);f.Explicit.Add(SampleApp);
        var e=new Engine(f,db);var s=View(e);
        Check(s.Device.ApiLevel==37&&s.Device.Label.Contains("Android 17")&&s.Offered.Count==3&&f.Writes.Count==0,"API 37 read-only detection");
        using(var ui=new MainForm(e)){
            ui.Fill(s,false);
            var buttons=Children(ui).OfType<Button>().ToList();
            var status=Children(ui).OfType<TextBox>().Single();
            Check(ui.Text.Contains("1.6.0")&&ui.list.AccessibleName.Contains((Ui.Locale=="cs-CZ"?"k vypnutí":"for disabling"))&&status.AccessibleDescription.Contains((Ui.Locale=="cs-CZ"?"Pouze vypnutí":"Disable only"))&&status.Text.Contains((Ui.Locale=="cs-CZ"?"Alt+V vypne":"Alt+V disables")),"API 37 accessible name and spoken guidance");
            Check(buttons.Any(b=>b.Text==Ui.DisableChecked&&!b.Enabled)&&buttons.Any(b=>b.Text==Ui.DisableAll&&b.Enabled),"API 37 actions and unchanged shortcuts");
            Check(ui.Details(SampleApp).Contains((Ui.Locale=="cs-CZ"?"pouze vypne":"only disable"))&&ui.Details(SampleApp).Contains("Alt+O"),"API 37 details and recovery shortcut");
            ui.Fill(s,true);
            Check(ui.list.AccessibleName.Contains((Ui.Locale=="cs-CZ"?"obnovení":"to restore"))&&buttons.Any(b=>b.Text==Ui.RestoreChecked),"recovery has its own labels");
            ui.Fill(s,false);
            Check(buttons.Any(b=>b.Text==Ui.DisableChecked)&&status.Text.Contains((Ui.Locale=="cs-CZ"?"Pouze vypnutí":"Disable only")),"return from recovery preserves mode");
        }
        var r=Batch(e,s,new[]{Game,Ordinary,SampleApp});
        Check(r.Skipped==1&&r.Disabled==2&&r.Removed==0&&r.Problem==""&&r.Log.ToString().Contains("device policy"),"API 37 denied disable skipped and batch continued");
        Check(f.Writes.SequenceEqual(new[]{Game,Ordinary,SampleApp}.Select(p=>"pm disable-user --user 0 "+p))&&f.Removed.Count==0,"API 37 direct disable only, no uninstall even if it would succeed");
        Check(r.Summary(false).Contains((Ui.Locale=="cs-CZ"?"Vypnuto 2":"Disabled 2"))&&!r.Summary(false).Contains(Ui.Removed),"API 37 summary reflects verified actions");
        var j=new Journal(s.Device,db);
        Check(j.Items.Count==2&&j.Items[Ordinary]=="D0"&&j.Items[SampleApp]=="D1","only confirmed disables stored with previous states");
        f.Writes.Clear();r=Batch(e,View(e),new[]{Ordinary,SampleApp},true);
        Check(r.Restored==2&&f.Writes.SequenceEqual(new[]{"pm default-state --user 0 "+Ordinary,"pm enable --user 0 "+SampleApp})&&new Journal(s.Device,db).Items.Count==0,"API 37 restore both original modes, clear journal");
        f.Writes.Clear();f.FakeSuccess.Add(Ordinary);r=Batch(e,View(e),new[]{Ordinary});
        Check(r.Skipped==1&&r.Disabled==0&&f.Writes.Count==1&&!new Journal(s.Device,db).Items.Any(),"disable false success is detected");
        f=new Fake(Game,Ordinary,SampleApp){Api="37",Release="17"};e=new Engine(f,db);s=View(e);
        f.Access=Game+"/.Reader";f.Tts=Ordinary+"/.Engine";f.HiddenService.Add(SampleApp);
        r=Batch(e,s,s.Offered);
        Check(r.Skipped==3&&f.Writes.Count==0,"API 37 reader, TTS and late service protection");
        f=new Fake(Game,Ordinary){Api="37",Release="17"};e=new Engine(f,db);s=View(e);
        f.After=_=>f.Unplug=true;r=Batch(e,s,new[]{Game,Ordinary});
        Check(f.Writes.Count==1&&r.Problem.Length>0&&new Journal(s.Device,db).Items[Game]=="P0","API 37 disconnect preserves pending entry");
        f.After=null;f.Unplug=false;r=Batch(e,View(e),new[]{Game},true);
        Check(r.Restored==1&&f.Disabled.Count==0&&f.Writes.Last()=="pm default-state --user 0 "+Game,"API 37 restore interrupted disable");
        f=new Fake(Game,Ordinary){Api="38",Release="future"};e=new Engine(f,db);s=View(e);
        r=Batch(e,s,new[]{Game});
        Check(r.Disabled==1&&f.Writes.Single()=="pm disable-user --user 0 "+Game,"API above 37 uses SDK even with non-numeric release");
        Files.Root=Fresh();
        f=new Fake(Game,Ordinary);e=new Engine(f,db);s=View(e);
        using(var ui=new MainForm(e)){
            ui.Fill(s,false);
            Check(ui.list.AccessibleName.Contains((Ui.Locale=="cs-CZ"?"odebrání":"removal"))&&Children(ui).OfType<Button>().Any(b=>b.Text==Ui.RemoveAll),"Android 16 original actions preserved");
        }
        f.Api="37";f.Release="17";r=Batch(e,s,s.Offered);
        Check(r.Problem.Length>0&&f.Writes.Count==0&&View(e).Device.Key==s.Device.Key,"OS update requires new scan but preserves recovery key");
        f.Api="36";f.Release="16";f.After=_=>f.Api="37";r=Batch(e,s,new[]{Ordinary,Game});
        Check(r.Problem.Length>0&&f.Writes.Single()=="pm uninstall -k --user 0 "+Ordinary,"API change during batch stops further writes");
        Files.Root=Fresh();f=new Fake(Ordinary,Game,Office){Api="37",Release="17"};e=new Engine(f,db);
        f.Removed.Add(Ordinary);f.Disabled.Add(Game);f.Disabled.Add(Office);
        string key=Files.Id("RTEST829\nrealme\nRMX-Test\n0");
        Files.Atomic(Path.Combine(Files.Root,"obnova",key+".txt"),Ordinary+" R0\r\n"+Game+" D0\r\n"+Office+" D1");
        s=View(e);
        using(var ui=new MainForm(e)){
            ui.Fill(s,true);
            Check(ui.list.Items.Count==3&&ui.Details(Ordinary).Contains((Ui.Locale=="cs-CZ"?"systémové kopie":"system copy"))&&ui.Details(Game).Contains((Ui.Locale=="cs-CZ"?"znovu povolí":"re-enable")),"1.0 entries visible with accurate recovery details");
        }
        r=Batch(e,s,new[]{Ordinary,Game,Office},true);
        Check(r.Restored==3&&f.Writes.SequenceEqual(new[]{"cmd package install-existing --user 0 "+Ordinary,"pm default-state --user 0 "+Game,"pm enable --user 0 "+Office})&&new Journal(s.Device,db).Items.Count==0,"1.0 journal restored on API 37 after upgrade");
        f=new Fake(Ordinary){Api="28",Release="9"};e=new Engine(f,db);s=View(e);
        r=Batch(e,s,s.Offered);
        Check(r.Removed==1&&f.Writes.Single()=="pm uninstall -k --user 0 "+Ordinary,"API 28 lower boundary retains per-user removal");
        Files.Root=Fresh();
        f=new Fake(Game){RootOnly=true};e=new Engine(f,db);s=View(e);
        r=Batch(e,s,s.Offered);
        Check(r.Disabled==1&&f.Writes.SequenceEqual(new[]{"pm uninstall -k --user 0 "+Game,"pm disable-user --user 0 "+Game}),"API 36 with backported root restriction uses fallback");
        Files.Root=Fresh();
        f=new Fake(Game,Ordinary){Api="37",Release="17"};e=new Engine(f,db);s=View(e);
        using(var stop=new CancellationTokenSource()){
            f.After=_=>stop.Cancel();
            r=e.Batch(s,new[]{Ordinary,Game},false,stop.Token,_=>{});
            Check(r.Cancelled&&r.Disabled==1&&f.Writes.Single()=="pm disable-user --user 0 "+Ordinary&&new Journal(s.Device,db).Items[Ordinary]=="D0","API 37 cancellation preserves the completed step");
        }
        string help=Files.Load("help");
        Check(help.Lines()[0]=="Accessible Android Debloater "+typeof(Program).Assembly.GetName().Version.ToString(3)&&help.Contains((Ui.Locale=="cs-CZ"?"Android 17 a novější":"Android 17 and later"))&&help.Contains((Ui.Locale=="cs-CZ"?"Android 9 až 16":"Android 9 to 16"))&&help.Contains("Alt+O")&&help.Contains((Ui.Locale=="cs-CZ"?"Vypnout všechny doporučené":"Disable all recommended")),"embedded F1 version and help for both modes");
    }
    [STAThread] public static int Main(string[] args){
        try{
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            db=new Catalog();
            if(args.Length==2 && (args[0]=="--write-demo" || args[0]=="--restore-demo"))
                return Exchange(args[0],args[1]);
            ManualRemovalChecks();
            DataRemovalChecks();
            ExplicitChecks();
            Editions();
            Community();
            WirelessChecks();
            CheckLists();
            XiaomiChecks();
            AdsChecks();
            WatchChecks();
            MicrosoftChecks();
            HuaweiChecks();
            SelectionChecks();
            RealmeChecks();
            RealmeGameChecks();
            PartnerChecks();
            OemChecks();
            Console.WriteLine("UAD "+db.Total+" ADL "+db.Secondary+" Eligible "+db.Names.Count+" Optional replacements "+db.Optional.Count);
            Reliability();
            Android17();
            Check(db.Names.ContainsKey(Ordinary)&&db.Names.ContainsKey(Game)&&db.Names.ContainsKey(Office)&&db.Names.ContainsKey("com.heytap.market"),"Realme, Microsoft, games");
            Check(!db.Names.ContainsKey("com.nearme.statistics.rom")&&db.ReviewOnly.Contains("com.coloros.video")&&db.ReviewOnly.Contains("com.coloros.soundrecorder")&&!db.Names.ContainsKey("com.motorola.fmplayer"),"secondary risk veto");
            Check(!db.Names.Keys.Any(Catalog.Banned),"all eligible package names validated");
            foreach(string brand in new[]{"talkback","JieShuo","Ferda","BackTalk","SandFly","SReader","TalkForward","google.android.tts","espeak","Wintalker","RHVoice","acapela","Vocalizer"})
                Check(Catalog.Banned("com."+brand+".engine"),"static protection "+brand);
            Files.Root=Fresh();
            var f=new Fake(Ordinary,Game,SampleApp,"org.alternative.reader","com.oplus.games","com.nearme.gamecenter","com.realme.as.music","com.facebook.katana");
            f.Access=Ordinary+"/.Tiny";f.Tts=Game+"/.LocalEngine";f.TtsData="com.nearme.gamecenter/.Files";
            f.DefaultVoice="com.realme.as.music";f.DefaultHome="com.oplus.games/.Home";f.Disabled.Add("com.facebook.katana");
            f.Add("com.microsoft.office.excel",false);f.Add("com.samsung.android.app.spage",true,1000);
            f.Add("com.netflix.mediaclient",true,11021);f.Add("org.protected.shared",true,11021);
            var e=new Engine(f,db);var s=View(e);
            Check(s.Offered.SequenceEqual(new[]{SampleApp})&&f.Writes.Count==0,"read-only scan excludes even misclassified readers, speech data, shared UID, launcher, system UID and user apps");
            var r=Batch(e,s,new[]{Ordinary,Game,"invalid;reboot","com.android.launcher","org.alternative.reader","com.nearme.gamecenter","com.realme.as.music"});
            Check(r.Skipped==7&&f.Writes.Count==0,"forged selection rejected");
            f.HiddenService.Add(SampleApp);r=Batch(e,s,s.Offered);
            Check(f.Writes.Count==0&&r.Skipped==1,"independent service check");
            f.HiddenService.Clear();f.Access=SampleApp+"/.Late";
            r=Batch(e,s,s.Offered);Check(r.Skipped==1&&f.Writes.Count==0,"service changed since scan");
            Block(new Fake{Many=true},"multiple devices");Block(new Fake{Invisible=true},"no phone");
            Block(new Fake{State="unauthorized"},"unauthorized");Block(new Fake{State="offline"},"offline");
            Block(new Fake{User="10"},"secondary profile");Block(new Fake{Setup="0"},"setup unfinished");
            Block(new Fake{Serial="10.0.0.1:5555"},"wireless");Block(new Fake{Api="27"},"old Android");
            Block(new Fake{Access="unknown format"},"unparseable services");Block(new Fake{Tts="Permission Denial"},"TTS access denied");
            Block(new Fake{Corrupt=true},"incomplete package list");
            f=new Fake(SampleApp,Game,Ordinary);e=new Engine(f,db);s=View(e);f.Transport="51";r=Batch(e,s,s.Offered);
            Check(r.Problem.Length>0&&f.Writes.Count==0,"transport replaced");
            f.Transport="41";f.Serial="XOTHER";r=Batch(e,s,s.Offered);Check(f.Writes.Count==0&&r.Problem.Length>0,"phone replaced");
            f.Serial="RTEST829";f.FailDelete.Add(Ordinary);f.FailDelete.Add(Game);f.FailOff.Add(Game);
            r=Batch(e,s,new[]{Game,Ordinary,SampleApp,SampleApp});
            Check(r.Skipped==1&&r.Removed==1&&r.Disabled==1&&f.Removed.SetEquals(new[]{SampleApp})&&f.Disabled.SetEquals(new[]{Ordinary}),"fallback, skipped failure, continued and deduplicated");
            var journal=new Journal(s.Device,db);
            Check(journal.Items.Count==2,"persistent journal");e=new Engine(f,db);
            f.FailRestore=true;r=Batch(e,View(e),journal.Items.Keys,true);
            Check(r.Restored==1&&r.Skipped==1&&new Journal(s.Device,db).Items.Count==1,"failed restore keeps journal");
            f.FailRestore=false;r=Batch(e,View(e),new[]{SampleApp},true);
            Check(r.Restored==1&&f.Removed.Count==0&&f.Disabled.Count==0,"restore system copy after restart");
            f=new Fake(Ordinary,Game);f.Policy.Add(Ordinary);f.FakeSuccess.Add(Game);e=new Engine(f,db);s=View(e);
            r=Batch(e,s,s.Offered);Check(r.Skipped==2&&f.Writes.Count==2,"reject policy denial and false success");
            f=new Fake(Ordinary,Game);e=new Engine(f,db);s=View(e);
            f.After=_=>f.Unplug=true;r=Batch(e,s,s.Offered);
            Check(f.Writes.Count==1&&r.Problem.Length>0&&new Journal(s.Device,db).Items.Count==1,"disconnect prevents further writes");
            f.Unplug=false;f.After=null;r=Batch(e,View(e),new Journal(s.Device,db).Items.Keys,true);
            Check(r.Restored==1&&f.Removed.Count==0,"restore interrupted operation");
            var stop=new CancellationTokenSource();f.After=_=>stop.Cancel();
            r=e.Batch(s,s.Offered,false,stop.Token,_=>{});
            Check(r.Cancelled&&f.Removed.Count==1,"cancel stops next package");
            Files.Root=Fresh();f=new Fake(Promo){Vendor="Samsung",Model="Galaxy"};
            f.Add(Game,false);f.Source[Game]=Promo;f.Add(Office,false);f.Source[Office]="com.android.vending";
            e=new Engine(f,db);s=View(e);Check(s.Offer(Game)&&!s.Offer(Office)&&s.Offer(Promo),"partner source vs Play Store");
            r=Batch(e,s,new[]{Game});Check(r.Disabled==1&&!f.Removed.Any()&&f.Writes.All(x=>x.StartsWith("pm disable-user")),"only disable a partner installation");
            r=Batch(e,View(e),new[]{Game},true);Check(r.Restored==1&&f.Disabled.Count==0,"undo a partner installation");
            f.Source[Game]="com.android.vending";f.Writes.Clear();r=Batch(e,s,new[]{Game});Check(r.Skipped==1&&f.Writes.Count==0,"source changed");
            string profile=" Package ["+Game+"] (id)\r\n User 0: installed=true hidden=false enabled=0 virtual=false\r\n   installReason=";
            Check(Engine.IsPreload(profile+"3",Game,false),"Play setup promotion, multiline AOSP");
            Check(!Engine.IsPreload(profile+"4",Game,true)&&!Engine.IsPreload(profile+"2",Game,true),"manual app and restore are excluded");
            Check(!Engine.IsPreload(profile+"0\n User 10: installed=true installReason=3",Game,false),"no mixing users");
            Check(!Engine.IsPreload(profile+"3\n android.intent.action.TTS_SERVICE",Game,true),"never promote a speech service");
            Check(!Engine.IsPreload(profile+"1",Game,true),"no managed installation");
            Check(Usb.AndroidInterface(new[]{@"USB\Class_FF&SubClass_42&Prot_01"})&&Usb.AndroidInterface(new[]{@"USB\Class_FF&SubClass_42&Prot_03"})&&!Usb.AndroidInterface(new[]{@"USB\Class_06&SubClass_01&Prot_01"}),"ADB, Fastboot, reject MTP");
            var usb=new Usb{Ids=new[]{@"USB\VID_22D9&PID_2769&MI_01"}};
            Check(usb.Matches(usb.Ids[0])&&!usb.Matches(@"USB\VID_22D9&PID_2769")&&!usb.Matches(@"USB\Class_FF&SubClass_42&Prot_01"),"exact hardware only");
            var automatic=db.Names.Keys.Where(p=>!db.ReviewOnly.Contains(p)&&!MicrosoftApps.Matches(p)).ToArray();
            Console.WriteLine("Union "+db.DistinctIds+" Main "+automatic.Length+" Review "+db.ReviewOnly.Count+" Browsers "+db.Browsers.Count);
            automatic=automatic.Where(p=>!RealmePreloads.LocalOnly(p)).ToArray();
            var broad=new Fake(automatic){Vendor="Xiaomi"};
            broad.Add("com.android.chrome");
            broad.Add("com.google.android.webview");
            broad.Override=c=>c.Contains("category.BROWSABLE")?new Result(0,"com.android.chrome/.Main"):
                c=="dumpsys webviewupdate"?new Result(0,"Current WebView package (name, version): (com.google.android.webview, 142)"):null;
            broad.Access=Ordinary+"/.SyntheticReader";
            broad.Tts=SampleApp+"/.Voice";
            broad.TtsData=Game+"/.Data";
            var wideView=View(new Engine(broad,db));
            var excluded=new[]{Ordinary,SampleApp,Game,AdCenter.Moto,AdCenter.MotoDti,AdCenter.Cloud,AdCenter.CloudGl,AdCenter.SamsungDti,AdCenter.Opos};
            Check(new HashSet<string>(automatic.Except(excluded)).SetEquals(wideView.Offered)&&broad.Writes.Count==0,"all automatic recommendations screened against synthetic services");
            Check(!wideView.Offer(Ordinary)&&!wideView.Offer(SampleApp)&&!wideView.Offer(Game),"runtime protection beats full catalogue");
            Files.Root=Fresh();
            broad.Api="37";broad.Release="17";
            var wideEngine=new Engine(broad,db);wideView=View(wideEngine);
            r=Batch(wideEngine,wideView,wideView.Offered);
            Check(r.Problem==""&&r.Disabled==automatic.Except(excluded).Count()&&r.Skipped==0&&broad.Writes.Count==r.Disabled&&broad.Writes.All(c=>c.StartsWith("pm disable-user --user 0 "))&&broad.Disabled.SetEquals(wideView.Offered),"API 37 full batch disables every eligible simulated app, excludes protected services");
            broad.Writes.Clear();
            r=Batch(wideEngine,View(wideEngine),wideView.Offered,true);
            Check(r.Problem==""&&r.Restored==automatic.Except(excluded).Count()&&broad.Disabled.Count==0&&new Journal(wideView.Device,db).Items.Count==0&&broad.Writes.All(c=>c.StartsWith("pm default-state --user 0 ")),"API 37 restore full simulated batch");
            Files.Root=Fresh();
            var risk=new Fake(Promo,Ordinary){Vendor="Samsung"};risk.Add(Game,false);risk.Source[Game]=Promo;
            var order=new Engine(risk,db);
            var prior=View(order);
            r=Batch(order,prior,new[]{Promo,Game});
            Check(r.Disabled==2&&r.Removed==0&&risk.Writes.SequenceEqual(new[]{"pm disable-user --user 0 "+Game,"pm disable-user --user 0 "+Promo}),"partner app handled before installer");
            risk=new Fake(Ordinary,Game);
            order=new Engine(risk,db);prior=View(order);
            risk.After=_=>risk.Transport="77";
            r=Batch(order,prior,new[]{Game,Ordinary});
            Check(risk.Writes.Count==1&&r.Problem.Length>0,"USB transport lost during batch");
            Files.Root=Fresh();
            using(var ui=new MainForm(e)){
                ui.Fill(s,false);
                Check(ui.list.CheckBoxes&&ui.list.Items.Count==2&&!ui.list.CheckedItems.Cast<ListViewItem>().Any()&&ui.list.AccessibleName.Contains((Ui.Locale=="cs-CZ"?"Doporučené":"recommended")),"NVDA list name, checkboxes and initial state");
                ui.Fill(s,true);Check(ui.list.Items.Count==0,"no undeclared applications in undo");
            }
            Files.Root=Fresh();Directory.CreateDirectory(Files.Root);
            string bad=Path.Combine(Files.Root,"wrong.zip");File.WriteAllText(bad,"not a real archive");
            bool rejected=false;try{Tools.Install(bad);}catch(InvalidDataException){rejected=true;}
            Check(rejected&&!Tools.Ready,"invalid archive rejected");
            if(args.Length==1) {
                Tools.Install(args[0]);Check(Tools.Ready,"offline install pinned tools");
                Check(new LocalAdb().Run("version").Out.Contains(Tools.Build),"local adb version");
                File.AppendAllText(Path.Combine(Tools.Home,"NOTICE.txt"),".");Check(!Tools.Ready,"modified cache rejected");
            }
            Console.WriteLine("TOTAL "+checks+" PASS");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
}
