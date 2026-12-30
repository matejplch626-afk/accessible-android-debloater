using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    static bool Denied(Action operation){
        try{operation();return false;}catch(PhoneError){return true;}
    }
    static void AdsChecks(){
        SamsungSetupChecks();
        const string off="pm disable-user --user 0 ";
        var samsung=new[]{AdCenter.Cloud,AdCenter.CloudGl,AdCenter.SamsungDti};
        var moto=new[]{AdCenter.Moto,AdCenter.MotoDti};
        string[] known=samsung.Concat(moto).Concat(new[]{AdCenter.Opos,XiaomiAds.Global,XiaomiAds.System}).ToArray();
        foreach(var make in new[]{"samsung","Motorola","OPPO","realme"}){
            Files.Root=Fresh();
            var expected=make=="samsung"?samsung:make=="Motorola"?moto:new[]{AdCenter.Opos};
            var phone=new Fake(known.Concat(new[]{Game,AdCenter.Galaxy,AdCenter.Weather,AdCenter.Glance,
                "com.aura.oobe.samsung.clone","com.android.adservices.api"}).ToArray()){Vendor=make};
            var first=expected[0];phone.Explicit.Add(first);
            var e=new Engine(phone,db);var s=View(e);
            Check(AdCenter.Targets(s).SequenceEqual(expected)&&!phone.Writes.Any()&&
                known.Except(expected).All(p=>!s.Offer(p))&&s.Offer(Game),make+" exact brand, system services and read-only scan");
            Check(!AdCenter.Selection(s,new string[0]).Any()&&!AdCenter.Selection(s,new[]{first,Game}).Any()&&
                AdCenter.Selection(s,new[]{first,first}).SequenceEqual(new[]{first}),make+" scoped selection never expands");
            var r=Batch(e,s,AdCenter.Selection(s,new[]{first}));
            Check(r.Disabled==1&&r.Removed==0&&phone.Writes.SequenceEqual(new[]{off+first})&&
                new Journal(s.Device,db).Items[first]=="D1",make+" disable only with original explicit state");
            var now=View(e);
            Check(AdCenter.Guide(now,db).Contains(Ui.AdsAlreadyOff)&&!AdCenter.Targets(now).Contains(first),make+" no repeat disable");
            phone.Api="37";phone.Release="17";
            r=Batch(e,View(e),new[]{first},true);
            Check(r.Restored==1&&phone.Writes.Last()=="pm enable --user 0 "+first,make+" verified restore after Android upgrade");
            phone.Api="36";phone.Release="16";phone.Writes.Clear();
            r=Batch(e,View(e),AdCenter.Targets(s));
            Check(r.Disabled==expected.Length&&r.Skipped==0&&phone.Writes.SequenceEqual(expected.Select(p=>off+p)),
                make+" all services excludes games, stores, weather and clones");
            phone.Writes.Clear();Batch(e,View(e),expected,true);
            phone.Writes.Clear();phone.Access=first+"/.Reader";
            Check(!AdCenter.Targets(View(e)).Contains(first)&&Batch(e,s,new[]{first}).Skipped==1&&!phone.Writes.Any(),
                make+" accessibility change before write");
        }

        Files.Root=Fresh();
        var f=new Fake(AdCenter.Cloud){Vendor="Samsung Mobile"};
        Check(!AdCenter.Visible(View(new Engine(f,db)).Device)&&!f.Writes.Any(),"reject OEM substring");
        f=new Fake(AdCenter.Moto){Vendor="motorola"};f.HiddenService.Add(AdCenter.Moto);
        var eng=new Engine(f,db);var view=View(eng);
        Check(AdCenter.Guide(view,db).Contains(Ui.AdsProtected)&&!AdCenter.Targets(view).Any(),"hidden services protected");
        f.HiddenService.Clear();f.Add("com.shared.uid",true,f.Apps[AdCenter.Moto]);
        Check(!AdCenter.Targets(View(eng)).Any(),"shared UID protected on Motorola");
        f=new Fake(){Vendor="motorola"};f.Add(AdCenter.Moto,false);eng=new Engine(f,db);
        Check(!AdCenter.Targets(View(eng)).Any(),"ignore third party lookalike");
        f=new Fake(AdCenter.Opos);f.FailOff.Add(AdCenter.Opos);eng=new Engine(f,db);view=View(eng);
        var failed=Batch(eng,view,new[]{AdCenter.Opos});
        Check(failed.Skipped==1&&!new Journal(view.Device,db).Items.Any()&&f.Writes.SequenceEqual(new[]{off+AdCenter.Opos}),
            "realme refusal no retries, removal or false success");
        f=new Fake(AdCenter.VivoMagazine,"com.vivo.appstore",AdCenter.Opos){Vendor="vivo"};
        eng=new Engine(f,db);view=View(eng);
        Check(AdCenter.Visible(view.Device)&&!AdCenter.Targets(view).Any()&&
            AdCenter.Guide(view,db).Contains(Ui.AdVivoGuide)&&AdCenter.Apps(view).Count==2,"vivo advice only");
        f=new Fake(RealmePreloads.Magazine,"com.heytap.market");f.Disabled.Add("com.heytap.market");
        f.Override=c=>c=="settings --user 0 get system pictorial_enable"?new Result(0,"0"):null;
        eng=new Engine(f,db);view=View(eng);
        Check(AdCenter.Guide(view,db).Contains(Ui.AdPictorialOff)&&view.Active(RealmePreloads.Magazine)&&
            !AdCenter.CanOpen(view,"com.heytap.market")&&!AdCenter.Targets(view).Any(),"realme magazine hint separate from enabled state");
        f.Override=null;
        Check(!View(eng).PictorialOffHint&&!f.Writes.Any(),"absent realme signal not interpreted as off");

        Files.Root=Fresh();
        f=new Fake(AdCenter.Cloud,AdCenter.CloudGl,AdCenter.Galaxy,AdCenter.Weather,"com.android.settings",Game){Vendor="Samsung"};
        eng=new Engine(f,db);view=View(eng);
        string guide=AdCenter.Guide(view,db);
        Check(guide.Contains(Ui.AdGalaxyGuide)&&guide.Contains(Ui.AdWeatherGuide)&&!guide.Contains(Ui.AdMotoGuide),
            "Samsung Weather guidance retains warning channels");
        using(var pane=new AdForm(view,db,System.Drawing.SystemFonts.MessageBoxFont)){
            var controls=Children(pane).ToArray();
            var boxes=controls.OfType<CheckBox>().ToList();
            var pick=controls.OfType<ComboBox>().Single();
            var selected=controls.OfType<Button>().Single(b=>b.Text==Ui.AdSelected);
            Check(boxes.Count==2&&boxes.All(b=>!b.Checked)&&!selected.Enabled&&pick.Items.Count==2&&
                pick.AccessibleName==Ui.AdNotificationApp&&pane.CancelButton!=null&&pane.AcceptButton==null&&
                controls.OfType<TextBox>().Single().ReadOnly,"NVDA dialog defaults and explicit commit");
            boxes[0].Checked=true;
            Check(selected.Enabled&&pane.Selection==null&&!f.Writes.Any()&&
                Ui.AdSelected.ToUpperInvariant().Contains("&V")&&Ui.AdsConfirm.ToUpperInvariant().Contains("&D")&&
                guide.Contains("Alt+V")&&guide.Contains("Alt+D"),"Alt+V always selects, Alt+D includes unchecked, checkbox is not a command");
        }
        int starts=0;
        f.Override=c=>{
            if(c.Contains("APP_NOTIFICATION_SETTINGS")){
                if(!c.EndsWith(AdCenter.Weather+" -p com.android.settings"))throw new Exception("unscoped intent");
                if(c.StartsWith("cmd package resolve-activity "))return new Result(0,"com.android.settings/.Notifications");
                if(c.StartsWith("am start --user 0 -W -a ")){starts++;return new Result(0,"Status: ok\nActivity: com.android.settings/.Notifications");}
            }
            return null;
        };
        eng.OpenAdNotifications(view,AdCenter.Weather);
        Check(starts==1&&f.Writes.Count==0&&Denied(()=>eng.OpenAdNotifications(view,Game))&&
            Denied(()=>eng.OpenAdNotifications(view,AdCenter.Weather+" extra")),"settings shortcut only for a fixed destination");
        f.Transport="43";
        Check(Denied(()=>eng.OpenAdNotifications(view,AdCenter.Weather))&&starts==1,"reject notification shortcut on device switch");
        f.Transport="41";f.Override=c=>c.Contains("APP_NOTIFICATION_SETTINGS")?new Result(0,"org.example/.Fake"):null;
        Check(Denied(()=>eng.OpenAdNotifications(view,AdCenter.Weather))&&f.Writes.Count==0,"reject untrusted settings handler");
        f.Disabled.Add(AdCenter.Weather);
        Check(Denied(()=>eng.OpenAdNotifications(view,AdCenter.Weather))&&!AdCenter.Guide(View(eng),db).Contains(Ui.AdWeatherGuide),
            "disabled app has no shortcut or active guidance");
        f.Disabled.Remove(AdCenter.Weather);
        Files.Atomic(Path.Combine(Files.Root,"obnova",view.Device.Key+".txt"),AdCenter.Cloud+" R0");
        f.Removed.Add(AdCenter.Cloud);
        var recovered=Batch(eng,View(eng),new[]{AdCenter.Cloud},true);
        Check(recovered.Restored==1&&f.Writes.SequenceEqual(new[]{"cmd package install-existing --user 0 "+AdCenter.Cloud}),
            "legacy 1.5 AppCloud removal can still be restored");
    }
    static void SamsungSetupChecks(){
        Files.Root=Fresh();
        const string p=AdCenter.CloudGl;
        const string home="com.sec.android.app.launcher/.activities.LauncherActivity";
        const string setup=p+"/com.ironsource.appmanager.ui.activities.LauncherPostOOBEActivity";
        const string filter="   6199e55 "+setup+" filter 1e4806a\r\n"+
            "     Action: \"android.intent.action.MAIN\"\r\n     Category: \"android.intent.category.DEFAULT\"\r\n"+
            "     Category: \"android.intent.category.HOME\"\r\n";
        var f=new Fake(p,"com.sec.android.app.launcher"){Vendor="samsung",DefaultHome=home};
        string declaration=filter,handler=setup,ready="1";
        f.Override=c=>{
            if(c=="dumpsys package "+p)return new Result(0,declaration+"\n  Package ["+p+"] (id):\n flags=[ SYSTEM ]\n User 0: installed=true hidden=false enabled="+(f.Disabled.Contains(p)?"3":"0")+"\n");
            if(c=="settings get global device_provisioned")return new Result(0,ready);
            if(c.StartsWith("cmd package query-activities ")&&c.EndsWith("android.intent.category.HOME -p "+p))return new Result(0,handler);
            return null;
        };
        var e=new Engine(f,db);var s=View(e);
        Check(AdCenter.Targets(s).SequenceEqual(new[]{p})&&s.DisableOnly(p)&&!f.Writes.Any(),"Samsung post-setup component with active One UI is disable-only");
        f.DefaultHome=setup;
        Check(!View(e).Available(p)&&Batch(e,s,new[]{p}).Skipped==1&&!f.Writes.Any(),"never disable Samsung AppCloud when it handles HOME");
        f.DefaultHome="android/.ResolverActivity";
        Check(!View(e).Available(p),"ambiguous home blocks post-setup exception");
        f.DefaultHome=home;ready="0";
        Check(!View(e).Available(p),"incomplete provisioning blocks AppCloud");
        ready="1";handler=setup+"\n"+p+"/.OtherHome";
        Check(!View(e).Available(p),"second home activity prevents exemption");
        handler=setup;declaration=filter+filter;
        Check(!View(e).Available(p),"duplicate home declaration rejected");
        declaration=filter.Replace("LauncherPostOOBEActivity","OtherHome");
        Check(!View(e).Available(p),"lookalike post-setup activity is protected");
        declaration=filter+"android.permission.BIND_ACCESSIBILITY_SERVICE\n";
        Check(!View(e).Available(p),"post-setup exception preserves other safety checks");
        declaration=filter;
        var r=Batch(e,s,new[]{p});
        Check(r.Disabled==1&&f.Writes.SequenceEqual(new[]{"pm disable-user --user 0 "+p})&&
            new Journal(s.Device,db).Items[p]=="D0","Samsung post-setup disable records the default state");
        r=Batch(e,View(e),new[]{p},true);
        Check(r.Restored==1&&f.Writes.Last()=="pm default-state --user 0 "+p&&!f.Disabled.Contains(p),"Samsung post-setup returns to default state");
    }
}
}
