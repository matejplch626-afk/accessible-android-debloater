using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    static void XiaomiChecks() {
        const string global = "com.miui.msa.global", local = "com.miui.systemAdSolution";
        const string security = "com.miui.securitycenter", themes = "com.android.thememanager";
        const string off = "pm disable-user --user 0 ";
        Check(new[]{global,local}.All(p=>db.Names.ContainsKey(p) && db.Origin[p].Contains("UAD-ng") &&
            db.Origin[p].Contains("Android Debloat List")), "both Xiaomi ad packages approved by both catalogues");
        foreach (var vendor in new[]{"Xiaomi","redmi","POCO"}) {
            Files.Root=Fresh();
            var phone=new Fake(global,local,Game,security,themes,"com.miui.msa.global.clone"){Vendor=vendor};
            phone.Explicit.Add(local);
            var engine=new Engine(phone,db);
            var scan=View(engine);
            var targets=XiaomiAds.Targets(scan);
            Check(targets.SequenceEqual(new[]{global,local}) && scan.Offer(Game) && phone.Writes.Count==0,
                vendor+" read-only scan isolates both exact system ad packages");
            string guide=XiaomiAds.Guide(scan,db);
            Check(guide.Contains(Ui.AdsSecurity) && guide.Contains(Ui.AdsThemes) &&
                !guide.Contains(Ui.AdsBrowser) && !guide.Contains(Ui.AdsMusic) && guide.Contains(Ui.AdsLimits),
                vendor+" per-app guidance follows installed apps");
            var report=Batch(engine,scan,targets);
            Check(report.Disabled==2 && report.Removed==0 && report.Problem=="" &&
                phone.Writes.SequenceEqual(new[]{off+global,off+local}) && report.Log.ToString().Contains(Ui.AdsVerified),
                vendor+" only disables services, Android 16");
            var after=View(engine);
            Check(!XiaomiAds.Targets(after).Any() && XiaomiAds.Guide(after,db).Contains(Ui.AdsAlreadyOff),
                vendor+" reports disabled state without offering duplicate action");
            phone.Api="37";phone.Release="17";phone.Writes.Clear();
            report=Batch(engine,View(engine),targets,true);
            Check(report.Restored==2 && phone.Writes.SequenceEqual(new[]{
                "pm default-state --user 0 "+global,"pm enable --user 0 "+local}) &&
                new Journal(scan.Device,db).Items.Count==0, vendor+" recovery after OS upgrade");
        }

        Files.Root=Fresh();
        var f=new Fake(global,local,Game){Vendor="POCO",Api="37",Release="17"};
        f.FailOff.Add(global);
        var e=new Engine(f,db);var s=View(e);
        var r=Batch(e,s,XiaomiAds.Targets(s));
        Check(r.Skipped==1 && r.Disabled==1 && f.Writes.SequenceEqual(new[]{off+global,off+local}) &&
            r.Log.ToString().Contains(Ui.AdsManualHint) && new Journal(s.Device,db).Items.Keys.SequenceEqual(new[]{local}),
            "HyperOS refusal does not trigger a workaround or affect the next service");
        Files.Root=Fresh();
        f=new Fake(global){Vendor="Xiaomi"};f.FakeSuccess.Add(global);e=new Engine(f,db);s=View(e);
        r=Batch(e,s,s.Offered);
        Check(r.Disabled==0 && r.Skipped==1 && !r.Log.ToString().Contains(Ui.AdsVerified) &&
            !new Journal(s.Device,db).Items.Any(), "unconfirmed ad disable never counted as success");

        f=new Fake(global,local){Vendor="Xiaomi-compatible"};e=new Engine(f,db);s=View(e);
        r=Batch(e,s,new[]{global,local});
        Check(!s.Device.IsXiaomi && !s.Offered.Any() && !f.Writes.Any() && r.Skipped==2,
            "manufacturer substring and spoofed selection rejected");
        f=new Fake(Promo){Vendor="Xiaomi"};f.Add(global,false);f.Source[global]=Promo;
        s=View(new Engine(f,db));
        Check(!s.Offer(global) && !XiaomiAds.Targets(s).Any() && XiaomiAds.Guide(s,db).Contains(Ui.AdsMissing),
            "partner-installed lookalike excluded and manual guide available");
        f=new Fake(global,local){Vendor="Redmi",Access=global+"/.Reader",Tts=local+"/.Voice"};
        e=new Engine(f,db);s=View(e);r=Batch(e,s,new[]{local,global});
        Check(!XiaomiAds.Targets(s).Any() && r.Skipped==2 && f.Writes.Count==0 &&
            XiaomiAds.Guide(s,db).Contains(Ui.AdsProtected), "speech protection overrides Xiaomi ID");
        f=new Fake(global,local){Vendor="Xiaomi"};f.HiddenService.Add(global);
        f.Add("org.shared.test",true,f.Apps[local]);s=View(new Engine(f,db));
        Check(!s.Offered.Any(), "declared service and shared UID suppress ad shortcut targets");
        f=new Fake(global,Game){Vendor="POCO"};e=new Engine(f,db);s=View(e);
        f.DefaultVoice=global;r=Batch(e,s,XiaomiAds.Targets(s));
        Check(r.Skipped==1 && !f.Writes.Any(), "voice changed before Xiaomi action");
        f.DefaultVoice="com.google.android.tts";
        using(var window=new MainForm(e)){
            IntPtr formHandle=window.Handle;
            IntPtr listHandle=window.list.Handle;
            window.Fill(s,false);
            var button=Children(window).OfType<Button>().Single(b=>b.Text==Ui.AdsButton);
            var status=Children(window).OfType<TextBox>().Single();
            Check(button.Enabled && status.Text.Contains("Alt+X") && window.Details(global).Contains(Ui.AdsDetails),
                "Alt+X and F2 available on Xiaomi family");
            window.list.Items.Cast<ListViewItem>().First(i=>(string)i.Tag==Game).Checked=true;
            Application.DoEvents();
            var run=window.Change(false,true);
            bool announced=status.Text.Contains(Ui.AdsCountdown) && status.Text.Contains("1.");
            window.CancelBatch();
            var clock=Stopwatch.StartNew();
            while(!run.IsCompleted && clock.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(5);}
            Check(announced && run.IsCompleted && !run.IsFaulted && !f.Writes.Any() &&
                window.list.CheckedItems.Count==1, "Xiaomi-only countdown, Escape and unrelated selection");
            window.Fill(s,true);
            Check(!button.Enabled, "ad action unavailable during recovery");
            window.Fill(View(new Engine(new Fake(Game),db)),false);
            Check(button.Enabled && status.Text.Contains("Alt+X"), "manufacturer guidance on realme");
        }
        r=Batch(e,s,s.Offered);
        Check(r.Disabled==1 && r.Removed==1 && f.Writes.Contains(off+global) &&
            f.Writes.Contains("pm uninstall -k --user 0 "+Game), "mixed Android 16 batch disables MSA and preserves normal policy");
        Files.Root=Fresh();
        f=new Fake(global){Vendor="Xiaomi"};f.Removed.Add(global);
        e=new Engine(f,db);s=View(e);
        Files.Atomic(Path.Combine(Files.Root,"obnova",s.Device.Key+".txt"),global+" R0");
        r=Batch(e,s,new[]{global},true);
        Check(r.Restored==1 && f.Writes.Single()=="cmd package install-existing --user 0 "+global,
            "restore legacy MSA removal from AAD 1.1.1");
        string help=Files.Load("help");
        Check(help.Contains("Alt+X") && help.Contains("POCO") && help.Contains(global) && help.Contains(local),
            "Xiaomi scope and per-app help embedded");
    }
}
}
