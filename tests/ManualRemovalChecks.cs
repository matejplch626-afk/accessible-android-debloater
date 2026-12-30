using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
namespace Aad {
internal static partial class Tests {
    static Report RemoveChecked(Engine e,Scan s,bool ms,params string[] ids){
        return e.Batch(s,ids,false,CancellationToken.None,_=>{},!ms,false,ms,true);
    }
    static void ManualRemovalChecks(){
        Files.Root=Fresh();
        const string Link=MicrosoftApps.Link,config="com.swiftkey.swiftkeyconfigurator",srv="com.hihonor.linktowindowsservice";
        const string broker="com.microsoftsdk.crossdeviceservicebroker",music="com.google.android.apps.youtube.music",portal="com.hihonor.hnmagicportal";
        const string meet="com.google.android.apps.tachyon",home="com.google.android.apps.chromecast.app",tips="com.hihonor.tips";
        const string ai="com.hihonor.assistant",gm=ManualRules.GamePanel,mail=ManualRules.Mail;
        const string alt="com.google.android.inputmethod.latin",ime=alt+"/com.android.inputmethod.latin.LatinIME",swift=Keyboard+"/"+ManualRules.Swift;
        const string mirror=Link+"/"+ManualRules.Mirror;
        string[] ms={Link,Keyboard,config,srv,broker,Office};
        string[] more={music,portal,ai,gm,meet,home,tips,mail,"com.hihonor.search","com.hihonor.recordassistant","com.hihonor.magictranslate","com.hihonor.android.clone","com.hihonor.mirror"};
        var f=new Fake(ms.Concat(more).Concat(new[]{alt,AltAssistant,"com.hihonor.health","com.hihonor.magichome"}).ToArray()){Vendor="HONOR"};
        f.Explicit.Add(Keyboard);f.Explicit.Add(config);f.Add(CloudFiles,false);
        string keyboard=ime, listener="null",policies="Enabled Device Admins (User 0, provisioningState: 0):\n mPasswordOwner=-1";
        string linkService=mirror,services="ACTIVITY MANAGER SERVICES (dumpsys activity services)\n (nothing)",vpn="null",extra="";
        bool direct=true;string access="null";
        f.Override=c=>{
            if(c.EndsWith("category.LAUNCHER"))return new Result(0,String.Join("\n",more.Where(id=>!ManualRules.Background(id)&&id!=ai).Select(id=>id+"/.Icon")));
            if(c=="ime list -s")return new Result(0,ime+"\n"+swift);
            if(c.EndsWith("secure default_input_method"))return new Result(0,keyboard);
            if(c.EndsWith("secure enabled_accessibility_services"))return new Result(0,access);
            if(c.EndsWith("secure assistant"))return new Result(0,AltAssistant+"/.Other");
            if(c.EndsWith("secure enabled_notification_listeners"))return new Result(0,listener);
            if(c.EndsWith("secure always_on_vpn_app"))return new Result(0,vpn);
            if(c.EndsWith("android.view.InputMethod"))return new Result(0,c.Contains("524288")&&!direct?swift:swift+"\n"+ime);
            if(c.EndsWith("android.accessibilityservice.AccessibilityService"))return new Result(0,f.Access+"\n"+linkService);
            if(c.EndsWith("android.service.notification.NotificationListenerService"))return new Result(0,Link+"/.NotificationListener");
            if(c=="dumpsys device_policy")return new Result(0,policies);
            if(c=="dumpsys activity services "+gm)return new Result(0,services);
            if(!c.StartsWith("dumpsys package "))return null;
            string p=c.Split(' ').Last();
            string decl="";
            if(p==music||p==ai||p==home||p==tips)decl="    queriesIntents=[Intent { act=android.intent.action.TTS_SERVICE }]\n"+extra;
            else if(p==Keyboard)decl="abc "+swift+" filter a23 permission android.permission.BIND_INPUT_METHOD";
            else if(p==gm)decl="1bc "+gm+"/com.subao.gamemaster.GameMasterVpnService filter a23 permission android.permission.BIND_VPN_SERVICE";
            else if(p==meet)decl="1bc "+meet+"/.telecom.TachyonTelecomConnectionService filter a23 permission android.permission.BIND_TELECOM_CONNECTION_SERVICE";
            else if(p==Link)decl="android.accessibilityservice.AccessibilityService:\nabc "+mirror+" filter 124 permission android.permission.BIND_ACCESSIBILITY_SERVICE\n Action: \"android.accessibilityservice.AccessibilityService\"\n Action: \"android.app.action.DEVICE_ADMIN_ENABLED\"\n1bc "+Link+"/.NotificationListener filter 2af permission android.permission.BIND_NOTIFICATION_LISTENER_SERVICE";
            else if(p==mail)decl="android.app.action.DEVICE_ADMIN_ENABLED:";
            else return null;
            return new Result(0,"Package ["+p+"] (bbfd):\n flags=[ SYSTEM HAS_CODE ]\n User 0: installed=true hidden=false enabled="+(f.Explicit.Contains(p)?"1":"0")+"\n"+decl);
        };
        var e=new Engine(f,db);var s=View(e);
        Check(ms.All(s.MicrosoftChoices.Contains)&&ms.All(s.CanRemoveSelected)&&!s.Offered.Any(MicrosoftApps.Matches),"Microsoft system apps include both removal and disable for eligible packages");
        Check(more.All(s.Review.Contains)&&more.All(s.CanRemoveSelected)&&!s.Offered.Any()&&!f.Writes.Any(),"HONOR role checks, hidden features, AI, media and Google apps are opt-in");
        Check(!s.Available("com.hihonor.health")&&!s.Available("com.hihonor.magichome"),"HONOR watch and accessory apps stay protected");
        Check(s.MicrosoftChoices.Contains(CloudFiles)&&!s.CanRemoveSelected(CloudFiles)&&s.DisableOnly(CloudFiles),"ordinary user installation lacks a restorable system image");
        Check(RemoveChecked(e,s,true,Office,CloudFiles).Skipped==2&&!f.Writes.Any(),"manual removal rejects mixed eligibility without touching the selection");
        Check(RemoveChecked(e,s,true,portal).Skipped==1&&RemoveChecked(e,s,false,Office).Skipped==1&&!f.Writes.Any(),"forged manual mode rejected");
        using(var pane=new MainForm(e)){
            var h=pane.Handle;var lh=pane.list.Handle;
            pane.Fill(s,false,true);
            var button=Children(pane).OfType<Button>().Single(b=>b.Text==Ui.ManualDelete);
            Check(!button.Enabled&&pane.Details(music).Contains(Ui.ManualBoth)&&pane.Details(music).Contains("Alt+E")&&
                pane.list.Items.Cast<ListViewItem>().All(i=>i.Text.Contains(Ui.ManualSuffix)),"spoken manual action and F2 identify both choices");
            pane.list.Items[0].Checked=true;Application.DoEvents();
            Check(button.Enabled&&!pane.ChosenIds(true).Any(),"Alt+E available only for checked items, never bulk");
            pane.Fill(s,false,false,true);
            pane.list.Items.Cast<ListViewItem>().Single(i=>(string)i.Tag==CloudFiles).Checked=true;Application.DoEvents();
            Check(!button.Enabled&&pane.Details(CloudFiles).Contains(Ui.ManualOff)&&pane.Details(Keyboard).Contains(Ui.ManualBoth)&&pane.Details(Keyboard).Contains("Advanced"),"Microsoft selection explains removal restrictions and actual catalogue rating");
        }
        f.Api="37";var newer=View(e);
        Check(!newer.CanRemoveSelected(Office)&&!newer.CanRemoveSelected(portal)&&RemoveChecked(e,newer,true,Office).Skipped==1&&!f.Writes.Any(),"Android 17 manual removal unavailable");
        f.Api="36";keyboard=swift;
        Check(RemoveChecked(e,s,true,Keyboard).Skipped==1&&!f.Writes.Any(),"default SwiftKey protected after scan");
        keyboard=ime;direct=false;
        Check(!View(e).Available(Keyboard),"keyboard replacement must work before first unlock");
        direct=true;listener=Link+"/.NotificationListener";
        Check(!View(e).Available(Link),"active Link to Windows notification access");
        listener="null";linkService=Link+"/.OtherReader";
        Check(!View(e).Available(Link),"unknown accessibility service never treated as screen mirroring");
        linkService=mirror;access=mirror;
        Check(!View(e).Available(Link),"active screen mirror protected");
        access="null";
        f.Access="com.google.android.marvin.talkback/.Reader";
        policies+="\n admin="+Link+"/.Admin";
        Check(RemoveChecked(e,s,true,Link).Skipped==1&&!f.Writes.Any(),"active device admin veto before removal");
        policies="";
        Check(!View(e).Available(Link)&&!View(e).Available(mail),"missing admin information fails closed");
        policies="Enabled Device Admins (User 0):";vpn=gm;
        Check(!View(e).Available(gm),"always-on gaming VPN protected");
        vpn="null";services+="\n"+gm+"/com.subao.gamemaster.GameMasterVpnService";
        Check(!View(e).Available(gm),"running gaming VPN protected");
        services="ACTIVITY MANAGER SERVICES (dumpsys activity services)\n (nothing)";
        extra="Action: \"android.intent.action.TTS_SERVICE\"";
        Check(RemoveChecked(e,s,false,music).Skipped==1&&!f.Writes.Any(),"a real TTS filter still blocks a query-only consumer");
        extra="";f.Tts=Office+"/.Voice";
        Check(!View(e).Available(Office),"actual Microsoft TTS still protected");
        f.Tts="com.google.android.tts/.Output";f.FailDelete.Add(Office);
        Check(RemoveChecked(e,s,true,Office).Skipped==1&&f.Writes.Count==1&&!f.Disabled.Any(),"failed explicit removal never silently disables");
        f.FailDelete.Clear();f.Writes.Clear();
        var r=RemoveChecked(e,s,true,ms);
        Check(r.Removed==ms.Length&&r.Disabled==0&&f.Writes.All(c=>c.StartsWith("pm uninstall -k --user 0 ")),"selected Microsoft per-user removal uses no disable command");
        r=RemoveChecked(e,View(e),false,portal,gm,meet,music);
        Check(r.Removed==4&&r.Disabled==0,"selected HONOR and Google system removal");
        var journal=new Journal(s.Device,db);
        Check(journal.Items.Count==10&&journal.Items[Keyboard]=="R1"&&journal.Items[portal]=="R0","manual removal records original state");
        r=Batch(e,View(e),journal.Items.Keys,true);
        Check(r.Restored==10&&f.Removed.Count==0&&f.Writes.Contains("pm enable --user 0 "+Keyboard),"restore manual removals including explicit keyboard state");
        Check(Files.Load("help").Contains("Alt+E"),"manual removal documented in F1");
    }
}
}
