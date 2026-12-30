using System;
using System.Linq;

namespace Aad {
internal static partial class Tests {
    static void HuaweiChecks() {
        const string reader="com.bjbyhd.screenreader_huawei";
        Check(Catalog.Banned(reader) && !db.Names.ContainsKey(reader) &&
            Catalog.Banned("com.example.screen_reader") && Catalog.Banned("org.vendor.text.to.speech"),
            "Huawei ScreenReader permanent veto and separated reader or speech names");
        Files.Root=Fresh();
        var phone=new Fake(reader,Game,Office,Ordinary){Vendor="HUAWEI",Model="EMUI test",Api="29",Release="10"};
        phone.Access="No services found";
        var engine=new Engine(phone,db);
        var scan=View(engine);
        Check(scan.Protected.Contains(reader) && !scan.Offer(reader) && !scan.Device.IsXiaomi,
            "Huawei reader remains protected even when the service query omits it");
        phone.Access=Office+"/.Assist";
        phone.Tts=Ordinary+"/.Synth";
        var report=Batch(engine,scan,new[]{reader,Office,Ordinary,Game});
        Check(report.Skipped==3 && report.Removed==1 &&
            phone.Writes.SequenceEqual(new[]{"pm uninstall -k --user 0 "+Game}),
            "EMUI batch protects built-in reader and unrelated third-party reader and TTS");
        phone.Writes.Clear();
        phone.HiddenService.Add(Game);
        report=Batch(engine,View(engine),new[]{Game},true);
        Check(!phone.Writes.Any() && report.Skipped==1 && new Journal(scan.Device,db).Items.ContainsKey(Game),
            "new accessibility declaration blocks install-existing and retains recovery");
        phone.HiddenService.Clear();
        phone.Explicit.Add(Game);
        var log=new Journal(scan.Device,db);
        log.Set(Game,"R1");
        phone.After=_=>phone.DefaultVoice=Game;
        report=Batch(engine,View(engine),new[]{Game},true);
        Check(report.Skipped==1 && phone.Writes.SequenceEqual(new[]{"cmd package install-existing --user 0 "+Game})
            && new Journal(scan.Device,db).Items.ContainsKey(Game),
            "speech engine that becomes default after restore is not enabled a second time");
        Files.Root=Fresh();
        phone=new Fake(Ordinary,Game){Vendor="HUAWEI",Api="37",Release="17"};
        engine=new Engine(phone,db);
        scan=View(engine);
        report=Batch(engine,scan,new[]{Ordinary,Game});
        phone.Writes.Clear();
        phone.After=_=>phone.DefaultVoice=Game;
        report=Batch(engine,View(engine),new[]{Ordinary,Game},true);
        Check(report.Restored==1 && report.Skipped==1 && phone.Writes.Count==1 &&
            phone.Disabled.Contains(Game) && new Journal(scan.Device,db).Items.ContainsKey(Game),
            "recheck the current speech engine between recovery items");
        Check(Files.Load("help").Contains("Huawei ScreenReader"),"Huawei protection documented");
    }
}
}
