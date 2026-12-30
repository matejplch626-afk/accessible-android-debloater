using System;
using System.Linq;

namespace Aad {
internal static partial class Tests {
    static void RealmeGameChecks(){
        Files.Root=Fresh();
        var games=RealmePreloads.Games.Keys.ToArray();
        const string bubble="com.katanlabs.bubblepop", store="com.spotify.music";
        const string instant=RealmePreloads.Instant,magazine=RealmePreloads.Magazine;
        var f=new Fake(instant,magazine);
        foreach(var p in games.Concat(new[]{store}))f.Add(p,false);
        string launcher=String.Join("\n",games.Concat(new[]{store}).Select(p=>p+"/.Icon"));
        string mount="/dev/block/dm-1 /my_preload erofs ro,seclabel 0 0";
        string paths=String.Join("\n",games.Select(p=>"package:"+RealmePreloads.GameApk(p)+"="+p+"  installer=null"))+
            "\npackage:/my_preload/del-app/spotify_sea/com.spotify.music.apk=com.spotify.music  installer=null";
        string state="stopped=true notLaunched=true",version="70",extra="";
        bool settings=false;
        f.Override=c=>{
            if(c=="pm list packages -f -i --user 0")return new Result(0,paths);
            if(c=="cat /proc/mounts")return new Result(0,mount);
            if(c.Contains("category.LAUNCHER"))return new Result(0,launcher);
            if(c.StartsWith("cmd package resolve-activity")&&c.Contains("quickapp.management"))return new Result(0,instant+"/.setting.ui.QuickAppManageActivity");
            if(c=="am start --user 0 -W -a com.nearme.instant.quickapp.management -p "+instant){
                settings=true;return new Result(0,"Status: ok\nActivity: "+instant+"/.setting.ui.QuickAppManageActivity");
            }
            if(c=="dumpsys package "+magazine)return new Result(0,"Package ["+magazine+"] (abc):\n flags=[ SYSTEM ]\n User 0: installed=true enabled=0\n android.intent.category.HOME");
            if(!c.StartsWith("dumpsys package "))return null;
            var id=c.Split(' ').Last();
            if(!games.Contains(id)&&id!=store)return null;
            var path=id==store?"/my_preload/del-app/spotify_sea":"/my_preload/del-app/"+RealmePreloads.Games[id];
            return new Result(0,"Package ["+id+"] (abc):\n codePath="+path+"\n versionCode="+version+" minSdk=26 targetSdk=35\n splits=[base]\n"+
                " installerPackageName=null\n installerPackageUid=-1\n initiatingPackageName=null\n originatingPackageName=null\n packageSource=0\n"+
                " User 0: installed=true hidden=false "+(id==store?"stopped=false notLaunched=false":state)+" enabled=0\n    installReason=0\n"+extra);
        };
        var e=new Engine(f,db);var s=View(e);
        Check(s.Offered.Count==6&&games.All(p=>s.Offer(p)&&s.Game(p)&&!s.DisableOnly(p))&&s.Review.SequenceEqual(new[]{store}),"six realme games detected separately from apps on the same partition");
        Check(!s.Available(magazine)&&!s.Available(instant)&&s.InstantSettings&&s.Findings.Any(l=>l.Contains(Ui.HomeGuard))&&!settings&&f.Writes.Count==0,"HOME and InstantWeb explained and kept out of batch");
        using(var form=new MainForm(e)){
            form.Fill(s,false);
            Check(form.Details(bubble).Contains(Ui.GameWarning)&&form.Findings().Contains(Ui.InstantHelp),"game recovery warning and manual F4 guide");
        }
        e.OpenInstantSettings(s);Check(settings&&f.Writes.Count==0,"F4 opens only the verified management page without confirming anything");
        settings=false; f.Transport="52";bool refused=false;
        try{e.OpenInstantSettings(s);}catch(PhoneError){refused=true;}
        Check(refused&&!settings,"F4 fails closed on device change");f.Transport="41";
        f.Access=bubble+"/.Assist";Check(!View(e).Available(bubble),"custom accessibility service veto for OEM games");f.Access="com.google.android.marvin.talkback/.Reader";
        extra="android.intent.action.TTS_SERVICE";Check(!View(e).Available(bubble),"game cannot provide a speech engine");extra="";
        state="stopped=false notLaunched=false";
        Check(View(e).Review.Contains(bubble)&&Batch(e,s,games).Skipped==6&&f.Writes.Count==0,"played games excluded even if launched after scan");state="stopped=true notLaunched=true";
        version="71";Check(Batch(e,s,games).Skipped==6&&f.Writes.Count==0,"changed version excluded");version="70";
        string saved=mount;mount=mount.Replace(" ro,"," rw,");Check(View(e).Offered.Count==0,"writable partition veto");mount=saved;
        var original=paths;paths=paths.Replace("IAA_Bubblepop","other");Check(!View(e).Available(bubble),"wrong factory game path veto");paths=original;
        string originalLauncher=launcher;launcher="No activities found";Check(!View(e).Available(bubble),"missing launcher veto");launcher=originalLauncher;
        f.Vendor="OPPO";var sibling=View(e);Check(sibling.Offer(bubble),"verified game on a second manufacturer with the same partition layout");
        Check(sibling.InstantSettings&&!sibling.Available(instant),"InstantWeb management detected by activity on another brand");f.Vendor="realme";
        f.Api="37";Check(games.All(View(e).DisableOnly),"newer Android remains disable only");f.Api="36";
        f.After=_=>version="71";var r=Batch(e,View(e),games);
        Check(r.Removed==1&&r.Skipped==5&&f.Writes.Single()=="pm uninstall -k --user 0 --versionCode 70 "+games[0],"version locked per-user game removal and mid-batch revalidation");
        Check(Batch(e,View(e),new[]{games[0]},true).Skipped==1&&f.Writes.Count==1,"no reinstall if missing system copy");
        f.After=null;version="70";f.FailDelete.Add(games[1]);
        r=Batch(e,View(e),new[]{games[1]});Check(r.Disabled==1&&f.Disabled.Contains(games[1]),"rechecked fallback to disable if game uninstall fails");
        Check(Batch(e,View(e),new[]{games[1]},true).Restored==1,"disabled game restores from history");
        Files.Root=Fresh();
    }
    static void RealmeChecks(){
        Files.Root=Fresh();
        const string video="com.google.android.videos";
        var ids=new[]{Facebook,Insta,video};
        var f=new Fake();
        foreach(var p in ids)f.Add(p,false);
        const string root="/my_product/del-app-pre/";
        var dirs=new[]{"Facebook","InstagramStub","TV"};
        string mount="/dev/block/dm-1 /my_product erofs ro,seclabel,relatime 0 0";
        string paths="package:/system/framework/framework-res.apk=android  installer=null\n"+
            String.Join("\n",ids.Select((p,i)=>"package:"+root+dirs[i]+"/"+dirs[i]+".apk="+p+"  installer=null"));
        string launch="true",basePath=root,service="";
        f.Override=c=>{
            if(c=="pm list packages -f -i --user 0")return new Result(0,paths);
            if(c=="cat /proc/mounts")return new Result(0,mount);
            if(c.Contains("category.LAUNCHER"))return new Result(0,String.Join("\n",ids.Select(x=>x+"/.Icon")));
            int i=Array.FindIndex(ids,v=>c=="dumpsys package "+v);
            if(i<0)return null;
            return new Result(0,"Package ["+ids[i]+"] (abc):\n codePath="+basePath+dirs[i]+
                "\n versionCode=1 minSdk=21 targetSdk=36\n versionName=stub (132.0.26)\n flags=[ HAS_CODE ]"+
                "\n installerPackageName=null\n installerPackageUid=-1\n initiatingPackageName=null"+
                "\n originatingPackageName=null\n packageSource=0\n User 0: installed=true hidden=false suspended=false stopped=true notLaunched="+launch+
                " enabled=0\n    installReason=0\n"+service);
        };
        var e=new Engine(f,db);var s=View(e);
        Check(s.Offer(Facebook)&&s.Offer(Insta)&&s.Offered.Count==2&&s.Review.SequenceEqual(new[]{video})&&
            s.Offered.All(s.DisableOnly)&&f.Writes.Count==0,"realme read-only stubs only in bulk list, other factory titles in manual review");
        using(var form=new MainForm(e)){
            form.Fill(s,false);
            Check(form.Details(Insta).Contains(Ui.FactoryStub)&&form.Findings().Contains(Ui.FactoryStub)&&form.Details(Insta).Contains(Ui.NoCopyWarning),"realme F2 and F3 describe stub and distinguish normal disabling from explicit removal");
        }
        Check(RealmePreloads.Paths(paths+"\n"+paths).Count==0&&RealmePreloads.Paths(paths.Replace(root,"/data/app/")).Count==0&&
            RealmePreloads.Paths(paths.Replace("installer=null","installer=com.android.vending")).Count==0,
            "ambiguous, user and store paths are not factory evidence");
        Check(!RealmePreloads.ReadOnly(mount.Replace(" ro,"," rw,"))&&!RealmePreloads.ReadOnly(mount+"\n/dev/block/b /my_product/sub erofs ro 0 0")&&
            !RealmePreloads.ReadOnly(""),"unverified, overmounted or writable OEM partition is rejected");
        f.Vendor="other";Check(View(e).Offered.Count==0,"realme test is manufacturer-specific");f.Vendor="realme";
        service="android.permission.BIND_ACCESSIBILITY_SERVICE";Check(!View(e).Available(Insta),"realme accessibility veto");service="";
        f.Tts=Facebook+"/.Engine";Check(!View(e).Available(Facebook),"realme speech synthesis veto");f.Tts="com.google.android.tts/.Output";
        launch="false";Check(!View(e).Offer(Facebook)&&Batch(e,s,new[]{Facebook}).Skipped==1,"used stub cannot enter bulk action");launch="true";
        basePath="/data/app/";Check(!View(e).Available(Insta),"mismatched PackageManager code path rejected");basePath=root;
        Check(Batch(e,s,new[]{video}).Skipped==1&&f.Writes.Count==0,"bulk action cannot include other factory records");
        var r=Batch(e,s,new[]{Facebook,Insta});
        Check(r.Disabled==2&&r.Removed==0&&f.Writes.All(c=>c.StartsWith("pm disable-user --user 0 ")),"realme stubs only disabled");
        Check(Batch(e,View(e),new[]{Facebook,Insta},true).Restored==2,"realme stubs recoverable");
        f.After=_=>launch="false";
        r=Batch(e,View(e),new[]{Facebook,Insta});
        Check(r.Disabled==1&&r.Skipped==1&&!f.Disabled.Contains(Insta),"realme evidence refreshed between writes");
        Files.Root=Fresh();
    }
}
}
