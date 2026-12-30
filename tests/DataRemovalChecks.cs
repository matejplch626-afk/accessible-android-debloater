using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    const string SingleProfile="1 users:\n\n0: id=0, name=Owner, type=full.SYSTEM, flags=ADMIN|FULL|INITIALIZED|MAIN|PRIMARY|SYSTEM (running) (current) (visible)";
    const string EraseMarker="    hwflags=[ PARSE_IS_REMOVABLE_PREINSTALLED_APK ]\n";
    const string ExampleApk="/system/delapp/Example/Example.apk";
    sealed class ErasePhone:IAdb {
        public readonly Fake F=new Fake(Ordinary,SampleApp,Office,"com.hihonor.health");
        public string Profiles=SingleProfile,Marker=EraseMarker,Version="70",Mounts="/dev/block/dm-14 / erofs ro,seclabel 0 0",Path=ExampleApk;
        public bool BadHash,Deny;
        public Action AfterPull;
        public int Pulls;
        public ErasePhone(){
            F.Override=c=>{
                string p=c.Split(' ').Last();
                if(c=="cmd user list -v --all")return new Result(0,Profiles);
                if(c=="cat /proc/mounts")return new Result(0,Mounts);
                if(c.StartsWith("pm path --user 0 "))return new Result(0,"package:"+Path);
                if(c=="sha256sum "+ExampleApk)return new Result(0,Files.Hash(new MemoryStream(Encoding.ASCII.GetBytes("apk")))+"  "+ExampleApk);
                if(c.StartsWith("dumpsys package "))return new Result(0,"  Package ["+p+"] (bbfd):\n    codePath=/system/delapp/Example\n    versionCode="+Version+" minSdk=28\n"+
                    (p==Ordinary?Marker:"")+"    pkgFlags=[ SYSTEM HAS_CODE ]\n    User 0: installed=true hidden=false enabled=0");
                if(c=="pm uninstall --user 0 --versionCode 70 "+p||c=="pm uninstall --versionCode 70 "+p){
                    F.Writes.Add(c);
                    if(Deny)return new Result(1,"Failure [DELETE_FAILED_INTERNAL_ERROR]");
                    F.Removed.Add(p);return new Result(0,"Success");
                }
                return null;
            };
        }
        public Result Run(string line){
            string pre="-t "+F.Transport+" pull "+ExampleApk+" \"";
            if(line.StartsWith(pre)&&line.EndsWith(".apk.part\"")){
                Pulls++;
                File.WriteAllBytes(line.Substring(pre.Length,line.Length-pre.Length-1),Encoding.ASCII.GetBytes(BadHash?"wrong":"apk"));
                if(AfterPull!=null)AfterPull();
                return new Result(0,"");
            }
            return F.Run(line);
        }
    }
    static Report Erase(Engine e,Scan s,string p){
        return e.Batch(s,new[]{p},false,CancellationToken.None,_=>{},s.Review.Contains(p),false,s.MicrosoftChoices.Contains(p),true,false,true);
    }
    static void DataRemovalChecks(){
        Files.Root=Fresh();
        string updated="Packages:\n  Package ["+SampleApp+"] (1234):\n    versionCode=70 minSdk=28\n    flags=[ SYSTEM UPDATED_SYSTEM_APP ]\n    User 0: installed=true enabled=0\nHidden system packages:\n  Package ["+SampleApp+"] (9876):\n    versionCode=40 minSdk=28\n    flags=[ SYSTEM ]\n";
        Check(Scan.ActiveVersion(SampleApp,updated,true)=="70"&&Scan.ActiveVersion(SampleApp,updated.Replace("\n","\r\n"),true)=="70",
            "updated system app uses the active version instead of the hidden factory APK");
        Check(Scan.ActiveVersion(SampleApp,updated.Replace("UPDATED_SYSTEM_APP",""),true)==null&&Scan.ActiveVersion(SampleApp,updated,false)==null&&
            Scan.ActiveVersion(SampleApp,updated.Replace("(9876):","(9876):\n  Package [other]"),true)==null&&
            Scan.ActiveVersion(SampleApp,updated.Replace("versionCode=70","versionCode=20\n    versionCode=70"),true)==null,
            "ambiguous and mismatched version evidence rejected");
        Check(Scan.RemovableRoot(SampleApp,updated+EraseMarker)==null,"updated APK never qualifies for device-wide removal");
        Check(Engine.OnlyOwner(SingleProfile)&&!Engine.OnlyOwner("")&&!Engine.OnlyOwner(SingleProfile+"\n1: id=10")&&
            !Engine.OnlyOwner(SingleProfile.Replace("id=0","id=1"))&&!Engine.OnlyOwner(SingleProfile.Replace("1 users","2 users")),
            "device-wide removal requires exactly one full owner including hidden profiles");
        var a=new ErasePhone();a.F.Vendor="HONOR";
        var e=new Engine(a,db);var s=View(e);
        Check(s.WholeApks.Count==1&&s.WholeApks[Ordinary]==ExampleApk&&s.CanErase(SampleApp)&&a.Pulls==0&&a.F.Writes.Count==0,
            "read-only scan distinguishes per-user and removable factory APKs");
        using(var pane=new MainForm(e)){
            var h=pane.Handle;var lh=pane.list.Handle;
            pane.Fill(s,false);
            var preview=pane.ErasePreview(new[]{Ordinary,SampleApp});
            Check(preview.Contains(Ui.EraseWarning)&&preview.Contains(Ui.EraseWhole)&&preview.Contains(Ui.EraseOwner)&&preview.Contains(Ordinary)&&preview.Contains(SampleApp)&&
                pane.Details(Ordinary).Contains(Ui.EraseWhole)&&pane.Details(SampleApp).Contains(Ui.EraseOwner),"NVDA preview and F2 disclose each scope");
            pane.list.Items.Cast<ListViewItem>().Single(i=>(string)i.Tag==Ordinary).Checked=true;Application.DoEvents();
            var erase=Children(pane).OfType<Button>().Single(b=>b.Text==Ui.EraseButton);
            Check(erase.Enabled,"Alt+J is an explicit action");
            pane.Fill(s,true);Check(!erase.Enabled,"no erasure in recovery");
        }
        Check(!s.CanErase("com.hihonor.health")&&!s.CanErase("com.google.android.marvin.talkback")&&!s.CanErase("com.google.android.tts"),
            "watch, speech and reader protections apply to data removal");
        Check(e.Batch(s,new[]{Ordinary},false,CancellationToken.None,_=>{},eraseData:true).Skipped==1&&
            e.Batch(s,new[]{Ordinary},false,CancellationToken.None,_=>{},preferOff:true,manualRemove:true,eraseData:true).Skipped==1&&
            e.Batch(s,new[]{Ordinary},true,CancellationToken.None,_=>{},manualRemove:true,eraseData:true).Skipped==1&&!a.F.Writes.Any(),
            "cannot combine erasure with quick actions, disable or restore");
        a.Profiles=SingleProfile+"\n1: id=10";
        Check(Erase(e,s,Ordinary).Skipped==1&&a.Pulls==0&&!a.F.Writes.Any(),"new profile invalidates device-wide confirmation");
        var scoped=View(e);
        a.Profiles=SingleProfile;
        Check(Erase(e,scoped,Ordinary).Skipped==1&&!a.F.Writes.Any(),"never upgrade an approved per-user request");
        a.Version="71";
        Check(Erase(e,s,Ordinary).Skipped==1&&!a.F.Writes.Any(),"exact system version required across scans");
        a.Version="70";a.BadHash=true;
        var bad=Erase(e,s,Ordinary);
        Check(bad.Skipped==1&&bad.Log.ToString().Contains(Ui.EraseBackupFailed)&&!a.F.Writes.Any()&&!Directory.GetFiles(Files.Root,"*",SearchOption.AllDirectories).Any(),
            "failed APK hash prevents removal and clears the partial copy");
        a.BadHash=false;a.AfterPull=()=>a.Profiles="";
        Check(Erase(e,s,Ordinary).Skipped==1&&!a.F.Writes.Any(),"profile proof is repeated after the APK transfer");
        a.Profiles=SingleProfile;a.AfterPull=()=>a.Version="71";
        Check(Erase(e,s,Ordinary).Skipped==1&&!a.F.Writes.Any(),"version is rechecked after backup");
        a.Version="70";a.AfterPull=null;
        var ok=Erase(e,s,Ordinary);
        Check(ok.Removed==1&&a.F.Writes.Single()=="pm uninstall --versionCode 70 "+Ordinary&&ok.Log.ToString().Contains(Ui.ErasedWhole)&&
            Directory.GetFiles(Files.Root,"*.apk",SearchOption.AllDirectories).Length==3&&
            Directory.GetFiles(Files.Root,"*.apk",SearchOption.AllDirectories).All(f=>File.ReadAllText(f)=="apk")&&new Journal(s.Device,db).Items[Ordinary]=="R0",
            "device-wide confirmed removal, verified APK backup and recovery journal");
        foreach(string brand in new[]{"samsung","motorola","realme"}){
            Files.Root=Fresh();
            var phone=new ErasePhone{Marker=""};phone.F.Vendor=brand;
            var engine=new Engine(phone,db);var scan=View(engine);
            Check(Erase(engine,scan,SampleApp).Removed==1&&phone.F.Writes.Single()=="pm uninstall --user 0 --versionCode 70 "+SampleApp&&phone.Pulls==0,
                "no -k, owner only for ordinary apps on "+brand);
        }
        Files.Root=Fresh();
        var multi=new ErasePhone{Profiles="2 users:\n0: id=0\n1: id=10"};
        var me=new Engine(multi,db);
        Check(Erase(me,View(me),Ordinary).Removed==1&&multi.F.Writes.Single()=="pm uninstall --user 0 --versionCode 70 "+Ordinary&&multi.Pulls==0,
            "multiple profiles limit scope to the primary user even with the flag");
        a=new ErasePhone();a.F.Vendor="Other";e=new Engine(a,db);
        Check(View(e).WholeApks.ContainsKey(Ordinary),"equivalent package evidence works without a vendor name");
        a.Path=ExampleApk+"\npackage:/system/delapp/Example/split.apk";
        Check(!View(e).WholeApks.Any(),"split packages cannot use single APK backup");
        a.Path=ExampleApk;a.Mounts=a.Mounts.Replace("ro,","rw,");
        Check(!View(e).WholeApks.Any(),"writable mount excluded");
        a.Marker="    unrelated=PARSE_IS_REMOVABLE_PREINSTALLED_APK\n";a.Mounts=a.Mounts.Replace("rw,","ro,");
        Check(!View(e).WholeApks.Any(),"marker in arbitrary text ignored");
        a.Deny=true;
        Check(Erase(e,View(e),Office).Skipped==1&&a.F.Writes.Single()=="pm uninstall --user 0 --versionCode 70 "+Office,
            "Microsoft data removal refusal never falls back to disable");
        a.Version="unknown";
        Check(!View(e).CanErase(Ordinary),"no erase without exact version");
        a.Version="70";a.F.Api="37";
        Check(!View(e).CanErase(Ordinary)&&!View(e).WholeApks.Any(),"no erase on Android 17");
        a.F.Api="36";a.Marker=EraseMarker;a.F.Writes.Clear();a.Deny=false;
        Check(Batch(e,View(e),new[]{Ordinary}).Removed==1&&a.F.Writes.Single()=="pm uninstall -k --user 0 "+Ordinary&&a.Pulls==0,
            "quick cleanup retains original -k behavior for a marked preload");
    }
}
}
