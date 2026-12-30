using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Collections.Generic;

namespace Aad {
internal static partial class Tests {
    static void WatchChecks(){
        Files.Root=Fresh();
        const string wear="com.samsung.android.app.watchmanager",health="com.huawei.health",
            garmin="com.garmin.android.apps.connectmobile",link="com.realme.link",plugin="com.samsung.android.waterplugin";
        string[] labels={wear,health,garmin,link,plugin,"com.samsung.accessory","com.xiaomi.wearable",
            "com.xiaomi.hm.health","com.huami.watch.hmwatchmanager","com.motorola.watch","com.heytap.health.international",
            "com.google.android.apps.wear.companion","com.fitbit.FitbitMobile","com.hihonor.health","fi.polar.polarflow",
            "com.stt.android.suunto","com.yf.smart.coros.dist","com.samsung.wearable.watch25plugin",
            "com.vivo.exhealth","com.vivo.health","com.garmin.connectiq","com.transsion.healthlife","com.xun.xiaomikids",
            "com.oplayer.niceboyactive","com.xplora.xplorav2","com.noisefit","com.nothing.cmf.watch","com.watch.life"};
        Check(labels.All(WatchGuard.Known)&&WatchGuard.Known("com.fitbit.fitbitmobile")&&
            !new[]{"com.att.tv.watchtv","com.samsung.gpuwatchapp","org.weather.watch","net.test.fit","com.samsung.accessory.beansmgr","com.samsung.wearable.budsplugin","com.microsoft.appmanager",
              "com.samsung.android.watchmanager.fake","com.samsung.wearablesomething","com.google.android.projection.gearhead"}
                .Any(WatchGuard.Known),"watch guard explicit cross-brand IDs and namespace boundaries");
        var catalogues=db.Names.Keys.Where(WatchGuard.Known).ToArray();
        Check(catalogues.Length>=18&&new[]{wear,health,link,"com.sec.android.app.shealth"}.All(catalogues.Contains),
            "legacy entries kept readable for recovery even when catalogues recommend removal");
        var ids=labels.Union(WatchGuard.Ids).Union(catalogues).ToArray();
        var userApps=new Fake(Ordinary){Vendor="vivo"};
        foreach(var p in ids)userApps.Add(p,false);
        var installed=View(new Engine(userApps,db));
        Check(ids.All(p=>installed.Accessory(p)&&!installed.Available(p)&&!installed.SystemApps.Contains(p))&&
            userApps.Writes.Count==0,"watch guard covers intentionally installed apps regardless of phone brand");
        userApps.Override=c=>c.EndsWith("-a "+WatchGuard.CompanionAction)?new Result(1,"","unavailable"):null;
        var fallback=View(new Engine(userApps,db));
        Check(ids.All(p=>fallback.Accessory(p))&&fallback.Offer(Ordinary),"missing companion query leaves local rules active");
        foreach(var sdk in new[]{"28","36","37"}){
            Files.Root=Fresh();
            var f=new Fake(ids.Concat(new[]{Ordinary,Game}).ToArray()){Api=sdk,Vendor="motorola"};
            f.Override=c=>c.Contains("category.LAUNCHER")?new Result(0,String.Join("\n",ids.Select(p=>p+"/.Icon"))):null;
            var e=new Engine(f,db);var view=View(e);
            Check(view.Offered.Count==2&&view.Offer(Game)&&view.Offer(Ordinary)&&ids.All(p=>view.Accessory(p)&&!view.Available(p))&&
                f.Writes.Count==0,"watch guard SDK "+sdk+" keeps every matching app out of both lists");
            using(var inv=new InventoryForm(view,db,SystemFonts.MessageBoxFont)){
                inv.group.SelectedIndex=4;inv.search.Text="Garmin Connect";
                Check(inv.rows.Items.Count==1&&inv.Current==garmin&&!inv.go.Enabled&&inv.Explanation(garmin)==Ui.WatchProtected,
                    "watch guard SDK "+sdk+" searchable name, filter and spoken reason");
            }
            var attempted=e.Batch(view,ids,false,CancellationToken.None,_=>{},true,true);
            Check(attempted.Skipped==ids.Length&&attempted.Problem==""&&f.Writes.Count==0&&!new Journal(view.Device,db).Items.Any(),
                "watch guard SDK "+sdk+" injected expanded selection rejected without a journal entry");
            var normal=Batch(e,view,view.Offered.Concat(ids));
            Check(normal.Skipped==ids.Length&&f.Writes.Count==2&&f.Writes.All(c=>c.EndsWith(" "+Ordinary)||c.EndsWith(" "+Game)),
                "watch guard SDK "+sdk+" bulk removal keeps watches and still processes other apps");
        }
        Files.Root=Fresh();
        var phone=new Fake(health,link,wear){Vendor="Samsung"};
        phone.Disabled.Add(health);phone.Removed.Add(wear);
        var eng=new Engine(phone,db);var s=View(eng);
        Files.Atomic(Path.Combine(Files.Root,"obnova",s.Device.Key+".txt"),health+" D1\r\n"+wear+" R0");
        using(var inv=new InventoryForm(s,db,SystemFonts.MessageBoxFont)){
            inv.search.Text=health;
            Check(inv.go.Enabled&&inv.Explanation(health).Contains(Ui.InRecovery),"watch guard can still locate disabled legacy app");
        }
        var undo=Batch(eng,s,new[]{health,wear},true);
        Check(undo.Restored==2&&phone.Writes.SequenceEqual(new[]{"pm enable --user 0 "+health,"cmd package install-existing --user 0 "+wear}),
            "watch guard preserves legacy enable and install-existing operations");
        Files.Root=Fresh();
        var accessory=new Fake(Ordinary,Game,AdCenter.Opos);
        eng=new Engine(accessory,db);var before=View(eng);
        accessory.Override=c=>c.EndsWith("-a "+WatchGuard.CompanionAction)?
            new Result(0,Ordinary+"/.Accessory\n"+AdCenter.Opos+"/.DeviceService"):null;
        s=View(eng);
        Check(s.Offer(Game)&&s.Available(Ordinary)&&!s.Accessory(Ordinary)&&AdCenter.Targets(s).Contains(AdCenter.Opos),
            "a generic companion service does not indicate a watch");
        var compound=accessory.Override;
        accessory.Override=c=>c=="dumpsys package "+Ordinary?new Result(0,"Package ["+Ordinary+"] (id):\n flags=[ SYSTEM ]\n User 0: installed=true hidden=false enabled=0\n android.permission.REQUEST_COMPANION_PROFILE_WATCH"):compound(c);
        s=View(eng);
        Check(s.Accessory(Ordinary)&&Batch(eng,before,new[]{Ordinary}).Skipped==1&&accessory.Writes.Count==0,"watch registered after first scan prevents writes");
        accessory.Override=c=>c=="dumpsys package "+Ordinary?
            new Result(0,"Package ["+Ordinary+"] (id):\n flags=[ SYSTEM ]\n User 0: installed=true hidden=false enabled=0\n android.permission.REQUEST_COMPANION_PROFILE_WATCH"):null;
        var profile=View(eng);
        Check(profile.Accessory(Ordinary)&&!profile.Available(Ordinary)&&profile.Offer(Game),
            "watch profile without an exposed service excluded at scan time");
        int dumps=0;
        var watchReply=accessory.Override;
        accessory.Override=c=>c=="dumpsys package "+Ordinary&&++dumps>1?watchReply(c):null;
        Check(Batch(eng,before,new[]{Ordinary}).Skipped==1&&accessory.Writes.Count==0&&dumps==2,
            "watch profile in package dump independently blocks final operation");
        accessory.Override=null;
        Check(Batch(eng,s,new[]{Ordinary}).Skipped==1&&accessory.Writes.Count==0,
            "previously protected selection cannot become writable on rescan");
        var extra=new Fake(health,Game,Ordinary);
        extra.Override=c=>c.EndsWith("-a "+WatchGuard.CompanionAction)?
            new Result(0,"invalid response\n"+Game+"/.Companion\n"+Ordinary+"//not_a_component\nmissing.app/.Service"):null;
        var mixed=View(new Engine(extra,db));
        Check(!mixed.Companions.Any()&&mixed.Available(Game)&&mixed.Offer(Ordinary)&&mixed.Accessory(health),
            "unrelated companion and invalid rows do not mask other applications");
        Check(!WatchGuard.Declared("permission android.permission.BIND_COMPANION_DEVICE_SERVICE")&&
            !WatchGuard.Declared("action android.companion.CompanionDeviceService")&&!WatchGuard.Declared("android.permission.BLUETOOTH_CONNECT"),
            "generic companion permissions and Bluetooth do not imply a watch profile");
    }
}
}
