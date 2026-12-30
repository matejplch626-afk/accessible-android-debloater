using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    static void Community(){
        Files.Root=Fresh();
        var f=new Fake(Ordinary,Game,Office,"net.example.other","org.unknown.reader");
        f.Add("org.example.user",false);f.Add("org.example.off",false);
        f.Access="org.unknown.reader/.Reader";f.Disabled.Add("org.example.off");f.Disabled.Add(Office);
        var e=new Engine(f,db);var s=View(e);
        new Journal(s.Device,db).Set(Office,"D0");
        using(var window=new MainForm(e)){
            var handle=window.Handle;var listHandle=window.list.Handle;
            window.Fill(s,false);
            Check(window.ChosenIds(false).Length==0&&window.Change(false).IsCompleted,"empty selection never expands to all");
            var row=window.list.Items.Cast<ListViewItem>().Single(x=>(string)x.Tag==Game);
            row.Checked=true;row.Selected=true;row.Focused=true;Application.DoEvents();
            Check(window.ChosenIds(false).SequenceEqual(new[]{Game})&&window.ChosenIds(true).Length==2,"Alt+V only checked, Alt+D recommendations");
            window.preferOff.Checked=true;Application.DoEvents();
            Check(window.ChosenIds(false).SequenceEqual(new[]{Game})&&window.Details(Game).Contains(Ui.PreferOff)&&
                Children(window).OfType<Button>().Any(b=>b.Text==Ui.DisableChecked&&b.Enabled),"disable-only preserves checks and changes button");
            using(var view=new InventoryForm(s,db,window.Font)){
                Check(view.rows.Items.Count==s.Installed.Count&&view.rows.AccessibleName==Ui.AllTitle&&view.search.AccessibleName==Ui.Find,"inventory includes every installed app with accessible names");
                view.group.SelectedIndex=1;
                Check(view.rows.Items.Count==2&&view.Explanation(Office).Contains(Ui.InRecovery)&&
                    view.Explanation("org.example.off").Contains(Ui.NotOurs),"disabled filter separates recovery from unrelated disables");
                view.search.Text="org.example.OFF";
                Check(view.Current=="org.example.off"&&!view.go.Enabled,"no direct changes outside recorded recovery");
                view.group.SelectedIndex=0;
                view.search.Text="org.unknown.reader";
                Check(!view.go.Enabled&&view.Explanation(view.Current)==Ui.ProtectedRole,"unknown accessibility provider is visible but protected");
                view.search.Text="org.example.user";
                Check(!view.go.Enabled&&view.Explanation(view.Current)==Ui.NoPreload,"unverified source explained");
                view.search.Text=db.Names[Game];
                Check(view.Current==Game&&view.go.Enabled&&view.Explanation(Game).Contains(Ui.InMain),"search by translated label leads to recommendation");
                view.search.Text="no such package";
                Check(view.Current==null&&!view.go.Enabled,"no stale action when filter empty");
                view.group.SelectedIndex=2;view.search.Clear();
                Check(view.rows.Items.Count==2,"inventory cannot broaden recommendations");
            }
            window.Locate(Ordinary,1);
            Check(window.ChosenIds(false).SequenceEqual(new[]{Game})&&f.Writes.Count==0,"locating a row is read only and preserves other checks");
            window.Locate(Office,3);
            Check(window.list.Items.Count==1&&window.ChosenIds(false).Length==0,"jump to recovery never restores by itself");
            window.Fill(s,false);
            Check(window.ChosenIds(false).SequenceEqual(new[]{Game}),"return from inventory and recovery keeps checks");
            using(var pane=new ConnectionForm(e,window.Font)){
                Check(pane.pin.UseSystemPasswordChar&&pane.pin.MaxLength==6&&pane.pin.AccessibleName==Ui.PairCode&&pane.endpoint.AccessibleName==Ui.Endpoint,"pairing controls have labels and code is masked");
            }
        }
        var result=e.Batch(s,new[]{Game},false,CancellationToken.None,_=>{},false,true);
        Check(result.Disabled==1&&result.Removed==0&&f.Writes.SequenceEqual(new[]{"pm disable-user --user 0 "+Game}),"explicit disable-only never attempts removal on API 36");
        Check(Batch(e,View(e),new[]{Game},true).Restored==1,"disable-only can be undone");
        string dir=Fresh();Directory.CreateDirectory(dir);
        string bad=Path.Combine(dir,"adb.exe");File.WriteAllText(bad,"invalid");
        bool rejected=false;try{Tools.Import(bad);}catch(PhoneError){rejected=true;}
        Check(rejected&&!Tools.Ready&&File.ReadAllText(bad)=="invalid","reject unverified local ADB without modifying original");
        Files.Root=Fresh();
        var example=UiSample.Example();
        var demo=new Engine(example,db);
        using(var form=new MainForm(demo)){
            UiSample.Populate(demo,form);
            Check(!demo.IsLive&&example.Writes.Count==0&&form.list.Items.Count>2&&form.ChosenIds(false).Length==0&&
                !Children(form).OfType<Button>().Any(b=>(b.Text==Ui.Drivers||b.Text==Ui.WifiOptions)&&b.Enabled),
                "offline demo uses only the simulated phone with no live controls");
            form.Locate(Game,1);
            var app=form.list.Items.Cast<ListViewItem>().First(i=>(string)i.Tag==Game);
            app.Checked=true;
            var chosen=form.ChosenIds(false);
            var sim=Batch(demo,View(demo),chosen);
            Check(chosen.SequenceEqual(new[]{Game})&&sim.Removed==1&&example.Writes.Count==1&&example.Removed.SetEquals(new[]{Game}),
                "one action on the demo changes only the checked app");
            Check(Batch(demo,View(demo),chosen,true).Restored==1&&example.Disabled.SetEquals(new[]{"org.example.inactive",Office}),
                "demo undo restores exactly the selected app");
        }
        string help=Files.Load("help");
        Check(new[]{"Alt+A","Alt+W","Alt+Y","Ctrl+F","Alt+V","Alt+D","37.0.3"}.All(help.Contains),"new shortcuts and local tools documented");
    }
    sealed class TestRadio:IAdb,IPairing {
        public readonly Fake Phone;
        public string Host="192.168.10.8:37771",Hardware="RTEST829",Port="37771";
        public const string Id="adb-RTEST829-B34vD2._adb-tls-connect._tcp";
        public bool Active,Mdns,Reject,ReplyLost;
        public int Attempts;
        public TestRadio(Fake f){Phone=f;}
        public Result Pair(string host,string code){
            Attempts++;
            if(Reject)throw new Exception("do not echo "+code);
            return new Result(code=="123456"?0:1,"");
        }
        public Result Run(string line){
            if(line.Contains("123456")||line.StartsWith("pair "))throw new Exception("pair must use private input");
            if(line=="mdns services")return new Result(0,"List of discovered mdns services\nadb-RTEST829-B34vD2 _adb-tls-connect._tcp "+Host+"\nadb-RTEST829-abc _adb-tls-pairing._tcp 192.168.10.8:40100");
            if(line=="devices -l"&&!Active)return new Result(0,"List of devices attached");
            if(line=="connect "+Host){Active=true;return new Result(0,"connected to "+Host);}
            if(line=="disconnect "+(Mdns?Id:Host)){Active=false;return new Result(0,"disconnected "+Host);}
            if(line=="devices -l"){
                if(ReplyLost)throw new PhoneError(Ui.ConnectionChanged);
                return new Result(0,"List of devices attached\n"+(Mdns?Id:Host)+" device product:test transport_id:"+Phone.Transport+
                    (Phone.Many?"\nSERIAL2 device transport_id:9":""));
            }
            if(line=="-t "+Phone.Transport+" shell getprop ro.serialno")return new Result(0,Hardware);
            if(line=="-t "+Phone.Transport+" shell getprop service.adb.tls.port")return new Result(0,Port);
            return Phone.Run(line);
        }
    }
    static bool Rejects(Action run){
        try{run();return false;}catch(PhoneError){return true;}
    }
    static void WirelessChecks(){
        Files.Root=Fresh();
        var f=new Fake(Ordinary,Game);var radio=new TestRadio(f);
        var e=new Engine(radio,db);
        Check(Wireless.Endpoint(radio.Host)&&Wireless.Endpoint("172.31.5.4:42000")&&
            new[]{"8.8.8.8:4321","192.168.10.8:5555","127.0.0.1:31000","192.168.1.1:99333","192.168.1.1:32","10.0.0.1:33000 x","10.0.0.1:33000\n","10.00.0.1:33000"}.All(x=>!Wireless.Endpoint(x)),"allow private IPv4 endpoints only and reject extra arguments");
        string target=e.FindEndpoint(true);
        Check(target=="192.168.10.8:40100"&&e.FindEndpoint(false)==radio.Host,"separate mDNS pairing and connection ports");
        Check(Rejects(()=>e.Pair(target,"00000"))&&radio.Attempts==0,"bad pairing code blocked locally");
        radio.Reject=true;string message="";
        try{e.Pair(target,"123456");}catch(PhoneError err){message=err.Message;}
        Check(message==Ui.PairFailed&&!message.Contains("123456"),"expired code not reflected into messages");
        radio.Reject=false;e.Pair(target,"123456");
        Check(radio.Attempts==2&&!e.IsWifi,"pairing alone never selects a phone");
        e.Connect(radio.Host);
        var s=View(e);var usb=new Engine(f,db);var cable=View(usb);
        Check(e.IsWifi&&s.Device.Key==cable.Device.Key&&!s.Device.Same(cable.Device),"verified wireless and USB phone share history but never an active batch");
        Check(Batch(e,cable,new[]{Game}).Problem.Length>0&&f.Writes.Count==0,"transport switch refuses previous scan");
        Check(Batch(e,s,new[]{Ordinary}).Removed==1&&Batch(usb,View(usb),new[]{Ordinary},true).Restored==1,"Wi-Fi change restored over USB");
        e.Disconnect();
        Check(!e.IsWifi&&!radio.Active,"disconnect targets the verified phone");
        radio.Active=true;radio.Mdns=true;radio.Host="192.168.10.33:38888";radio.Port="38888";f.Transport="87";
        Check(Rejects(()=>e.Connect("192.168.10.8:37771")),"stale endpoint rejected after address change");
        e.Connect(radio.Host);s=View(e);
        Check(s.Device.Key==cable.Device.Key&&radio.Attempts==2,"paired mDNS reconnect without a new code");
        Check(Batch(usb,View(usb),new[]{Game}).Removed==1&&Batch(e,View(e),new[]{Game},true).Restored==1,"USB change restored over Wi-Fi");
        f.Writes.Clear();f.Many=true;
        Check(Batch(e,s,new[]{Game}).Problem.Length>0&&f.Writes.Count==0,"multiple devices interrupt wireless session");
        f.Many=false;radio.Hardware="OTHERID";
        Check(Batch(e,s,new[]{Game}).Problem.Length>0&&f.Writes.Count==0,"IP reuse by another phone blocked");
        radio.Hardware="RTEST829";radio.Port="45556";
        Check(Rejects(()=>View(e)),"TLS port mismatch rejected");
        radio.Port="38888";f.After=_=>radio.ReplyLost=true;
        var interrupted=Batch(e,View(e),new[]{Game,Ordinary});
        Check(interrupted.Problem.Length>0&&f.Writes.Count==1&&new Journal(s.Device,db).Items[Game]=="P0","wireless loss keeps pending record and stops batch");
        radio.ReplyLost=false;f.After=null;
        Check(Batch(usb,View(usb),new[]{Game},true).Restored==1,"interrupted wireless change restored over USB");
        e.Disconnect();radio.Hardware="unknown";radio.Active=true;
        Check(Rejects(()=>e.Connect(radio.Host))&&!e.IsWifi,"no recovery by IP or model alone");
        radio.Hardware="RTEST829";e.Connect(radio.Host);f.Transport="95";
        Check(Rejects(()=>View(e)),"reconnected phone needs explicit target confirmation");
        e.Connect(radio.Host);
        Check(View(e).Device.Transport=="95","explicit reconnect accepts the new transport");
        e.Disconnect();radio.Active=true;
        radio.Hardware="RTEST829";f.Api="29";
        Check(Rejects(()=>e.Connect(radio.Host))&&!e.IsWifi,"unsupported wireless API rejected");
    }
}
}
