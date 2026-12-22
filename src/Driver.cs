using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Aad {
internal sealed class Usb {
    public string Name,Instance;
    public string[] Ids;
    public static bool AndroidInterface(string[] compatible) {
        return compatible!=null&&compatible.Any(id=>Regex.IsMatch(id,@"^USB\\Class_FF&SubClass_42&Prot_(01|03)$",RegexOptions.IgnoreCase));
    }
    public bool Matches(string hardware) {
        return hardware!=null&&Regex.IsMatch(hardware,@"^USB\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}(&REV_[0-9A-F]{4})?(&MI_[0-9A-F]{2})?$",RegexOptions.IgnoreCase)
             &&Ids.Contains(hardware,StringComparer.OrdinalIgnoreCase);
    }
    public static List<Usb> Missing(){
        var list=new List<Usb>();
        using(var q=new ManagementObjectSearcher("SELECT PNPDeviceID, HardwareID, CompatibleID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode=28"))
        using(var devices=q.Get()){
            foreach(ManagementObject device in devices){
                var ids=(string[])device["HardwareID"];var compat=(string[])device["CompatibleID"];
                if(ids==null||!AndroidInterface(compat))continue;
                var u=new Usb{Instance=(string)device["PNPDeviceID"],Ids=ids,
                    Name=compat.Any(c=>c.EndsWith("Prot_03",StringComparison.OrdinalIgnoreCase))?"Fastboot":"ADB"};
                if(u.Instance!=null&&ids.Any(u.Matches))list.Add(u);
            }
        }
        return list;
    }
}
// Only search Windows Update for driver updates. Never pick a driver by name, brand or generic USB class.
internal sealed class DriverForm:Form {
    readonly Label state=new Label{Dock=DockStyle.Fill,Padding=new Padding(8)};
    readonly Button go=new Button{Text=Ui.FindDriver,AutoSize=true};
    readonly Button info=new Button{Text=Ui.ManufacturerSite,AutoSize=true};
    readonly Button close=new Button{Text=Ui.Close,AutoSize=true,DialogResult=DialogResult.Cancel};
    bool busy;
    public DriverForm(){
        Text=Ui.DriverTitle;Font=new System.Drawing.Font("Segoe UI",11);
        ClientSize=new System.Drawing.Size(620,248);MinimumSize=Size;StartPosition=FormStartPosition.CenterScreen;
        var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(6)};
        panel.Controls.AddRange(new Control[]{go,info,close});
        Controls.Add(state);Controls.Add(panel);
        state.Text=Ui.DriverIntro;
        go.Click+=async (a,b)=>await Run();info.Click+=(a,b)=>Program.Link("https://developer.android.com/studio/run/oem-usb");
        CancelButton=close;FormClosing+=(a,b)=>{if(busy)b.Cancel=true;};
    }
    void Say(string s){state.Text=s;Program.Speak(state,s);}
    async Task Run(){
        busy=true;go.Enabled=close.Enabled=false;
        try{
            Say(Ui.CheckingUsb);
            var missing=await Task.Run(()=>Usb.Missing());
            if(missing.Count==0){Say(Ui.NoMissingDriver);return;}
            if(missing.Count!=1){Say(Ui.DisconnectOthers);return;}
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
                Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--driver"){Verb="runas",UseShellExecute=true});
                Say(Ui.ContinueElevated);return;
            }
            var phone=missing[0];
            Say(Ui.DriverSearch+phone.Name+Ui.DriverSearchEnd);
            string outcome=await Task.Run(()=>FindAndInstall(phone));Say(outcome);
        } catch(Exception e){Say(Ui.DriverError+e.Message+Ui.DriverSiteHint);}
        finally{busy=false;go.Enabled=close.Enabled=true;close.Focus();}
    }
    static dynamic Com(string cls){return Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update."+cls,true));}
    string FindAndInstall(Usb phone) {
        dynamic session=Com("Session");
        session.ClientApplicationID="Accessible Android Debloater";
        dynamic search=session.CreateUpdateSearcher();
        dynamic matches=search.Search("IsInstalled=0 and Type='Driver' and IsHidden=0").Updates;
        var updates=new List<object>();
        for(int i=0;i<matches.Count;i++){
            dynamic update=matches.Item(i);
            if(phone.Matches((string)update.DriverHardwareID)&&update.EulaAccepted&&!update.InstallationBehavior.CanRequestUserInput)updates.Add(update);
        }
        if(updates.Count!=1)return updates.Count==0?Ui.NoDriver:Ui.MultipleDrivers;
        dynamic item=updates[0];string title=item.Title;
        bool ok=(bool)Invoke(new Func<bool>(()=>MessageBox.Show(this,Ui.InstallDriver+phone.Name+Ui.InstallDriverEnd+title+
            "\n"+phone.Ids.First(phone.Matches)+Ui.RestartInfo,Ui.UsbDriver,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes));
        if(!ok)return Ui.InstallCancelled;
        Invoke(new Action(()=>Say(Ui.DownloadDriver)));
        dynamic collection=Com("UpdateColl");collection.Add(item);
        dynamic downloader=session.CreateUpdateDownloader();downloader.Updates=collection;
        if((int)downloader.Download().ResultCode!=2||!(bool)item.IsDownloaded)return Ui.DownloadIncomplete;
        var live=Usb.Missing();
        if(live.Count!=1||live[0].Instance!=phone.Instance||!live[0].Matches((string)item.DriverHardwareID))return Ui.DriverConnectionChanged;
        Invoke(new Action(()=>Say(Ui.InstallingDriver)));
        dynamic installer=session.CreateUpdateInstaller();installer.Updates=collection;
        dynamic result=installer.Install();
        if((int)result.ResultCode!=2)return Ui.InstallFailed;
        if((bool)result.RebootRequired)return Ui.DriverRestart;
        return Usb.Missing().Any(x=>x.Instance==phone.Instance)?Ui.Reconnect:Ui.DriverDone;
    }
}
}
