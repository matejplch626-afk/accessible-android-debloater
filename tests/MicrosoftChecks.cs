using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
namespace Aad {
internal static partial class Tests {
    const string CloudFiles="com.microsoft.skydrive",Mail="com.microsoft.office.outlook",
        Excel="com.microsoft.office.excel",Edge="com.microsoft.emmx",UnknownMs="com.microsoft.unknown.test",
        Keyboard="com.touchtype.swiftkey",Suite="com.microsoft.office.officehubrow";
    static Report PickMs(Engine e,Scan s,params string[] ids){
        return e.Batch(s,ids,false,CancellationToken.None,_=>{},false,true,true);
    }
    static void MicrosoftChecks(){
        Files.Root=Fresh();
        Check(Files.Load("help").Contains("Alt+M")&&Files.Load("help").Contains("OneDrive")&&Files.Load("help").Contains("Outlook"),
            "Microsoft shortcuts and sync risks in embedded help");
        var all=db.Names.Keys.Where(p=>MicrosoftApps.Matches(p)&&p!=Keyboard).ToArray();
        Check(new[]{CloudFiles,Mail,Office,Excel,Suite,Edge,"com.microsoft.appmanager","com.microsoft.teams",
            "com.microsoft.office.powerpoint","com.microsoft.office.onenote","com.linkedin.android","com.skype.raider"}
            .All(p=>all.Contains(p)&&MicrosoftApps.Allowed(db,p))&&!MicrosoftApps.Matches("com.microsofttest.example")&&
            !MicrosoftApps.Matches("org.demo.microsoft.office")&&!MicrosoftApps.Allowed(db,UnknownMs),
            "Microsoft exact catalogue, aliases and namespace boundaries");
        var moto=new Fake(Game){Vendor="Motorola"};
        var me=new Engine(moto,db);
        using(var pane=new MainForm(me)){
            var phone=View(me);
            pane.Fill(phone,false,false,true);
            Check(phone.Microsoft.Count==0&&phone.Offer(Game)&&pane.ChosenIds(true).SequenceEqual(new[]{Game})&&
                !Children(pane).OfType<Button>().Single(b=>b.Text==Ui.MsButton).Enabled&&moto.Writes.Count==0,
                "Motorola without Microsoft has no empty action");
        }
        foreach(string api in new[]{"28","36","37"}){
            Files.Root=Fresh();
            var f=new Fake(Ordinary,AdCenter.CloudGl,"com.android.vending"){Api=api,Vendor="samsung"};
            foreach(string p in all)f.Add(p,p!=CloudFiles&&p!=Office&&p!=Mail&&p!=Suite);
            f.Add(Keyboard,false);f.Add(UnknownMs,false);
            f.Source[Office]="com.android.vending";f.Source[Mail]=AdCenter.CloudGl;
            f.Explicit.Add(CloudFiles);
            var e=new Engine(f,db);var v=View(e);
            Check(v.Microsoft.Count==all.Length+2&&all.All(v.Microsoft.Contains)&&
                !v.Offered.Concat(v.Review).Concat(AdCenter.Targets(v)).Any(MicrosoftApps.Matches)&&
                v.Offer(Ordinary)&&v.Offer(AdCenter.CloudGl)&&!f.Writes.Any(),"Microsoft SDK "+api+" separate full inventory");
            Check(new[]{Office,CloudFiles,Mail,Excel,Suite}.All(p=>v.MicrosoftChoices.Contains(p)&&v.DefaultDisable(p))&&
                v.MicrosoftInfo[Office].Contains(Ui.MsOther)&&v.MicrosoftInfo[Mail].Contains(Ui.MsPreload)&&
                v.MicrosoftInfo[Excel].Contains(Ui.MsSystem)&&
                new[]{Keyboard,UnknownMs,Edge}.All(p=>!v.MicrosoftChoices.Contains(p)),
                "Microsoft SDK "+api+" manual, unknown, partner and system provenance, Edge without alternative");
            Check(Batch(e,v,all).Skipped==all.Length&&Pick(e,v,all).Skipped==all.Length&&
                PickMs(e,v,Ordinary,AdCenter.CloudGl,UnknownMs,Keyboard,Edge).Skipped==5&&
                !f.Writes.Any(),"Microsoft SDK "+api+" separate action scopes including malicious selections");
            var r=PickMs(e,v,Office,CloudFiles,CloudFiles,Mail,Excel);
            Check(r.Problem==""&&r.Disabled==4&&r.Removed==0&&f.Writes.Count==4&&
                f.Writes.All(c=>c.StartsWith("pm disable-user --user 0 "))&&f.Disabled.SetEquals(new[]{Office,CloudFiles,Mail,Excel})&&
                !f.Removed.Any(),"Microsoft SDK "+api+" only checked apps, no removal, duplicate selection ignored");
            var off=View(e);var journal=new Journal(off.Device,db);
            Check(off.Microsoft.Contains(Office)&&!off.Available(Office)&&journal.Items[Office]=="D0"&&
                journal.Items[CloudFiles]=="D1"&&PickMs(e,off,Office).Skipped==1&&f.Writes.Count==4,
                "Microsoft SDK "+api+" disabled items visible, original states recorded");
            r=Batch(e,off,journal.Items.Keys,true);
            Check(r.Restored==4&&f.Disabled.Count==0&&f.Writes.Contains("pm default-state --user 0 "+Office)&&
                f.Writes.Contains("pm enable --user 0 "+CloudFiles)&&new Journal(v.Device,db).Items.Count==0,
                "Microsoft SDK "+api+" restore both states even for user installations");
        }
        Files.Root=Fresh();
        var noMain=new Fake(CloudFiles){Vendor="Motorola"};
        var single=new Engine(noMain,db);
        using(var pane=new MainForm(single)){
            pane.Fill(View(single),false);
            var ms=Children(pane).OfType<Button>().Single(x=>x.Text==Ui.MsButton);
            var click=typeof(Button).GetMethod("OnClick",BindingFlags.NonPublic|BindingFlags.Instance);
            click.Invoke(ms,new object[]{EventArgs.Empty});
            Check(pane.list.Enabled&&ms.Enabled&&pane.list.Items.Count==1&&pane.list.AccessibleName==Ui.MsList&&
                !pane.list.Items[0].Checked,"Microsoft button works with empty main list");
            pane.list.Items[0].Checked=true;
            click.Invoke(ms,new object[]{EventArgs.Empty});
            Check(pane.list.Items.Count==0&&!pane.ChosenIds(false).Any()&&!noMain.Writes.Any(),"Microsoft return button preserves empty main view");
        }
        var mixed=new Fake(Game,Office,Mail,CloudFiles){Vendor="samsung"};
        var mixedEngine=new Engine(mixed,db);var mix=View(mixedEngine);
        var bulk=Batch(mixedEngine,mix,mix.Offered);
        Check(bulk.Removed==1&&mixed.Writes.SequenceEqual(new[]{"pm uninstall -k --user 0 "+Game})&&
            mixed.Disabled.Count==0,"Microsoft excluded from bulk cleanup with real main-list operation on a mock Samsung");
        Files.Root=Fresh();
        var phone2=new Fake(Office,Game,CloudFiles,Mail,UnknownMs,Suite){Vendor="motorola"};
        phone2.Disabled.Add(Suite);
        var eng=new Engine(phone2,db);var s=View(eng);
        using(var window=new MainForm(eng)){
            var h=window.Handle;var listHandle=window.list.Handle;
            window.Fill(s,false);
            var b=Children(window).OfType<Button>().Single(x=>x.Text==Ui.MsButton);
            Check(b.Enabled&&window.ChosenIds(true).SequenceEqual(new[]{Game}),"Microsoft mode independent of OEM, main Alt+D excludes it");
            window.list.Items[0].Checked=true;
            window.Fill(s,false,false,true);
            Check(window.list.Items.Count==5&&window.list.AccessibleName==Ui.MsList&&b.Text==Ui.MsBack&&
                window.ChosenIds(false).Length==0&&window.ChosenIds(true).Length==0&&window.Change(true).IsCompleted&&
                window.Change(false).IsCompleted&&window.Change(true,true).IsCompleted&&!phone2.Writes.Any(),
                "Microsoft view opens unchecked with accessible name, no bulk action or ad action");
            var ctrl=new KeyEventArgs(Keys.Control|Keys.A);
            typeof(Control).GetMethod("OnKeyDown",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(window.list,new object[]{ctrl});
            Check(ctrl.SuppressKeyPress&&window.list.CheckedItems.Count==0,"Microsoft Ctrl+A unavailable");
            foreach(ListViewItem item in window.list.Items)if((string)item.Tag==UnknownMs||(string)item.Tag==Suite)item.Checked=true;
            Check(window.list.CheckedItems.Count==0&&window.Details(UnknownMs).Contains(Ui.Unverified)&&
                window.Details(Suite).Contains(Ui.MsOff),"Microsoft view-only and already off items cannot be checked");
            window.list.Items.Cast<ListViewItem>().First(i=>(string)i.Tag==CloudFiles).Checked=true;
            Check(window.ChosenIds(false).SequenceEqual(new[]{CloudFiles})&&window.Details(CloudFiles).Contains(Ui.MsWarning)&&
                window.Details(Mail).Contains(Ui.MsWarning)&&window.Findings().Contains(Ui.MsCanDisable),
                "Microsoft F2, F3 and selected-only action include sync warning and reason");
            window.Fill(s,false);
            Check(window.ChosenIds(false).SequenceEqual(new[]{Game}),"Microsoft toggling keeps main checks separate");
            window.Locate(Office,4);
            Check(window.list.AccessibleName==Ui.MsList&&window.ChosenIds(false).Length==0,"Microsoft re-entry clears previous checks");
            using(var inv=new InventoryForm(s,db,window.Font)){
                inv.group.SelectedIndex=6;
                Check(inv.rows.Items.Count==s.Microsoft.Count&&inv.Explanation(Office).Contains(Ui.MsCanDisable),"Microsoft filter includes both actionable and protected items");
                inv.search.Text=Office;
                Check(inv.Current==Office&&inv.go.Enabled&&inv.go.Text==Ui.MsGo,"Microsoft inventory routes to the right list");
            }
        }
        phone2.HiddenService.Add(Office);
        phone2.Access=CloudFiles+"/.Assist";
        phone2.Apps[Mail]=phone2.Apps[Game];
        Check(PickMs(eng,s,Office,CloudFiles,Mail).Skipped==3&&phone2.Writes.Count==0,
            "Microsoft rescan protects new reader, manifest service and shared UID");
        Files.Root=Fresh();
        var f2=new Fake(Office,Mail,Edge,Alternate,Web){Vendor="Motorola"};
        f2.Add(CloudFiles,false);
        var e2=new Engine(f2,db);
        string current=Alternate;
        f2.Override=c=>c.Contains("category.BROWSABLE")?new Result(0,current+"/.Main"):
            c=="dumpsys webviewupdate"?new Result(0,"Current WebView package (name, version): ("+Web+", 142)"):null;
        var old=View(e2);
        Check(old.MicrosoftChoices.Contains(Edge),"Microsoft Edge needs a different browser and WebView");
        current=Edge;
        Check(PickMs(e2,old,Edge).Skipped==1&&!f2.Writes.Any(),"Microsoft rechecks default browser");
        f2.Apps[Office]+=610;
        Check(PickMs(e2,old,Office).Skipped==1&&!f2.Writes.Any(),"Microsoft package UID replacement veto");
        f2.Override=c=>c.EndsWith("-a "+WatchGuard.CompanionAction)?new Result(0,Mail+"/.DeviceService"):null;
        Check(View(e2).MicrosoftChoices.Contains(Mail)&&!f2.Writes.Any(),"Microsoft PC companion is not a watch");
        f2.Override=c=>c=="dumpsys package "+Mail?new Result(0,"Package ["+Mail+"] (id):\n flags=[ SYSTEM ]\n User 0: installed=true hidden=false enabled=0\n android.permission.REQUEST_COMPANION_PROFILE_WATCH"):null;
        Check(PickMs(e2,old,Mail).Skipped==1&&!f2.Writes.Any(),"actual watch management remains protected even in the Microsoft list");
        f2.Override=null;
        f2.FailOff.Add(CloudFiles);
        var denied=PickMs(e2,old,CloudFiles);
        Check(denied.Skipped==1&&f2.Writes.SequenceEqual(new[]{"pm disable-user --user 0 "+CloudFiles})&&
            new Journal(old.Device,db).Items.Count==0,"Microsoft policy denial never falls back to removal");
        f2.Writes.Clear();
        var next=new Catalog();next.Withheld.Add(Mail);
        Check(PickMs(new Engine(f2,next),old,Mail).Skipped==1&&!f2.Writes.Any(),"Microsoft downloaded catalogue veto");
        f2.Removed.Add(Mail);
        new Journal(old.Device,next).Set(Mail,"R0");
        var restore=new Engine(f2,next);
        Check(Batch(restore,View(restore),new[]{Mail},true).Restored==1&&f2.Writes.SequenceEqual(new[]{"cmd package install-existing --user 0 "+Mail}),
            "Microsoft historical system removals remain recoverable");
        f2.Writes.Clear();f2.FailOff.Clear();f2.Override=c=>c=="dumpsys package "+CloudFiles?new Result(0,"Package ["+CloudFiles+"] (a):\n User 0: installed=true hidden=false enabled=0\n android.permission.BIND_DEVICE_ADMIN"):null;
        Check(!View(e2).Available(CloudFiles)&&PickMs(e2,old,CloudFiles).Skipped==1&&!f2.Writes.Any(),"Microsoft admin app protected despite exact name");
        f2.Override=null;
        var last=View(e2);
        f2.Transport="42";
        Check(PickMs(e2,last,CloudFiles).Problem!=""&&!f2.Writes.Any(),"Microsoft device change aborts");
    }
}
}
