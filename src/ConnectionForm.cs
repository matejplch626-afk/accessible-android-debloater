using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Aad {
internal sealed class ConnectionForm:Form {
    readonly Engine engine;
    readonly TableLayoutPanel body;
    readonly FlowLayoutPanel modes=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,TabIndex=1};
    readonly FlowLayoutPanel commands=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,TabIndex=8};
    readonly Label guide=new Label{Dock=DockStyle.Fill,AutoSize=true};
    readonly Label hint=new Label{Dock=DockStyle.Fill,AutoSize=true,Text=Ui.ImportNote};
    readonly Label addrLabel=new Label{Dock=DockStyle.Fill,AutoSize=true,Text=Ui.Endpoint};
    readonly Label codeLabel=new Label{Dock=DockStyle.Fill,AutoSize=true,Text=Ui.PairCode};
    internal readonly TextBox endpoint=new TextBox{AccessibleName=Ui.Endpoint,MaxLength=21,Dock=DockStyle.Fill,TabIndex=3};
    internal readonly TextBox pin=new TextBox{AccessibleName=Ui.PairCode,UseSystemPasswordChar=true,MaxLength=6,Dock=DockStyle.Fill,TabIndex=5,ShortcutsEnabled=false};
    readonly TextBox info=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,AccessibleName=Ui.StatusName,Dock=DockStyle.Fill,TabIndex=7,MinimumSize=new Size(90,65)};
    readonly Button pair=ActionButton(Ui.PairMode),connect=ActionButton(Ui.ConnectMode),disconnect=ActionButton(Ui.DisconnectMode),
        usb=ActionButton(Ui.UsbMode),import=ActionButton(Ui.Import),discover=ActionButton(Ui.Discover),execute=ActionButton(""),back=ActionButton(Ui.BackOptions),close=ActionButton(Ui.Close);
    bool pairing,working,attempt;
    internal string Outcome="";
    internal bool Reset;
    static Button ActionButton(string title){return new Button{Text=title,AutoSize=true,Padding=new Padding(5,4,5,4),Margin=new Padding(0,4,7,3)};}
    internal ConnectionForm(Engine core,Font font){
        engine=core;Font=font;Text=Ui.WifiTitle;StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(800,548);MinimumSize=new Size(460,420);KeyPreview=true;AutoScroll=true;
        body=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(15),ColumnCount=1,RowCount=9};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<9;i++)body.RowStyles.Add(i==7?new RowStyle(SizeType.Absolute,Font.Height*4+20):new RowStyle(SizeType.AutoSize));
        Controls.Add(body);
        foreach(var b in new[]{pair,connect,disconnect,usb,import}){b.TabIndex=modes.Controls.Count;modes.Controls.Add(b);}
        foreach(var b in new[]{discover,execute,back,close}){b.TabIndex=commands.Controls.Count;commands.Controls.Add(b);}
        int n=0;
        foreach(Control c in new Control[]{guide,modes,addrLabel,endpoint,codeLabel,pin,hint,info,commands}){
            c.Margin=new Padding(0,4,0,4);body.Controls.Add(c,0,n++);
        }
        KeyDown+=(s,k)=>{
            if(k.KeyCode==Keys.F5){k.SuppressKeyPress=true;Program.Speak(info,guide.Text+" "+info.Text);}
            if(k.KeyCode==Keys.Escape){
                k.SuppressKeyPress=true;
                if(!working){if(attempt)Home();else Close();}
            }
        };
        FormClosing+=(s,e)=>{if(working)e.Cancel=true;else pin.Clear();};
        close.Click+=(s,e)=>Close();back.Click+=(s,e)=>Home();
        usb.Click+=(s,e)=>{engine.UseUsb();Done(Ui.UseUsb);};
        import.Click+=(s,e)=>ImportAdb();
        pair.Click+=async(s,e)=>await Begin(true);connect.Click+=async(s,e)=>await Begin(false);
        discover.Click+=async(s,e)=>await Find();
        execute.Click+=async(s,e)=>await Submit();
        disconnect.Click+=async(s,e)=>{
            if(!Tools.Ready){Say(Ui.ToolsInvalid);return;}
            Busy(true);
            try{await Task.Run(()=>engine.Disconnect());Busy(false);Done(Ui.Disconnected);}
            catch(Exception err){Busy(false);Say(err.Message);}
        };
        Home();
        Shown+=(s,e)=>{if(engine.IsWifi)disconnect.Focus();else pair.Focus();Program.Speak(info,guide.Text+" "+info.Text);};
    }
    void Done(string text){Reset=true;Outcome=text;Close();}
    void Busy(bool value){
        working=value;modes.Enabled=commands.Enabled=endpoint.Enabled=pin.Enabled=!value;
        if(value){info.Focus();Say(Ui.WifiWait);}
    }
    void Say(string text){info.Text=text;info.Select(0,0);Program.Speak(info,text);}
    void LayoutStep(bool input){
        attempt=input;pin.Clear();endpoint.Clear();
        for(int i=1;i<=5;i++){
            bool active=i==1?!input:input&&(i<=3||pairing);
            body.RowStyles[i].Height=0;body.RowStyles[i].SizeType=active?SizeType.AutoSize:SizeType.Absolute;
        }
        modes.Visible=!input;discover.Visible=execute.Visible=back.Visible=input;
        addrLabel.Visible=endpoint.Visible=input;codeLabel.Visible=pin.Visible=input&&pairing;
        hint.Text=input?Ui.VerifyTarget:Ui.ImportNote;
    }
    void Home(){
        LayoutStep(false);
        pair.Enabled=!engine.IsWifi;connect.Enabled=true;
        disconnect.Enabled=engine.IsWifi;
        import.Enabled=engine.IsLive&&!engine.IsWifi;
        guide.Text=engine.IsWifi?Ui.Connected:Ui.WifiStart;
        Say(engine.IsWifi?Ui.WifiResume:Ui.AlreadyPaired);
        if(engine.IsWifi)disconnect.Focus();else pair.Focus();
    }
    void ImportAdb(){
        if(!engine.IsLive||working||engine.IsWifi)return;
        using(var choose=new OpenFileDialog{Title=Ui.Import.Replace("&",""),Filter="adb.exe|adb.exe",FileName="adb.exe",CheckFileExists=true,RestoreDirectory=true}){
            if(choose.ShowDialog(this)!=DialogResult.OK)return;
            try{Tools.Import(choose.FileName);Reset=true;Outcome=Ui.Imported;Say(Outcome);}
            catch(Exception){Say(Ui.ImportError);}
        }
    }
    async Task Begin(bool pairMode){
        if(working||(pairMode&&engine.IsWifi)||!engine.IsLive)return;
        if(!Tools.Ready){
            if(!Program.TextWindow(this,Ui.ToolsLicence,Ui.ToolsIntro+Tools.Build+Ui.ToolsEnd+Files.Load("terms"),Ui.Agree))return;
            Busy(true);Say(Ui.ToolsProgress);
            try{await Task.Run(()=>Tools.Download(CancellationToken.None));}
            catch(Exception error){Say(error.Message);return;}
            finally{Busy(false);}
        }
        pairing=pairMode;LayoutStep(true);
        guide.Text=pairing?Ui.PairSteps:Ui.ConnectSteps;
        execute.Text=pairing?Ui.ConfirmPair:Ui.ConfirmConnect;
        await Find();
    }
    async Task Find(){
        if(working||!attempt||!engine.IsLive)return;
        if(!Tools.Ready){Say(Ui.ToolsInvalid);return;}
        pin.Clear();Busy(true);string target="";
        try{target=await Task.Run(()=>engine.FindEndpoint(pairing));}catch(Exception){target="";}
        Busy(false);endpoint.Text=target;endpoint.Focus();endpoint.SelectAll();
        Say(guide.Text+" "+(target==""?Ui.NoTarget:target+". "+Ui.VerifyTarget));
    }
    async Task Submit(){
        if(working||!attempt||!engine.IsLive)return;
        string host=endpoint.Text.Trim();
        if(!Wireless.Endpoint(host)){pin.Clear();Say(Ui.BadEndpoint);endpoint.Focus();return;}
        if(!Tools.Ready){pin.Clear();Say(Ui.ToolsInvalid);return;}
        string secret=pin.Text;pin.Clear();
        if(pairing&&!Wireless.Code(secret)){Say(Ui.PairFailed);pin.Focus();return;}
        Busy(true);Reset=true;
        try{
            if(pairing){
                await Task.Run(()=>engine.Pair(host,secret));Busy(false);Home();connect.Focus();Say(Ui.Paired);
            }else{
                await Task.Run(()=>engine.Connect(host));Busy(false);Done(Ui.Connected);
            }
        }catch(Exception e){
            Busy(false);endpoint.Focus();Say(pairing?Ui.PairFailed:e.Message);
        }finally{secret=null;}
    }
}
internal sealed partial class MainForm {
    void ConnectionOptions(){
        if(busy||!engine.IsLive)return;
        using(var pane=new ConnectionForm(engine,Font)){
            pane.ShowDialog(this);
            if(!pane.Reset)return;
            Fill(null,false);scan.Focus();
            Say(pane.Outcome==""?Ui.Intro:pane.Outcome);
        }
    }
}
}
