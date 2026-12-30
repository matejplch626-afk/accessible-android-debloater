using System;
using System.Linq;

namespace Aad {
internal static partial class Tests {
    static void OemChecks(){
        Files.Root=Fresh();
        const string app="com.booking",store="com.samsung.android.themestore";
        var f=new Fake("com.android.settings",store);
        f.Add(app,false);
        string root="/product",folder="preload",actual="",mirror="",flags="ro",fs="erofs",listener="null",outcome="";
        bool copied=false,unknown=false,opened=false;
        string digest=new string('a',64);
        string source=digest;
        f.Override=c=>{
            if(c=="pm list packages -f -i --user 0"){
                mirror=root+"/"+folder+"/Partner/"+app+".apk";
                actual=copied?"/data/app/~~Alpha/com.booking-test/base.apk":mirror;
                return new Result(0,"package:"+actual+"="+app+"  installer="+(unknown?"com.android.vending":"null"));
            }
            if(c=="cat /proc/mounts")return new Result(0,"/dev/block/dm-3 "+root+" "+fs+" "+flags+",seclabel 0 0");
            if(c.StartsWith("find "))return new Result(0,mirror);
            if(c=="sha256sum "+actual)return new Result(0,digest+"  "+actual);
            if(c=="sha256sum "+mirror)return new Result(0,source+"  "+mirror);
            if(c.Contains("category.LAUNCHER"))return new Result(0,app+"/.Start\n"+store+"/.Main");
            if(c.EndsWith("enabled_notification_listeners"))return new Result(0,listener);
            if(c.EndsWith("android.service.notification.NotificationListenerService"))return new Result(0,store+"/.Monitor");
            if(c.StartsWith("cmd package resolve-activity")&&c.Contains("APPLICATION_DETAILS_SETTINGS"))return new Result(0,outcome);
            if(c=="am start --user 0 -W -a android.settings.APPLICATION_DETAILS_SETTINGS -d package:"+app+" -p com.android.settings"){
                opened=true;return new Result(0,"Status: ok\nActivity: com.android.settings/.AppInfo");
            }
            if(c=="dumpsys package "+app)return new Result(0,"Package ["+app+"] (abc):\n codePath="+actual.Substring(0,actual.LastIndexOf('/'))+
                "\n versionCode=70 targetSdk=35\n splits=[base]\n installerPackageName=null\n installerPackageUid=-1"+
                "\n initiatingPackageName=null\n originatingPackageName=null\n packageSource=0\n User 0: installed=true stopped=true notLaunched=true enabled=0\n installReason=0");
            return null;
        };
        var e=new Engine(f,db);
        foreach(var sample in new[]{"Samsung /prism preload ext4","Xiaomi /cust app erofs","Huawei /hw_product del-app erofs",
            "HONOR /product apps ext4","Motorola /oem preinstall ext4","OnePlus /my_preload del-app erofs",
            "vivo /vendor preload erofs","Nothing /system_ext app ext4","Google /product app erofs"}){
            var parts=sample.Split(' ');f.Vendor=parts[0];root=parts[1];folder=parts[2];fs=parts[3];
            var v=View(e);
            Check(v.Offer(app)&&v.FactoryApk(app)&&v.Review.Contains(store)&&!v.Offer(store)&&f.Writes.Count==0,
                "synthetic path, same factory rules regardless of brand: "+sample);
        }
        foreach(string p in new[]{"com.samsung.android.video","com.huawei.soundrecorder","com.motorola.audiorecorder",
            "com.oneplus.soundrecorder","com.vivo.soundrecorder","com.coloros.video","com.miui.videoplayer",
            "com.nothing.soundrecorder","com.lge.videoplayer","com.zte.videoplayer"})
            Check(db.ReviewOnly.Contains(p),"confirmed media review candidate "+p);
        Check(Catalog.Banned("com.example.screenreader")&&Catalog.Banned("com.example.tts")&&!db.Names.ContainsKey("com.samsung.android.themecenter"),
            "role protection and theme service veto");
        listener=store+"/.Monitor";Check(!View(e).Available(store),"active listener on another manufacturer");listener="null";
        flags="rw";Check(!View(e).Available(app),"reject writable custom partition");flags="ro";
        fs="tmpfs";Check(!View(e).Available(app),"reject unsupported partition");fs="ext4";
        unknown=true;Check(!View(e).Available(app),"no inference for user Play installations");unknown=false;
        copied=true;Check(View(e).Offer(app),"non-realme verified duplicate factory copy");
        source=new string('b',64);Check(!View(e).Available(app),"different APK rejected");source=digest;
        string good="/dev/block/dm-3 /product erofs ro,seclabel 0 0";
        const string cust="/version/cust/app/GoogleHome/GoogleHome.apk";
        Check(OemPreloads.Immutable(cust,"/dev/block/dm-24 /version erofs ro,seclabel 0 0")&&
            !OemPreloads.Immutable(cust,"/dev/block/dm-24 /version erofs rw,seclabel 0 0")&&
            !OemPreloads.ImagePath("/version/cust/data/GoogleHome/GoogleHome.apk"),"read-only OEM cust app directory only");
        Check(!OemPreloads.Immutable("/product/app/X/x.apk",good+"\n/dev/block/dm-5 /product/app ext4 rw 0 0")&&
            !OemPreloads.Immutable("/product/app/../x.apk",good)&&!OemPreloads.Immutable("/data/app/X/x.apk",good)&&
            !OemPreloads.CopyPath("/data/app/~~X/other.app-X/base.apk",app),"nested mounts, traversal and wrong app name rejected");
        var s=View(e);outcome="other.settings/.Control";bool refused=false;
        try{e.OpenAppSettings(s,app);}catch(PhoneError){refused=true;}
        Check(refused&&!opened,"F6 rejects third-party activity");
        outcome="com.android.settings/.AppInfo";e.OpenAppSettings(s,app);
        Check(opened&&f.Writes.Count==0,"F6 opens only system app details and never clicks controls");
        f.Tts=app+"/.Voice";opened=false;refused=false;
        try{e.OpenAppSettings(s,app);}catch(PhoneError){refused=true;}
        Check(refused&&!opened&&!View(e).Available(app),"F6 and scan reject a new speech engine");
        Files.Root=Fresh();
    }
}
}
