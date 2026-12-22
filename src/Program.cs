using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Runtime.Versioning;
[assembly:AssemblyTitle("Accessible Android Debloater")]
[assembly:AssemblyProduct("Accessible Android Debloater")]
[assembly:AssemblyVersion("1.5.0.0")]
[assembly:TargetFramework(".NETFramework,Version=v4.8")]
namespace Aad {
internal static class Program {
    [STAThread] public static void Main(string[] args){
        Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(Ui.Locale);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(args.Length==1&&args[0]=="--driver"){Application.Run(new DriverForm());return;}
            bool first;
            // Share the lock with earlier releases to avoid competing ADB operations.
            using(var gate=new Mutex(true,@"Local\CistickaAndroidu.1",out first)){
                if(!first){MessageBox.Show(Ui.AlreadyRunning);return;}
                var store=new DataStore(Files.Root);
                Application.Run(new MainForm(new Engine(new LocalAdb(),store.Current.Rules),store));
            }
        } catch(Exception e){MessageBox.Show(Ui.LaunchError+e.Message,"Accessible Android Debloater");}
    }
    [DllImport("UIAutomationCore.dll")]static extern int UiaHostProviderFromHwnd(IntPtr h,out IntPtr provider);
    [DllImport("UIAutomationCore.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int UiaRaiseNotificationEvent(IntPtr p,int kind,int processing,[MarshalAs(UnmanagedType.BStr)]string text,[MarshalAs(UnmanagedType.BStr)]string id);
    [DllImport("user32.dll")]static extern void NotifyWinEvent(uint evt,IntPtr hwnd,int obj,int child);
    public static void Speak(Control c,string text){
        if(!c.IsHandleCreated||c.IsDisposed)return;
        IntPtr provider=IntPtr.Zero;
        try{
            if(UiaHostProviderFromHwnd(c.Handle,out provider)==0&&provider!=IntPtr.Zero&&
                UiaRaiseNotificationEvent(provider,4,1,text,"AAD.Status")==0)return;
        }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
        finally{if(provider!=IntPtr.Zero)Marshal.Release(provider);}
        NotifyWinEvent(0x800C,c.Handle,-4,0);
    }
    public static void Link(string url){
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
        catch{MessageBox.Show(Ui.LinkError+url);}
    }
    public static bool TextWindow(Form parent,string title,string message,string agree=null){
        using(var pane=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,Size=new Size(780,570),MinimumSize=new Size(440,300),Font=parent.Font}){
            var box=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,TabIndex=0,AccessibleName=title,Text=message.Replace("\r","").Replace("\n","\r\n")};
            var bottom=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Bottom,Padding=new Padding(8),TabIndex=1};
            var cancel=new Button{Text=agree==null?Ui.Close:Ui.Cancel,AutoSize=true,DialogResult=DialogResult.Cancel};
            if(agree!=null)bottom.Controls.Add(new Button{Text=agree,AutoSize=true,DialogResult=DialogResult.OK});
            bottom.Controls.Add(cancel);
            pane.Controls.Add(box);pane.Controls.Add(bottom);pane.CancelButton=cancel;
            pane.Shown+=(s,e)=>{box.Focus();box.Select(0,0);};
            return pane.ShowDialog(parent)==DialogResult.OK;
        }
    }
}
internal sealed partial class MainForm:Form {
    readonly Engine engine;
    readonly Button inventory=Btn(Ui.AllApps), connection=Btn(Ui.WifiOptions);
    internal readonly CheckBox preferOff=new CheckBox{Text=Ui.NoDelete,AutoSize=true,AccessibleDescription=Ui.ModeHint,Margin=new Padding(5,9,10,2)};
    readonly Button scan=Btn(Ui.ScanPhone),drivers=Btn(Ui.Drivers),undo=Btn(Ui.Recovery),help=Btn(Ui.Help),
        ads=Btn(Ui.AdsButton),review=Btn(Ui.ReviewButton),
        selected=Btn(Ui.RemoveChecked),all=Btn(Ui.RemoveAll),stop=Btn(Ui.Stop),report=Btn(Ui.Report);
    readonly Label title=new Label(),count=new Label();
    readonly TextBox status=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,AccessibleName=Ui.StatusName,Dock=DockStyle.Fill};
    readonly Label tip=new Label();
    internal readonly ListView list=new ListView{View=View.Details,FullRowSelect=true,CheckBoxes=true,HideSelection=false,MultiSelect=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,Dock=DockStyle.Fill};
    Scan snapshot;
    bool restoring,busy,filling,disableOnly,reviewing;
    readonly HashSet<string> checkedIds=new HashSet<string>(StringComparer.Ordinal);
    CancellationTokenSource cancel;
    string lastReport="";
    static Button Btn(string t){return new Button{Text=t,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(7,5,7,5),UseVisualStyleBackColor=true,Margin=new Padding(0,2,9,2)};}
    static FlowLayoutPanel Row(params Button[] bs){
        var p=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=Padding.Empty};
        for(int i=0;i<bs.Length;i++){bs[i].TabIndex=i;p.Controls.Add(bs[i]);}
        return p;
    }
    public MainForm(Engine core,DataStore data=null) {
        dataStore=data;
        engine=core;Text="Accessible Android Debloater (AAD) "+typeof(Program).Assembly.GetName().Version.ToString(3);StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        Font=new Font("Segoe UI",11F);MinimumSize=new Size(660,500);ClientSize=new Size(965,680);
        MaximizeBox=true;KeyPreview=true;BackColor=SystemColors.Window;ForeColor=SystemColors.WindowText;
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=9,Padding=new Padding(18,13,16,12),AutoScroll=true};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<9;i++)body.RowStyles.Add(i==4?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.AutoSize));
        Controls.Add(body);
        foreach(var lab in new[]{title,count,tip}){lab.AutoSize=true;lab.Dock=DockStyle.Fill;lab.Margin=new Padding(0,6,0,6);}
        title.Font=new Font(Font.FontFamily,17,FontStyle.Bold);title.Text=Ui.ConnectPhone;
        if(!SystemInformation.HighContrast)title.ForeColor=Color.FromArgb(15,76,108);
        count.Font=new Font(Font,FontStyle.Bold);
        status.BackColor=SystemColors.Window;status.ForeColor=SystemColors.WindowText;status.MinimumSize=new Size(100,Font.Height*4+6);
        status.Margin=new Padding(0,8,0,4);status.TabIndex=2;
        scan.TabStop=true;scan.AccessibleDescription=Ui.ReadOnlyScan;
        all.AccessibleDescription=Ui.AllDescription;
        selected.AccessibleDescription=Ui.CheckedDescription;
        stop.AccessibleName=Ui.StopName;
        ads.AccessibleDescription=Ui.AdsDescription;
        var top=Row(scan,inventory,review,undo);top.TabIndex=1;
        var utilities=Row(connection,databases,drivers,report,ads,help);utilities.TabIndex=6;
        var actions=Row(selected,all,stop);actions.TabIndex=5;
        preferOff.TabIndex=3;actions.Controls.Add(preferOff);
        preferOff.CheckedChanged+=(s,e)=>{if(!busy&&snapshot!=null&&!restoring&&!reviewing){
            string current=list.SelectedItems.Count==1?(string)list.SelectedItems[0].Tag:null;
            Fill(snapshot,false);
            if(current!=null)foreach(ListViewItem item in list.Items)if((string)item.Tag==current){item.Selected=true;item.Focused=true;item.EnsureVisible();break;}
        }};
        inventory.Click+=(s,e)=>BrowseApps();
        connection.Click+=(s,e)=>ConnectionOptions();
        databases.Click+=(s,e)=>ManageData();
        FormClosed+=(s,e)=>{background.Cancel();background.Dispose();};
        list.Columns.Add(Ui.App,320);list.Columns.Add(Ui.PackageName,435);list.Columns.Add(Ui.State,120);
        list.MinimumSize=new Size(200,100);list.TabIndex=3;list.AccessibleDescription=Ui.ListDescription;
        list.Resize+=(s,e)=>{int w=Math.Max(450,list.ClientSize.Width-24);list.Columns[0].Width=w*40/100;list.Columns[1].Width=w*45/100;list.Columns[2].Width=w*15/100;};
        list.ItemChecked+=(s,e)=>{
            if(e.Item.SubItems.Count>2&&e.Item.SubItems[2].Tag!=null)
                e.Item.SubItems[2].Text=e.Item.Checked?Ui.Checked:(string)e.Item.SubItems[2].Tag;
            if(!filling&&IsHandleCreated){
                var item=e.Item;
                BeginInvoke(new Action(()=>{
                    if(IsDisposed||item.ListView!=list||busy)return;
                    UpdateControls();
                    Program.Speak(list,(item.Checked?Ui.CheckedSpoken:Ui.UncheckedSpoken)+item.Text+Ui.CheckedTotal+list.CheckedItems.Count+".");
                }));
            }
        };
        list.KeyDown+=(s,e)=>{if(e.Control&&(e.KeyCode==Keys.A||e.KeyCode==Keys.U)){e.SuppressKeyPress=true;if(reviewing&&e.KeyCode==Keys.A){Say(Ui.ReviewTip);return;}filling=true;foreach(ListViewItem item in list.Items)item.Checked=e.KeyCode==Keys.A;filling=false;UpdateControls();Program.Speak(count,count.Text);}};
        body.Controls.Add(title,0,0);body.Controls.Add(top,0,1);body.Controls.Add(status,0,2);
        body.Controls.Add(count,0,3);body.Controls.Add(list,0,4);body.Controls.Add(tip,0,5);body.Controls.Add(actions,0,6);
        var foot=new Label{AutoSize=true,Text=engine.IsLive?Ui.Footer:Ui.Demo,Dock=DockStyle.Fill,Margin=new Padding(0,10,0,0)};
        body.Controls.Add(utilities,0,7);
        body.Controls.Add(foot,0,8);
        scan.Click+=async(s,e)=>await ScanPhone();
        review.Click+=(s,e)=>{if(snapshot!=null&&!restoring&&!busy){Fill(snapshot,false,!reviewing);FocusList();}};
        ads.Click+=async(s,e)=>await ShowAds();
        drivers.Click+=(s,e)=>{if(!engine.IsLive)return;using(var f=new DriverForm())f.ShowDialog(this);};
        help.Click+=(s,e)=>HelpText();report.Click+=(s,e)=>Program.TextWindow(this,Ui.LastResult,lastReport);
        undo.Click+=(s,e)=>{try{Fill(snapshot,!restoring);FocusList();}catch(Exception ex){Problem(ex.Message);}};
        selected.Click+=async(s,e)=>await Change(false);all.Click+=async(s,e)=>await Change(true);
        stop.Click+=(s,e)=>CancelBatch();
        FormClosing+=(s,e)=>{if(busy){e.Cancel=true;CancelBatch();}};
        KeyDown+=(s,e)=>{
            if(e.KeyCode==Keys.Escape&&busy){CancelBatch();e.SuppressKeyPress=true;}
            if(e.KeyCode==Keys.F1){e.SuppressKeyPress=true;if(!busy)HelpText();}
            if(e.KeyCode==Keys.F2&&!busy){e.SuppressKeyPress=true;Explain();}
            if(e.KeyCode==Keys.F3&&!busy&&snapshot!=null){
                e.SuppressKeyPress=true;Program.TextWindow(this,Ui.FindingsTitle,Findings());
            }
            if(e.KeyCode==Keys.F4&&!e.Alt&&!e.Control&&!e.Shift&&!busy&&snapshot!=null&&snapshot.InstantSettings){
                e.SuppressKeyPress=true;OpenInstant();
            }
            if(e.KeyCode==Keys.F6&&e.Modifiers==Keys.None&&!busy&&snapshot!=null&&!restoring){
                if(!engine.IsLive){Say(Ui.Demo);e.SuppressKeyPress=true;return;}
                e.SuppressKeyPress=true;ShowPhoneSettings();
            }
            if(e.KeyCode==Keys.F5){e.SuppressKeyPress=true;Program.Speak(status,status.Text+(snapshot==null?"":" "+count.Text));}
            if(e.Alt&&e.KeyCode==Keys.L&&!busy&&list.Enabled){e.SuppressKeyPress=true;list.Focus();}
        };
        Shown+=(s,e)=>{scan.Focus();Program.Speak(status,status.Text);AutoCheck();};
        Say(engine.IsLive?Ui.Intro+(dataStore!=null&&dataStore.Recovered?Ui.DbFallback:""):Ui.Demo);
        Fill(null,false);
    }
    async void ShowPhoneSettings(){
        if(list.SelectedItems.Count!=1){Say(Ui.PickApp);return;}
        string p=(string)list.SelectedItems[0].Tag;
        var view=snapshot;
        StartWork();
        try{
            await Task.Run(()=>engine.OpenAppSettings(view,p));
            Say(Ui.SettingsOpened);
        }catch(Exception e){Problem(e.Message);}
        finally{EndWork();FocusList();}
    }
    async void OpenInstant(){
        var view=snapshot;
        StartWork();
        try{
            await Task.Run(()=>engine.OpenInstantSettings(view));
            Say(Ui.InstantHelp);
        }catch(Exception e){Problem(e.Message);}
        finally{EndWork();FocusList();}
    }
    void HelpText(){Program.TextWindow(this,Ui.HelpTitle,Files.Load("help")+Ui.DatabaseIntro+engine.Db.Total+Ui.DatabaseSecond+engine.Db.Secondary+Ui.DatabaseLimit+engine.Db.DecisionCount+Ui.DatabaseEnd+Files.Load("license")+"\n\n"+Files.Load("agpl"));}
    internal string Findings(){
        return Ui.FindingsIntro+Environment.NewLine+Environment.NewLine+(snapshot.Findings.Count==0?
            Ui.FindingsNone:string.Join(Environment.NewLine+Environment.NewLine,snapshot.Findings));
    }
    void Explain(){
        if(snapshot==null||list.SelectedItems.Count==0){Say(Ui.PickApp);return;}
        string p=(string)list.SelectedItems[0].Tag;
        Program.TextWindow(this,Ui.Details,Details(p));
    }
    internal string Details(string p){
        string why=engine.Db.Names[p]+"\n"+p+"\n\n";
        if(restoring)why+=snapshot.Active(p)?Ui.AlreadyActive:
            snapshot.Installed.ContainsKey(p)?Ui.Reenable:
            !snapshot.SystemCopies.Contains(p)?Ui.GameRestore:Ui.RestoreCopy;
        else {
            why+=!reviewing&&preferOff.Checked&&!snapshot.DisableOnly(p)?(snapshot.FactoryApk(p)?(snapshot.Game(p)?Ui.GameMatch:Ui.PartnerMatch):"")+Ui.PreferOff:snapshot.FactoryApk(p)?(snapshot.Game(p)?Ui.GameMatch:Ui.PartnerMatch)+(snapshot.DisableOnly(p)?Ui.DirectDetails:Ui.GameWarning):
                snapshot.RealmeSource(p,RealmePreloads.Stub)?Ui.FactoryStub:
                reviewing?Ui.ReviewDetail:XiaomiAds.IsService(p)?Ui.AdsDetails:snapshot.Provisioned.ContainsKey(p)?
                Ui.ProvidedBy+snapshot.Provisioned[p]+Ui.ProvidedEnd:
                snapshot.DisableOnly(p)?Ui.DirectDetails:
                Ui.RemovalDetails;
            if(snapshot.RealmeSource(p,RealmePreloads.Other))why+=Environment.NewLine+Ui.FactoryOther;
            if(OemPreloads.Recorder(p))why+=Environment.NewLine+Ui.RecorderWarning;
            if(OemPreloads.Video(p))why+=Environment.NewLine+Ui.VideoWarning;
            if(OemPreloads.Theme(p))why+=Environment.NewLine+Ui.ThemeWarning;
            if(disableOnly||snapshot.DisableOnly(p))why+=Environment.NewLine+Ui.OffHint;
            why+=Environment.NewLine+Ui.SettingsHint;
            if(Catalog.Assistant(p))why+=Environment.NewLine+Ui.AssistantDetail;
            if(engine.Db.Browsers.Contains(p))why+=Environment.NewLine+Ui.BrowserDetail;
            if(Catalog.Social(p))why+=Environment.NewLine+Ui.SocialDetail;
            if(engine.Db.Optional.Contains(p))why+=Ui.Replacement;
            if(p=="com.microsoft.skydrive"||p=="com.microsoft.office.outlook")why+=Ui.SyncDetails;
            if(p.EndsWith(".market")||p.EndsWith(".appstore")||p.EndsWith(".appmarket"))why+=Ui.StoreDetails;
        }
        return why+Ui.RecommendationSources+engine.Db.Origin[p];
    }
    void Say(string text){status.Text=text;status.AccessibleDescription=text;status.Select(0,0);Program.Speak(status,text);}
    void Problem(string text){Say(text);MessageBox.Show(this,text,"Accessible Android Debloater",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    void UpdateControls(){
        if(IsDisposed)return;
        int n=list.Items.Count,c=list.CheckedItems.Count;
        count.Text=(reviewing?Ui.ReviewCount:restoring?Ui.RestoreCount:disableOnly?Ui.DisableCount:Ui.RemovalCount)+" "+n+Ui.AndChecked+c+".";
        list.AccessibleName=reviewing?Ui.ReviewList:restoring?Ui.RestoreList:disableOnly?Ui.DisableList:Ui.RemovalList;
        scan.Enabled=help.Enabled=!busy;drivers.Enabled=!busy&&engine.IsLive&&!engine.IsWifi;
        inventory.Enabled=!busy&&snapshot!=null;
        inventory.Visible=undo.Visible=snapshot!=null;
        report.Visible=lastReport.Length>0;
        connection.Enabled=!busy&&engine.IsLive;databases.Enabled=!busy&&dataStore!=null;
        preferOff.Visible=!reviewing&&!restoring&&snapshot!=null&&snapshot.Offered.Any(p=>!snapshot.DisableOnly(p));
        preferOff.Enabled=!busy;
        report.Enabled=!busy&&lastReport.Length>0;undo.Enabled=!busy&&snapshot!=null;
        review.Visible=snapshot!=null&&!restoring&&snapshot.Review.Count>0;
        review.Enabled=!busy&&snapshot!=null&&!restoring&&snapshot.Review.Count>0;
        review.Text=reviewing?Ui.ReviewBack:Ui.ReviewButton;
        list.AccessibleDescription=reviewing?Ui.ReviewKeys:Ui.ListDescription;
        all.Visible=!reviewing;
        ads.Visible=!reviewing&&snapshot!=null&&snapshot.Device.IsXiaomi&&!restoring;
        ads.Enabled=!reviewing&&!busy&&snapshot!=null&&snapshot.Device.IsXiaomi&&!restoring;
        selected.Enabled=!busy&&c>0;
        if(!restoring)selected.Text=disableOnly||(c>0&&list.CheckedItems.Cast<ListViewItem>().All(i=>snapshot.DisableOnly((string)i.Tag)))?Ui.DisableChecked:Ui.RemoveChecked;
        selected.AccessibleDescription=Ui.CheckedDescription+" "+Ui.CountSelected+c+".";
        all.AccessibleDescription=Ui.AllDescription+" "+Ui.CountTotal+n+".";
        all.Enabled=!reviewing&&!busy&&n>0;list.Enabled=!busy&&n>0;
        stop.Enabled=busy&&!cancel.IsCancellationRequested;stop.Visible=busy;
    }
    void StartWork(){cancel=new CancellationTokenSource();busy=true;UpdateControls();stop.Focus();}
    void EndWork(){busy=false;UpdateControls();cancel.Dispose();cancel=null;}
    internal void CancelBatch(){
        if(!busy||cancel.IsCancellationRequested)return;
        Say(Ui.Stopping);
        cancel.Cancel();
        if(busy)UpdateControls();
    }
    void FocusList(){
        if (!list.Enabled || list.Items.Count == 0) {scan.Focus();return;}
        var item = list.SelectedItems.Count > 0 ? list.SelectedItems[0] : list.FocusedItem ?? list.Items[0];
        list.Focus();
        item.Selected = true;
        item.Focused = true;
        item.EnsureVisible();
    }
    internal void Fill(Scan current,bool undoMode,bool extended=false){
        // Keep the user's view intact when a recovery file cannot be read.
        var history=undoMode&&current!=null?new Journal(current.Device,engine.Db):null;
        if(current==null||current!=snapshot)checkedIds.Clear();
        else if(!restoring)foreach(ListViewItem item in list.Items){
            if(item.Checked)checkedIds.Add((string)item.Tag);else checkedIds.Remove((string)item.Tag);
        }
        reviewing=extended&&current!=null&&!undoMode&&current.Review.Count>0;
        snapshot=current;restoring=undoMode;
        disableOnly=reviewing||preferOff.Checked||current!=null&&(current.Device.DisableOnly||(current.Offered.Count>0&&current.Offered.All(current.DisableOnly)));
        filling=true;list.BeginUpdate();
        try{
            list.Items.Clear();
            undo.Text=restoring?Ui.Back:Ui.Recovery;
            selected.Text=restoring?Ui.RestoreChecked:disableOnly?Ui.DisableChecked:Ui.RemoveChecked;
            all.Text=restoring?Ui.RestoreAll:disableOnly?Ui.DisableAll:Ui.RemoveAll;
            title.Text=current==null?(engine.IsWifi?Ui.WifiActive:Ui.ConnectPhone):(restoring?Ui.RestorePrefix:"")+current.Device.Label;
            tip.Text=reviewing?Ui.ReviewTip:restoring?Ui.RestoreTip:
                (disableOnly?Ui.DisableTip:"")+Ui.SelectTip;
            if(current!=null){
                if(!restoring&&!reviewing){
                    if(current.Offered.Any(IsSyncApp))tip.Text+=Ui.SyncTip;
                    if(current.Offered.Any(Catalog.Social))tip.Text+=Ui.SocialTip;
                    if(current.Offered.Any(engine.Db.Browsers.Contains))tip.Text+=Ui.BrowserTip;
                }
                var ids=reviewing?current.Review:restoring?history.Items.Keys.OrderBy(p=>engine.Db.Names[p]).ToList():current.Offered;
                foreach(string p in ids){
                    var description=restoring?(current.Active(p)?Ui.Active:current.Installed.ContainsKey(p)?Ui.Disabled:Ui.Removed):Ui.Active;
                    var label=engine.Db.Names[p];
                    if(!restoring&&!disableOnly&&current.DisableOnly(p))label+=Ui.DisableSuffix;
                    if(!restoring&&!disableOnly&&current.FactoryApk(p)&&!current.DisableOnly(p))label+=Ui.GameSuffix;
                    if(restoring&&!current.SystemCopies.Contains(p)&&!current.Installed.ContainsKey(p))label+=Ui.GameSuffix;
                    var item=new ListViewItem(new[]{label,p,description}){Tag=p};
                    item.SubItems[2].Tag=description;
                    list.Items.Add(item);
                    if(!restoring&&checkedIds.Contains(p))item.Checked=true;
                }
            }
        }finally{list.EndUpdate();filling=false;UpdateControls();}
        if(current==null)return;
        if(reviewing)Say(Ui.ReviewList+". "+list.Items.Count+". "+Ui.ReviewTip);
        else if(restoring)Say(list.Items.Count==0?Ui.NoHistory:Ui.RestoreIntro+list.Items.Count+Ui.RestoreKeys);
        else Say(current.Device.Label+". "+(list.Items.Count==0?Ui.NoRecommendations:
            (disableOnly?(preferOff.Checked&&!current.Device.DisableOnly?Ui.ModeOff:Ui.DisableMode):"")+Ui.Recommendations+list.Items.Count+Ui.SelectKeys+(disableOnly?Ui.Disables:Ui.Removes)+Ui.SelectEnd)
            +(current.Review.Count>0?Ui.ReviewHint+current.Review.Count+".":"")
            +(current.Offered.Any(Catalog.Social)?Ui.SocialTip:"")
            +(current.Offered.Any(engine.Db.Browsers.Contains)?Ui.BrowserTip:"")
            +(current.Offered.Any(Catalog.AppMarket)?Ui.MarketWarning:"")
            +(current.InstantSettings?Ui.InstantHint:"")
            +(!disableOnly&&current.Offered.Any(p=>current.FactoryApk(p)&&!current.DisableOnly(p))?Ui.GameWarning:"")
            +(current.Device.IsXiaomi?Ui.AdsHint:"")+Ui.AllHint);
    }
    async Task ScanPhone(){
        if(busy)return;
        bool install=engine.IsLive&&!Tools.Ready;
        if(install&&!Program.TextWindow(this,Ui.ToolsLicence,
            Ui.ToolsIntro+Tools.Build+Ui.ToolsEnd+Files.Load("terms"),Ui.Agree))return;
        Fill(null,false);StartWork();
        var ct=cancel.Token;
        IProgress<string> progress=new Progress<string>(s=>{if(busy&&!cancel.IsCancellationRequested)Say(s);});
        try{
            if(install){Say(Ui.ToolsProgress);await Task.Run(()=>Tools.Download(ct));}
            Say(Ui.LookingForPhone);
            Scan s=await Task.Run(()=>engine.Inspect(ct,progress.Report));Fill(s,false);
        }catch(Exception e){if(ct.IsCancellationRequested)Say(Ui.ScanCancelled);else Problem(e.Message);}
        finally{EndWork();FocusList();}
    }
    static bool IsSyncApp(string p){return p=="com.microsoft.skydrive"||p=="com.microsoft.office.outlook";}
    async Task ShowAds(){
        if(busy||reviewing||restoring||snapshot==null||!snapshot.Device.IsXiaomi)return;
        bool available=XiaomiAds.Targets(snapshot).Length>0;
        bool confirmed=Program.TextWindow(this,Ui.AdsTitle,XiaomiAds.Guide(snapshot,engine.Db),
            available?Ui.AdsConfirm:null);
        if(confirmed&&available)await Change(false,true);
    }
    internal string[] ChosenIds(bool every){
        if(snapshot==null||busy||(reviewing&&every))return new string[0];
        return list.Items.Cast<ListViewItem>().Where(i=>every||i.Checked).Select(i=>(string)i.Tag).ToArray();
    }
    internal async Task Change(bool every,bool adsOnly=false){
        if(busy||snapshot==null||(reviewing&&(every||adsOnly)))return;
        if(adsOnly&&(restoring||!snapshot.Device.IsXiaomi))return;
        string[] ids=adsOnly?XiaomiAds.Targets(snapshot):ChosenIds(every);
        if(ids.Length==0)return;
        bool back=restoring,extra=reviewing,onlyOff=!restoring&&preferOff.Checked;Scan before=snapshot;
        StartWork();var ct=cancel.Token;
        IProgress<string> progress=new Progress<string>(t=>{if(busy&&!cancel.IsCancellationRequested)Say(t);});
        try{
            string action = back ? Ui.RestoreAction : onlyOff||ids.All(before.DisableOnly) ? Ui.DisableAction : Ui.RemoveAction;
            string scope = adsOnly ? Ui.AdsCountdown : every ? Ui.AllScope : Ui.SelectionScope;
            if (!adsOnly && every && ids.Length > list.CheckedItems.Count) scope += Ui.IncludeUnchecked;
            string msg = action + scope + Ui.CountdownEscape + ids.Length + Ui.CountdownTime;
            if(!back&&!onlyOff&&ids.Any(p=>before.FactoryApk(p)&&!before.DisableOnly(p)))msg+=Ui.GameWarning;
            if(!back&&ids.Any(IsSyncApp)) msg+=Ui.SyncWarning;
            if(!back&&ids.Any(Catalog.Social))msg+=Ui.SocialWarning;
            if(!back&&ids.Any(engine.Db.Browsers.Contains))msg+=Ui.BrowserWarning;
            if(!back&&ids.Any(Catalog.AppMarket))msg+=Ui.MarketWarning;
            if(extra)msg+=Ui.ReviewWarning;
            Say(msg);
            for(int i=8;i>0;i--){stop.Text=Ui.CountdownStop+i;await Task.Delay(1000,ct);}
            stop.Text=Ui.Stop;
            if(engine.IsLive&&!Tools.Ready)throw new PhoneError(Ui.ToolsInvalid);
            var r=await Task.Run(()=>engine.Batch(before,ids,back,ct,progress.Report,extra,onlyOff));
            string summary=r.Summary(back);
            if(!back&&ids.Any(XiaomiAds.IsService))summary+=Ui.AdsReport;
            lastReport=Text+Environment.NewLine+before.Device.Label+Environment.NewLine+summary+Environment.NewLine+r.Log;
            Fill(null,false);
            if(!ct.IsCancellationRequested&&r.Problem.Length==0){
                try{
                    var fresh=await Task.Run(()=>engine.Inspect(ct,progress.Report));
                    if(before.Device.Same(fresh.Device))Fill(fresh,false);
                    else summary+=Ui.Rescan;
                }catch(Exception){summary+=Ui.RetryScan;}
            }
            if(snapshot==null)summary+=Ui.RecoveryScan;
            Say(summary);MessageBox.Show(this,summary+Ui.ReportHint,Ui.Result,MessageBoxButtons.OK,MessageBoxIcon.Information);
        } catch(OperationCanceledException){Say(Ui.Aborted);}
        catch(Exception ex){Fill(null,false);Problem(ex.Message);}
        finally{stop.Text=Ui.Stop;EndWork();FocusList();}
    }
}
}
