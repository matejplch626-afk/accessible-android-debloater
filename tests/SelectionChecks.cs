using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    const string Market="com.heytap.market",Facebook="com.facebook.katana",Insta="com.instagram.android",Browser="com.heytap.browser";
    const string Assistant="com.heytap.speechassist", Alternate="com.android.chrome", Web="com.google.android.webview";
    const string AltAssistant="org.test.alternate", AppOnly="com.shopee.br", UadOnly="com.google.android.apps.bard";
    static Report Pick(Engine e,Scan s,params string[] ids){
        return e.Batch(s,ids,false,CancellationToken.None,_=>{},true);
    }
    static void SelectionChecks(){
        Check(db.DistinctIds==5440 && db.WithSupplements==5499 && db.Total==5399&&db.Secondary==4801,
            "full case-sensitive union of both snapshots plus supplementary titles");
        Check(db.Origin[AppOnly].Contains("Android Debloat List")&&!db.Origin[AppOnly].Contains("Google Play")&&
            db.Origin[UadOnly].Contains("UAD-ng")&&db.ReviewOnly.Contains(AppOnly)&&db.ReviewOnly.Contains(UadOnly),
            "ADL-only and UAD-only candidates need no manual rule");
        Check(new[]{Browser,"com.nearme.browser","com.sec.android.app.sbrowser"}.All(db.Browsers.Contains)
            && !db.Names.ContainsKey(Alternate)&&!db.Names.ContainsKey("com.android.browser"),
            "secondary browsers require approval and negative findings take precedence");
        Check(new[]{Assistant,"com.coloros.speechassist","com.huawei.vassistant","com.miui.voiceassist",
            "com.samsung.android.bixby.agent",UadOnly}.All(p=>db.ReviewOnly.Contains(p)&&Catalog.Assistant(p))
            && Catalog.Banned(Assistant+".tts") && Catalog.Banned("com.miui.voiceassist.alternate"),
            "narrow assistant identifiers, no broad exemption for speech or namesakes");
        Check(new[]{"com.samsung.android.app.talkback","com.google.marvin.talkback","com.bjbyhd.screenreader_huawei",
            "com.oplus.ovoicemanager","com.samsung.android.app.assistantmenu","com.google.android.apps.kids.familylinkhelper",
            "com.samsung.android.bixby.wakeup","com.coloros.securitykeyboard","com.google.android.apps.speechservices"}
            .All(p=>!db.Names.ContainsKey(p)), "independent veto on accessibility, protected services and core apps");
        Files.Root=Fresh();
        var meta=new[]{Facebook,Insta,"com.facebook.lite","com.facebook.services","com.facebook.system","com.facebook.appmanager"};
        var f=new Fake(meta.Concat(new[]{Market,"com.oppo.market","com.vivo.appstore"}).ToArray());
        var e=new Engine(f,db);var s=View(e);
        Check(meta.All(s.Offer)&&s.Findings.Count==8&&f.Writes.Count==0,"Facebook, Instagram and three Meta components reported without changing phone");
        Check(new[]{Market,"com.oppo.market"}.All(p=>s.Offer(p)&&db.Names[p].Contains("App Market"))&&
            !db.Names["com.vivo.appstore"].Contains("App Market"),"App Market aliases localised without renaming other stores");
        using(var window=new MainForm(e)){
            window.Fill(s,false);
            Check(window.Details(Market).Contains(Ui.StoreDetails)&&window.Details(Insta).Contains(Ui.SocialDetail)
                &&window.Findings().Contains(Market)&&window.Findings().Contains(Ui.InMain),
                "F2 store and social consequences and F3 App Market status");
        }
        foreach(string store in new[]{Market,"com.oppo.market"}){
            Files.Root=Fresh();f=new Fake(store);f.Add(Insta,false);f.Add(Facebook,false);
            f.Source[Insta]=store;f.Source[Facebook]=store;
            f.Override=c=>c=="dumpsys package "+Insta?new Result(0,"Package ["+Insta+"] (x):\n User 0: installed=true enabled=0\n   installReason=3"):null;
            e=new Engine(f,db);s=View(e);
            Check(s.Offer(Insta)&&s.DisableOnly(Insta)&&!s.Offer(Facebook)&&s.Findings.Any(v=>v.Contains(Facebook)&&v.Contains(Ui.NoPreload)),
                store+" setup offer, unverified user installation excluded");
            var result=Batch(e,s,new[]{store,Insta});
            Check(result.Removed==1&&result.Disabled==1&&f.Writes.SequenceEqual(new[]{
                "pm disable-user --user 0 "+Insta,"pm uninstall -k --user 0 "+store}),store+" processes partner before store");
            Check(Batch(e,View(e),new[]{store,Insta},true).Restored==2,store+" both entries recoverable");
        }
        Files.Root=Fresh();
        f=new Fake(Browser,Alternate,Web,Game);
        string resolved=Alternate+"/.Main",webview=Web;
        f.Override=c=>c.Contains("category.BROWSABLE")?new Result(0,resolved):
            c=="dumpsys webviewupdate"?new Result(0,webview==""?"unavailable":"Current WebView package (name, version): ("+webview+", 141.1)"):null;
        e=new Engine(f,db);s=View(e);
        Check(s.Offer(Browser)&&s.Protected.Contains(Alternate)&&s.Protected.Contains(Web)&&f.Writes.Count==0,
            "Internet offered with verified HTTP, HTTPS and WebView alternative");
        foreach(var bad in new[]{"No activity found","android/.ResolverActivity","unknown.pkg/.Main",Browser+"/.Home",
            Alternate+"/.ChooserActivity","permission denial","broken reply"}){
            resolved=bad;
            Check(!View(e).Offer(Browser),"retain browser with missing, ambiguous or self handler: "+bad);
        }
        resolved=Alternate+"/.Main";
        webview=Browser;
        Check(!View(e).Offer(Browser),"never touch current WebView provider");
        webview="";
        Check(!View(e).Offer(Browser),"unreadable WebView status keeps Internet");
        webview=Web;
        f.Disabled.Add(Alternate);
        Check(!View(e).Offer(Browser),"disabled browser is not a replacement");
        f.Disabled.Clear();
        f.After=_=>resolved=Browser+"/.Main";
        var r=Batch(e,s,new[]{Game,Browser});
        Check(r.Skipped==1&&f.Writes.Count==1&&!f.Removed.Contains(Browser),"browser reassigned during a batch");
        f.After=null;resolved=Alternate+"/.Main";
        r=Batch(e,View(e),new[]{Browser});
        Check(r.Removed==1&&Batch(e,View(e),new[]{Browser},true).Restored==1,"remove and restore a secondary browser on Android 16");
        f.Api="37";r=Batch(e,View(e),new[]{Browser});
        Check(r.Disabled==1&&Batch(e,View(e),new[]{Browser},true).Restored==1,"disable and restore a secondary browser on Android 17");

        Files.Root=Fresh();
        f=new Fake(Assistant,AppOnly,AltAssistant,Ordinary,"com.facebook.orca",UadOnly);
        string launcher=AppOnly+"/.Shop\ncom.facebook.orca/.Main",other=AltAssistant+"/.Service";
        string manifest="android.permission.BIND_VOICE_INTERACTION",voice="null";
        f.Override=c=>c.Contains("category.LAUNCHER")?new Result(0,launcher):
          c.EndsWith("secure assistant")?new Result(0,other):
          c.EndsWith("secure voice_interaction_service")?new Result(0,voice):
          c=="dumpsys package "+Assistant?new Result(0,"Package ["+Assistant+"] (x):\n flags=[ SYSTEM ]\n User 0: installed=true enabled=0\n"+manifest):null;
        e=new Engine(f,db);s=View(e);
        Check(s.Offered.SequenceEqual(new[]{Ordinary})&&s.Review.Count==4&&s.Review.Contains(Assistant)&&
            s.Review.Contains(AppOnly)&&s.Review.Contains(UadOnly)&&s.DefaultDisable(Assistant)&&s.CanRemoveSelected(Assistant),
            "opt-in review keeps launchable database matches and inactive assistants out of Alt+D");
        using(var window=new MainForm(e)){
            window.Fill(s,false);
            window.list.Items[0].Checked=true;
            window.Fill(s,false,true);
            Check(window.list.Items.Count==4&&window.list.CheckedItems.Count==0&&window.list.AccessibleName==Ui.ReviewList&&
                window.Details(Assistant).Contains(Ui.AssistantDetail)&&window.Details(Assistant).Contains(Ui.ReviewDetail)
                &&window.Findings().Contains(Ui.InReview)&&window.Change(true).IsCompleted&&f.Writes.Count==0,
                "review names, scope and blocking bulk changes");
            window.list.Items[0].Checked=true;
            window.Fill(s,false);
            Check(window.list.Items.Count==1&&window.list.Items[0].Checked,"main selection survives switching views");
            window.Fill(s,false,true);
            Check(window.list.CheckedItems.Count==1,"independent review selection restored");
        }
        Check(Batch(e,s,new[]{Assistant,AppOnly}).Skipped==2&&Pick(e,s,Ordinary).Skipped==1&&f.Writes.Count==0,
            "backend rejects mixed or forged scopes");
        launcher="bad reply";
        Check(!View(e).Review.Contains(AppOnly)&&View(e).Offer(Ordinary),"invalid launcher query does not authorise hidden components");
        launcher=AppOnly+"/.Shop";
        other="null";
        Check(!View(e).Review.Contains(Assistant),"uncertain assistant role skipped");
        other="com.google.android.googlequicksearchbox/.Google";
        f.Add("com.google.android.googlequicksearchbox");
        Check(!View(e).Review.Contains(UadOnly),"Google assistant aliases protect Gemini");
        other=AltAssistant+"/.Service";
        voice=Assistant+"/.Main";
        Check(!View(e).Review.Contains(Assistant),"voice interaction holder excluded");
        voice="null";
        f.Access=Assistant+"/.Screen";
        Check(!View(e).Review.Contains(Assistant),"screen reader detection overrides exact assistant name");
        f.Access="com.google.android.marvin.talkback/.Reader";
        foreach(string role in new[]{"BIND_ACCESSIBILITY_SERVICE","android.speech.tts.engine.INSTALL_TTS_DATA",
            "android.intent.action.TTS_SERVICE","android.speech.RecognitionService","BIND_INPUT_METHOD","BIND_DEVICE_ADMIN"}){
            manifest=role;
            Check(!View(e).Review.Contains(Assistant),"hidden service blocks candidate "+role);
        }
        manifest="android.permission.BIND_VOICE_INTERACTION";
        s=View(e);
        f.After=_=>other=Assistant+"/.NowDefault";
        r=Pick(e,s,AppOnly,Assistant);
        Check(r.Skipped==1&&r.Disabled==1&&f.Writes.SequenceEqual(new[]{"pm disable-user --user 0 "+AppOnly}),
            "assistant became default during a manual selection");
        f.After=null;other=AltAssistant+"/.Service";
        r=Pick(e,View(e),Assistant);
        Check(r.Disabled==1&&f.Removed.Count==0&&Batch(e,View(e),new[]{Assistant,AppOnly},true).Restored==2,
            "inactive assistant and ADL-only title can be disabled and recovered");
        Check(Files.Load("help").Contains("App Market")&&Files.Load("help").Contains("F3")&&
            Files.Load("help").Contains("Alt+R")&&Files.Load("help").Contains("Breeno"),
            "embedded NVDA instructions for both lists, F3 and App Market");
        // Exercise every possible review ID as a simulated launcher. No access to a physical phone.
        Files.Root=Fresh();
        var pool=new Fake(db.ReviewOnly.ToArray());
        pool.Add(AltAssistant);
        string activities=String.Join("\n",db.ReviewOnly.Select(p=>p+"/.Icon"));
        pool.Override=c=>c.Contains("category.LAUNCHER")?new Result(0,activities):
            c.EndsWith("secure assistant")?new Result(0,AltAssistant+"/.Service"):null;
        var allExtras=new Engine(pool,db);
        var allScan=View(allExtras);
        var reviewable=new HashSet<string>(db.ReviewOnly.Where(p=>!WatchGuard.Known(p)&&!MicrosoftApps.Matches(p)));
        Check(allScan.Offered.Count==0&&reviewable.SetEquals(allScan.Review)&&pool.Writes.Count==0,
            "entire extended catalogue tested as launchable apps, no main-list crossover or writes");
        pool.Tts=AppOnly+"/.Synth";
        pool.TtsData=Assistant+"/.VoiceData";
        pool.Access=UadOnly+"/.Reader";
        allScan=View(allExtras);
        Check(allScan.Review.Count==reviewable.Count-3&&new[]{Assistant,UadOnly,AppOnly}.All(p=>!allScan.Available(p)),
            "TTS data, screen readers and speech engines protected across extended catalogue");
        Check(new[]{"com.oplus.phonemanager","com.coloros.codebook","com.coloros.securitykeyboard",
            "com.huawei.parentcontrol","com.oplus.stdsp","com.oplus.pay","com.coloros.dirrecord"}
            .All(p=>!db.Names.ContainsKey(p)),"do not offer password, payment, family or security services");
        f=new Fake(Browser,Alternate,Web);
        f.Override=c=>c.Contains("category.BROWSABLE")?new Result(0,c.Contains("https:")?Alternate+"/.Main":Browser+"/.Main"):
            c=="dumpsys webviewupdate"?new Result(0,"Current WebView package (name, version): ("+Web+", 141.1)"):null;
        e=new Engine(f,db);s=View(e);
        Check(!s.Available(Browser)&&s.Findings.Any(v=>v.Contains(Ui.NoBrowser))&&f.Writes.Count==0,
            "HTTP and HTTPS disagree, retain Internet and explain in F3");
        f=new Fake(Market,Insta,"com.oppo.market");
        f.HiddenService.Add(Market);
        f.Access=Insta+"/.MyReader";
        f.DefaultVoice="com.oppo.market";
        e=new Engine(f,db);s=View(e);
        Check(!s.Available(Market)&&!s.Available(Insta)&&!s.Available("com.oppo.market"),
            "F3 and the main list already exclude blocked Meta and App Market entries before changes");
        r=Batch(e,s,new[]{Market,Insta,"com.oppo.market"});
        Check(f.Writes.Count==0&&r.Skipped==3,"hidden and active accessibility overrides even for app stores and Instagram");
        Files.Root=Fresh();
    }
}
}
