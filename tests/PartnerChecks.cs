using System;
using System.Linq;

namespace Aad {
internal static partial class Tests {
    static void PartnerChecks(){
        Files.Root=Fresh();
        const string shop=RealmePreloads.Shopping, service=RealmePreloads.AmazonService, direct="com.spotify.music";
        const string theme=RealmePreloads.Theme, video=RealmePreloads.Video, recorder=RealmePreloads.Recorder;
        var f=new Fake(theme,video,recorder);
        var extras=new[]{shop,service,direct};
        foreach(string p in extras)f.Add(p,false);
        const string dir="/my_preload/del-app/spotify_sea/";
        const string monitor=theme+"/"+RealmePreloads.ThemeListener;
        const string query="queriesIntents=[Intent { act=android.speech.RecognitionService }]";
        string role="null",listener=monitor,speech="No services found",manifest=query;
        string hash=new string('a',64),factory=hash;
        bool used=false,launch=true;
        f.Override=c=>{
            if(c=="pm list packages -f -i --user 0")return new Result(0,String.Join("\n",extras.Select(p=>
                "package:"+(p==direct?dir+p+".apk":RealmePreloads.AppCopy(p))+"="+p+"  installer=null")));
            if(c=="cat /proc/mounts")return new Result(0,"/dev/block/dm-3 /my_preload erofs ro,seclabel 0 0");
            if(c.StartsWith("find /my_preload "))return new Result(0,"");
            if(c.StartsWith("sha256sum "))return new Result(0,(c.Contains("/data/app/")?hash:factory)+"  "+c.Substring(10));
            if(c.Contains("category.LAUNCHER"))return new Result(0,theme+"/.Icon\n"+video+"/.Icon\n"+recorder+"/.Icon\n"+direct+"/.Icon"+(launch?"\n"+shop+"/.Icon":""));
            if(c.EndsWith("enabled_notification_listeners"))return new Result(0,role);
            if(c.EndsWith("android.service.notification.NotificationListenerService"))return new Result(0,listener);
            if(c.EndsWith("android.speech.RecognitionService"))return new Result(0,speech);
            if(c=="dumpsys package "+theme)return new Result(0,"Package ["+theme+"] (id):\n codePath=/product/priv-app/KeKeThemeSpace\n"+
                " fba12bf "+monitor+" filter 2aa5d8c permission android.permission.BIND_NOTIFICATION_LISTENER_SERVICE\n"+
                " flags=[ SYSTEM ]\n User 0: installed=true hidden=false enabled=0");
            if(!c.StartsWith("dumpsys package "))return null;
            string id=c.Split(' ').Last();
            if(!extras.Contains(id))return null;
            return new Result(0,"Package ["+id+"] (id):\n codePath="+(id==direct?dir.TrimEnd('/'):"/data/app/"+id)+
                "\n versionCode=70 targetSdk=35\n splits=[base]\n installerPackageName=null\n installerPackageUid=-1"+
                "\n initiatingPackageName=null\n originatingPackageName=null\n packageSource=0\n User 0: installed=true stopped=true notLaunched="+
                (used?"false":"true")+" enabled=0\n installReason=0\n"+(id==shop?manifest:""));
        };
        var e=new Engine(f,db);var s=View(e);
        Check(s.Offered.Count==4&&s.Offer(theme)&&extras.All(p=>s.Partner(p)&&s.Offer(p)&&!s.DisableOnly(p))&&f.Writes.Count==0,
            "factory partners, identical copied APKs and unused theme monitor detected");
        Check(s.Review.Count==2&&new[]{video,recorder}.All(p=>s.Review.Contains(p)&&s.DefaultDisable(p)),"reviewed media warnings require manual choice, default disable");
        Check(Batch(e,s,new[]{recorder,video}).Skipped==2&&f.Writes.Count==0,"media not in ordinary blind removal");
        factory=new string('b',64);Check(!View(e).Available(shop)&&!View(e).Available(service)&&View(e).Offer(direct),"tampered mirror blocked separately");
        factory="";Check(!View(e).Available(shop),"missing factory hash fails closed");factory=hash;
        role=monitor;Check(!View(e).Offer(theme),"active theme listener protected");
        role="bad";Check(!View(e).Offer(theme),"unreadable listener state protected");role="null";
        listener=theme+"/.Different";Check(!View(e).Offer(theme),"other listener declaration protected");listener=monitor;
        f.Access=theme+"/.Accessibility";Check(!View(e).Offer(theme),"theme listener handling cannot remove accessibility protection");f.Access="com.google.android.marvin.talkback/.Reader";
        f.Tts=shop+"/.Voice";Check(!View(e).Available(shop),"copied app with voice engine protected");f.Tts="com.google.android.tts/.Output";
        speech=shop+"/.Speech";Check(!View(e).Available(shop),"real speech recognition provider protected despite query");speech="No services found";
        manifest=query+"\n android.speech.RecognitionService";Check(!View(e).Available(shop),"manifest service declarations remain protected");manifest=query;
        launch=false;Check(!View(e).Available(shop)&&View(e).Offer(service),"only the exact verified distribution component needs no launcher");launch=true;
        used=true;Check(!View(e).Offer(direct)&&View(e).Review.Contains(direct)&&!View(e).Offer(service),"used partner kept out of bulk removal");used=false;
        f.After=_=>factory=new string('b',64);
        var r=Batch(e,View(e),new[]{service,direct,shop});
        Check(r.Removed==1&&r.Skipped==2&&f.Writes.Single()=="pm uninstall -k --user 0 --versionCode 70 "+direct,
            "copied APK hashes rechecked per removal, manager last");
        f.After=null;factory=hash;
        r=Pick(e,View(e),recorder,video);
        Check(r.Disabled==2&&r.Removed==0&&Batch(e,View(e),new[]{recorder,video},true).Restored==2,"recorder and videos reversible");
        Files.Root=Fresh();
    }
}
}
