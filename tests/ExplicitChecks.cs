using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
namespace Aad {
internal static partial class Tests {
    static void ExplicitChecks(){
        Files.Root=Fresh();
        const string portal="com.hihonor.hnmagicportal",cloud="com.microsoft.skydrive",store="com.aura.oobe.samsung";
        var f=new Fake(Office,portal,Ordinary,store);
        f.Add(cloud,false);f.Add(Game,false);f.Source[Game]=store;
        int version=70;
        string off="3",extra="";
        f.Disabled.UnionWith(new[]{Office,portal,Ordinary});
        f.Override=c=>{
            if(c.Contains("category.LAUNCHER"))return new Result(0,c.Contains("--query-flags 512")?Ordinary+"/.Main":"No activities found");
            if(!c.StartsWith("dumpsys package "))return null;
            var p=c.Split(' ').Last();
            return new Result(0,"Package ["+p+"] (id):\n flags=[ "+(f.SystemSet.Contains(p)?"SYSTEM ":"")+"HAS_CODE ]\n versionCode="+version+" minSdk=23\n User 0: installed="+(f.Removed.Contains(p)?"false":"true")+" hidden=false enabled="+(f.Disabled.Contains(p)?off:"0")+"\n"+extra);
        };
        var e=new Engine(f,db);var s=View(e);
        Check(s.MicrosoftChoices.Contains(Office)&&s.Review.Contains(portal)&&s.Review.Contains(Ordinary)&&
            !s.Offer(Ordinary)&&s.CanRemoveSelected(Office)&&s.CanRemoveSelected(portal)&&s.CanRemoveSelected(Ordinary),
            "already disabled apps are available only for explicit per-user removal");
        Check(PickMs(e,s,Office).Skipped==1&&Batch(e,s,new[]{Ordinary}).Skipped==1&&!f.Writes.Any(),
            "cannot disable twice or bulk-remove previously disabled apps");
        using(var pane=new MainForm(e)){
            var h=pane.Handle;var listHandle=pane.list.Handle;
            pane.Fill(s,false,false,true);
            pane.list.Items.Cast<ListViewItem>().Single(i=>(string)i.Tag==Office).Checked=true;Application.DoEvents();
            var buttons=Children(pane).OfType<Button>().ToList();
            Check(pane.Details(Office).Contains(Ui.DisabledRemove)&&buttons.Single(b=>b.Text==Ui.ManualDelete).Enabled&&
                !buttons.Single(b=>b.Text==Ui.DisableChecked).Enabled,"disabled Microsoft app has a spoken removal-only option");
            Check(pane.Details(cloud).Contains(Ui.NoCopyWarning),"manual irreversible risk announced before action");
            pane.Fill(s,false);
            Check(pane.Details(Game).Contains(Ui.MainNoCopy)&&pane.Details(Game).Contains(Ui.NoCopyWarning),
                "partner details distinguish normal disabling and explicit removal");
        }
        using(var pane=new MainForm(e)){
            pane.Fill(s,false);
            Check(pane.Details(Game).Contains(Ui.ReturnHint)&&pane.Details(Game).Contains(Ui.NoCopyWarning),
                "main F2 preserves loss warning alongside update caveat");
            pane.Fill(s,false,true);
            Check(pane.Details(portal).Contains(Ui.ReturnHint)&&pane.Details(portal).Contains(Ui.DisabledRemove),
                "review F2 explains return after reboot or update for disabled app");
            pane.Fill(s,false,false,true);
            using(var inv=new InventoryForm(s,db,pane.Font)){
                Check(pane.Details(Office).Contains(Ui.ReturnHint)&&inv.Explanation(Office).Contains(Ui.ReturnHint)&&
                    !inv.Explanation("com.google.android.marvin.talkback").Contains(Ui.ReturnHint),
                    "Microsoft F2 and inventory give targeted hints and omit protected readers");
            }
            f.Api="37";var newer=View(e);
            pane.Fill(newer,false,false,true);
            Check(!pane.Details(cloud).Contains(Ui.ReturnHint),"no explicit removal hint for disable-only mode");
            f.Api="36";
        }
        Check(Files.Load("help").Contains("HONOR Magic8 Lite")&&Files.Load("help").Contains("SwiftKey")&&
            Files.Load("help").Contains("Alt+N")&&Files.Load("help").Contains("Alt+E"),"F1 distinguishes a verified reboot from future updates");
        off="2";Check(!View(e).CanRemoveSelected(Office)&&!View(e).Available(portal),"do not assume system-disabled is user-disabled");
        off="3";extra="android.permission.BIND_ACCESSIBILITY_SERVICE";
        Check(!View(e).Available(portal)&&!View(e).Available(Office),"disabled accessibility permissions still veto removal");
        extra="";f.Disabled.Remove(Office);
        Check(RemoveChecked(e,s,true,Office).Skipped==1&&!f.Writes.Any(),"disabled to active race vetoes the batch");
        f.Disabled.Add(Office);
        var r=RemoveChecked(e,s,true,Office);
        Check(r.Removed==1&&new Journal(s.Device,db).Items[Office]=="R3"&&
            f.Writes.SequenceEqual(new[]{"pm uninstall -k --user 0 "+Office}),"no intermediate enabling when removing a disabled app");
        f.Disabled.Remove(Office);
        var undo=View(e);
        using(var pane=new MainForm(e)){
            pane.Fill(undo,true);
            Check(pane.Details(Office).Contains(Ui.UndoOff),"recovery identifies original disabled state");
        }
        r=Batch(e,undo,new[]{Office},true);
        Check(r.Restored==1&&f.Disabled.Contains(Office)&&f.Writes.Last()=="pm disable-user --user 0 "+Office&&
            !new Journal(s.Device,db).Items.Any(),"restoring a previously disabled app preserves the prior disabled state");
        new Journal(s.Device,db).Set(portal,"D1");
        f.FailDelete.Add(portal);
        Check(RemoveChecked(e,s,false,portal).Skipped==1&&new Journal(s.Device,db).Items[portal]=="D1",
            "Android denial preserves previous AAD recovery");
        f.FailDelete.Clear();
        Check(RemoveChecked(e,s,false,portal).Removed==1&&new Journal(s.Device,db).Items[portal]=="R1"&&
            Batch(e,View(e),new[]{portal},true).Restored==1&&f.Writes.Last()=="pm enable --user 0 "+portal,
            "upgrading an AAD disable to removal retains original explicit enabled state");
        f.Writes.Clear();
        Check(s.CanRemoveSelected(cloud)&&s.CanRemoveSelected(Game)&&s.DisableOnly(Game)&&
            RemoveChecked(e,s,true,cloud).Skipped==1&&e.Batch(s,new[]{Game},false,CancellationToken.None,_=>{},false,false,false,true).Skipped==1&&!f.Writes.Any(),
            "non-system removal requires additional opt-in in both lists");
        version=71;
        Check(e.Batch(s,new[]{cloud},false,CancellationToken.None,_=>{},false,false,true,true,true).Skipped==1&&
            !f.Writes.Any(),"version replacement cancels optional no-copy removal");
        version=70;
        Check(e.Batch(s,new[]{Game},false,CancellationToken.None,_=>{},false,false,false,true,true).Removed==1&&
            f.Writes.Single()=="pm uninstall -k --user 0 --versionCode 70 "+Game,"explicit partner removal uses exact version and owner");
        Check(e.Batch(s,new[]{cloud},false,CancellationToken.None,_=>{},false,false,true,true,true).Removed==1&&
            f.Writes.Last()=="pm uninstall -k --user 0 --versionCode 70 "+cloud,"separately confirmed Microsoft non-system removal");
        r=Batch(e,View(e),new[]{cloud,Game},true);
        Check(r.Skipped==2&&r.Restored==0&&f.Writes.Count==2&&r.Log.ToString().Contains(Ui.GameRestore),
            "no fictional restoration when the package has no system copy");
        Check(Scan.ExactVersion(" versionCode=70\n versionCode=71")==null&&Scan.ExactVersion("versionCode=1x")==null,
            "reject ambiguous and malformed version codes");
    }
}
}
