using System;
using System.IO;
using System.Net;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Aad {
internal sealed class DatabaseForm:Form {
    readonly DataStore store;
    readonly DataSource source;
    readonly Button check=Make(Ui.DbCheck),apply=Make(Ui.DbInstall),prior=Make(Ui.DbRevert),original=Make(Ui.DbOriginal),close=Make(Ui.Close);
    internal readonly CheckBox weekly=new CheckBox{Text=Ui.DbAuto,AutoSize=true,TabIndex=2};
    internal readonly TextBox details=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,AccessibleName=Ui.DbStatus,TabIndex=3,Dock=DockStyle.Fill};
    readonly FlowLayoutPanel bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,TabIndex=1};
    DataSource.Plan plan;
    CancellationTokenSource cancel;
    bool restoringSetting;
    internal bool Changed;
    static Button Make(string label){return new Button{Text=label,AutoSize=true,Padding=new Padding(5,4,5,4),Margin=new Padding(0,4,7,3)};}
    internal DatabaseForm(DataStore state,Font font,DataSource network=null,DataSource.Plan available=null){
        store=state;source=network??new DataSource();plan=available;
        Text=Ui.DbTitle;Font=font;StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(820,550);MinimumSize=new Size(485,370);KeyPreview=true;AutoScroll=true;
        var body=new TableLayoutPanel{ColumnCount=1,RowCount=5,Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(14)};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<5;i++)body.RowStyles.Add(i==3?new RowStyle(SizeType.Absolute,Font.Height*6+20):new RowStyle(SizeType.AutoSize));
        var intro=new Label{AutoSize=true,Text=Ui.DbIntro,Dock=DockStyle.Fill,Margin=new Padding(0,3,0,9)};
        foreach(var b in new[]{check,apply,prior,original}){b.TabIndex=bar.Controls.Count;bar.Controls.Add(b);}
        weekly.AccessibleDescription=Ui.DbIntro;weekly.Checked=store.Weekly;weekly.Margin=new Padding(0,8,0,8);close.TabIndex=4;
        Controls.Add(body);
        int row=0;foreach(Control c in new Control[]{intro,bar,weekly,details,close})body.Controls.Add(c,0,row++);
        weekly.CheckedChanged+=(s,e)=>{
            if(restoringSetting)return;
            try{store.Weekly=weekly.Checked;Say(weekly.Checked?Ui.DbSaved:Ui.DbDisabled);}
            catch(Exception){restoringSetting=true;weekly.AccessibleDescription=Ui.DbIntro;weekly.Checked=store.Weekly;restoringSetting=false;Say(Ui.DbFailed);}
        };
        check.Click+=async(s,e)=>await Run(false);
        apply.Click+=async(s,e)=>await Run(true);
        prior.Click+=(s,e)=>Back(false);original.Click+=(s,e)=>Back(true);
        close.Click+=(s,e)=>ExitOrCancel();
        FormClosing+=(s,e)=>{if(cancel!=null){e.Cancel=true;cancel.Cancel();}};
        KeyDown+=(s,k)=>{
            if(k.KeyCode==Keys.Escape){k.SuppressKeyPress=true;ExitOrCancel();}
            if(k.KeyCode==Keys.F5){k.SuppressKeyPress=true;Program.Speak(details,details.Text);}
        };
        ControlsState();
        Say(Available?Summary():(store.Recovered?Ui.DbFallback:""));
        Shown+=(s,e)=>{if(Available)apply.Focus();else check.Focus();Program.Speak(details,details.Text);};
    }
    bool Available {get{return plan!=null&&plan.Available;}}
    string Summary(){return Ui.DbChanged+" • "+plan.Changes+".";}
    void ExitOrCancel(){if(cancel==null)Close();else cancel.Cancel();}
    void ControlsState(){
        bool idle=cancel==null;
        check.Enabled=weekly.Enabled=idle;
        apply.Enabled=idle&&Available;prior.Enabled=idle&&store.Previous!=store.Current.Key;
        original.Enabled=idle&&store.Current!=store.Builtin;
        close.Text=idle?Ui.Close:Ui.Cancel;
    }
    void Say(string info){
        var set=store.Current;
        details.Text=(info.Length==0?"":info+"\r\n")+(set==store.Builtin?Ui.DbBuilt:Ui.DbLocal)+
            "\r\nUAD-ng • "+set.Head[0].Substring(0,12)+" • "+set.Rules.Total+
            "\r\nAndroid Debloat List • "+set.Head[1].Substring(0,12)+" • "+set.Rules.Secondary+
            "\r\n"+Ui.DbCounts+" • "+set.Rules.Withheld.Count;
        details.Select(0,0);Program.Speak(details,details.Text);
    }
    internal async Task Run(bool download){
        if(cancel!=null||(download&&!Available))return;
        if(!download)plan=null;
        cancel=new CancellationTokenSource();var ct=cancel.Token;
        ControlsState();close.Focus();Say(download?Ui.DbDownloading:Ui.DbChecking);
        bool applied=false;
        try{
            if(!download){
                var result=await Task.Run(()=>source.Check(store.Current,ct));
                ct.ThrowIfCancellationRequested();plan=result;store.Checked(DateTime.UtcNow);
                Say(Available?Summary():Ui.DbUpToDate);
            }else{
                var candidate=await Task.Run(()=>source.Fetch(plan,store.Current,ct));
                ct.ThrowIfCancellationRequested();
                string prompt=Summary()+"\r\n"+Ui.DbCounts+" • "+candidate.Rules.Withheld.Count+
                    "\r\n\r\n"+Ui.DbPrompt;
                if(MessageBox.Show(this,prompt,Ui.DbTitle,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){
                    Say(Ui.DbCancelled);return;
                }
                ct.ThrowIfCancellationRequested();
                store.Install(candidate);applied=true;
            }
        }catch(Exception e){
            Say(ct.IsCancellationRequested?Ui.DbCancelled:e is WebException?Ui.DbOffline:
                e is InvalidDataException&&e.Message==Ui.LicenseChanged?Ui.LicenseChanged:
                e is InvalidDataException?Ui.BadData:Ui.DbFailed);
        }finally{
            cancel.Dispose();cancel=null;ControlsState();
            if(Available)apply.Focus();else check.Focus();
        }
        if(applied){Changed=true;Close();}
    }
    void Back(bool builtin){
        if(cancel!=null||MessageBox.Show(this,Ui.DbRestoring,Ui.DbTitle,MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        try{store.Revert(builtin);Changed=true;Close();}catch(Exception){Say(Ui.DbFailed);}
    }
}
internal sealed partial class MainForm {
    readonly Button databases=Btn(Ui.DbButton);
    readonly DataStore dataStore;
    readonly CancellationTokenSource background=new CancellationTokenSource();
    DataSource.Plan pending;
    bool checking;
    async void AutoCheck(){
        if(dataStore==null||!dataStore.Due(DateTime.UtcNow))return;
        checking=true;
        background.CancelAfter(TimeSpan.FromSeconds(40));
        var ct=background.Token;var set=dataStore.Current;
        try{
            var plan=await Task.Run(()=>{dataStore.Checked(DateTime.UtcNow);return new DataSource().Check(set,ct);});
            if(ct.IsCancellationRequested||IsDisposed)return;
            if(plan.Available){
                pending=plan;databases.Text=Ui.DbNotice;
                if(!busy&&ContainsFocus)Program.Speak(databases,Ui.DbAvailable);
            }
        }catch(Exception){/* A startup check is optional and cannot interrupt a scan. */}
        finally{checking=false;}
    }
    void ManageData(){
        if(busy||dataStore==null)return;
        if(checking){Program.Speak(databases,Ui.DbBusy);return;}
        using(var pane=new DatabaseForm(dataStore,Font,null,pending)){
            pane.ShowDialog(this);
            pending=null;databases.Text=Ui.DbButton;
            if(!pane.Changed)return;
            Fill(null,false);
            engine.UseCatalog(dataStore.Current.Rules);
            scan.Focus();Say(Ui.DbApplied);
        }
    }
}
}
