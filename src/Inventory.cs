using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Aad {
internal sealed class InventoryForm:Form {
    readonly Scan scan;
    readonly Catalog db;
    readonly HashSet<int> shared;
    readonly HashSet<string> history;
    readonly string[] installed;
    internal readonly TextBox search=new TextBox{AccessibleName=Ui.Find,Dock=DockStyle.Fill,TabIndex=1};
    internal readonly ComboBox group=new ComboBox{AccessibleName=Ui.Filter,DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,TabIndex=3};
    internal readonly ListBox rows=new ListBox{AccessibleName=Ui.AllTitle,AccessibleDescription=Ui.AllTip,Dock=DockStyle.Fill,TabIndex=5,IntegralHeight=false,HorizontalScrollbar=true};
    readonly Label found=new Label{AutoSize=true};
    readonly TextBox reason=new TextBox{ReadOnly=true,Multiline=true,AccessibleName=Ui.Why,TabIndex=6,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
    internal readonly Button go=new Button{AutoSize=true};
    readonly Timer delay=new Timer{Interval=350};
    internal string Target {get;private set;}
    internal int Mode {get;private set;}
    internal string Current {get{return rows.SelectedIndex<0?null:((Row)rows.SelectedItem).Id;}}
    sealed class Row {
        public string Id,Title;
        public override string ToString(){return Title;}
    }
    static Label Caption(string text){return new Label{Text=text,AutoSize=true,Dock=DockStyle.Fill,Margin=new Padding(3,5,3,3)};}
    internal InventoryForm(Scan s,Catalog catalog,Font font){
        scan=s;db=catalog;Font=font;Text=Ui.AllTitle;KeyPreview=true;
        StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(780,570);MinimumSize=new Size(450,410);
        shared=new HashSet<int>(scan.Installed.Values.GroupBy(u=>u).Where(g=>g.Count()>1).Select(g=>g.Key));
        history=new HashSet<string>(new Journal(s.Device,db).Items.Keys,StringComparer.Ordinal);
        installed=scan.Installed.Keys.OrderBy(p=>db.Display(p),StringComparer.CurrentCultureIgnoreCase).ThenBy(p=>p,StringComparer.Ordinal).ToArray();
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=9,AutoScroll=true};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<9;i++)body.RowStyles.Add(i==5||i==6?new RowStyle(SizeType.Percent,i==5?65:35):new RowStyle(SizeType.AutoSize));
        Controls.Add(body);
        group.Items.AddRange(new object[]{Ui.Every,Ui.OnlyOff,Ui.MainGroup,Ui.ReviewGroup,Ui.ProtectedGroup,Ui.Kept,Ui.MsList});
        group.SelectedIndex=0;
        var close=new Button{Text=Ui.Close,AutoSize=true,DialogResult=DialogResult.Cancel,TabIndex=1};
        var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,TabIndex=8};
        bar.Controls.AddRange(new Control[]{go,close});CancelButton=close;
        int n=0;
        foreach(Control c in new Control[]{Caption(Ui.Find),search,Caption(Ui.Filter),group,found,rows,reason,Caption(Ui.AllTip),bar})body.Controls.Add(c,0,n++);
        search.TextChanged+=(a,b)=>RefreshList();group.SelectedIndexChanged+=(a,b)=>RefreshList();
        rows.SelectedIndexChanged+=(a,b)=>Describe();
        delay.Tick+=(a,b)=>{delay.Stop();if(IsHandleCreated)Program.Speak(found,found.Text);};
        KeyDown+=(a,k)=>{
            if(k.Control&&k.KeyCode==Keys.F){k.SuppressKeyPress=true;search.Focus();search.SelectAll();}
            if(k.KeyCode==Keys.F2){k.SuppressKeyPress=true;Program.TextWindow(this,Ui.Why,reason.Text);}
            if(k.KeyCode==Keys.Enter&&(search.Focused||rows.Focused)){
                k.SuppressKeyPress=true;
                if(search.Focused){if(rows.Items.Count>0)rows.Focus();else Program.Speak(found,found.Text);}
                else if(go.Enabled)go.PerformClick();else Program.Speak(reason,reason.Text);
            }
        };
        go.Click+=(a,b)=>{
            string p=Current;if(p==null)return;
            int mode=Route(p);if(mode==0)return;
            Target=p;Mode=mode;DialogResult=DialogResult.OK;
        };
        RefreshList();
        Shown+=(a,b)=>{search.Focus();Program.Speak(found,found.Text+" "+Ui.AllTip);};
    }
    protected override void Dispose(bool disposing){if(disposing)delay.Dispose();base.Dispose(disposing);}
    bool Locked(string p){int uid=scan.Installed[p];return scan.Protected.Contains(p)||Catalog.Banned(p)||uid<10000||uid>=100000||shared.Contains(uid);}
    int Route(string p){
        if(Locked(p))return 0;
        if(scan.Disabled.Contains(p)&&!scan.CanRemoveSelected(p))return history.Contains(p)?3:0;
        if(scan.Accessory(p))return 0;
        return scan.MicrosoftChoices.Contains(p)?4:scan.Offer(p)?1:scan.Review.Contains(p)?2:0;
    }
    internal string Explanation(string p){
        return ExplainState(p)+(scan.CanRemoveSelected(p)?" "+scan.RemovalHint(p):"");
    }
    string ExplainState(string p){
        if(scan.Accessory(p))return (WatchGuard.Known(p)?Ui.WatchProtected:Ui.AccessoryProtected)+
            (scan.Disabled.Contains(p)&&history.Contains(p)&&!Locked(p)?" "+Ui.InRecovery:"");
        if(scan.Protected.Contains(p)||Catalog.Banned(p))return Ui.ProtectedRole;
        if(Locked(p))return Ui.ProtectedId;
        if(scan.Disabled.Contains(p)&&scan.CanRemoveSelected(p))return (scan.MicrosoftChoices.Contains(p)?Ui.MsCanDisable:Ui.InReview)+" "+scan.ManualInfo(p)+(history.Contains(p)?" "+Ui.InRecovery:"");
        if(scan.Disabled.Contains(p))return (history.Contains(p)?Ui.InRecovery:Ui.NotOurs)+" "+Ui.OffHint;
        if(db.Withheld.Contains(p))return Ui.Withheld;
        if(scan.MicrosoftInfo.ContainsKey(p))return scan.MicrosoftInfo[p];
        if(scan.Offer(p))return Ui.InMain+" "+db.Origin[p]+(scan.CanRemoveSelected(p)?" "+Ui.StrictRemove+(scan.SystemApps.Contains(p)?"":" "+Ui.NoCopyWarning):"");
        if(scan.Review.Contains(p))return Ui.InReview+" "+scan.ManualInfo(p)+" "+db.Origin[p];
        if(!scan.SystemApps.Contains(p)&&!scan.Provisioned.ContainsKey(p))return Ui.NoPreload;
        if(!db.Names.ContainsKey(p))return Ui.Unverified;
        if(db.Browsers.Contains(p))return Ui.NoBrowser;
        if(Catalog.Assistant(p))return Ui.NoAssistant;
        if(p==RealmePreloads.Instant&&scan.InstantSettings)return Ui.InstantHelp;
        return Ui.CheckFailed;
    }
    void RefreshList(){
        string term=search.Text.Trim();
        int filter=group.SelectedIndex;
        rows.BeginUpdate();
        try{
            rows.Items.Clear();
            foreach(string p in installed){
                string title=db.Display(p);
                if(title.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0&&p.IndexOf(term,StringComparison.OrdinalIgnoreCase)<0)continue;
                bool off=scan.Disabled.Contains(p),main=scan.Offer(p),review=scan.Review.Contains(p),locked=Locked(p)||scan.Accessory(p);
                bool ms=scan.MicrosoftInfo.ContainsKey(p);
                if((filter==1&&!off)||(filter==2&&!main)||(filter==3&&!review)||(filter==4&&!locked)||
                    (filter==5&&(main||review||scan.MicrosoftChoices.Contains(p)))||(filter==6&&!ms))continue;
                string state=off?Ui.Disabled:Ui.Active;
                string kind=locked?Ui.ProtectedGroup:main?Ui.MainGroup:review?Ui.ReviewGroup:ms?Ui.MsCount:Ui.Kept;
                rows.Items.Add(new Row{Id=p,Title=title+" • "+state+" • "+kind+(p==title?"":" • "+p)});
            }
            if(rows.Items.Count>0)rows.SelectedIndex=0;
        }finally{rows.EndUpdate();}
        found.Text=rows.Items.Count==0?Ui.NoMatches:Ui.CountFound+" "+rows.Items.Count+".";
        Describe();delay.Stop();if(Visible)delay.Start();
    }
    void Describe(){
        string p=Current;
        int route=p==null?0:Route(p);
        reason.Text=p==null?Ui.NoMatches:db.Display(p)+(db.Display(p)==p?"":" ("+p+")")+"\r\n"+Explanation(p);
        reason.Select(0,0);
        go.Enabled=go.Visible=route!=0;
        go.Text=route==1?Ui.GoMain:route==2?Ui.GoReview:route==4?Ui.MsGo:Ui.GoRestore;
    }
}
internal sealed partial class MainForm {
    void BrowseApps(){
        if(busy||snapshot==null)return;
        try{
            using(var view=new InventoryForm(snapshot,engine.Db,Font)){
                if(view.ShowDialog(this)!=DialogResult.OK){FocusList();return;}
                Locate(view.Target,view.Mode);
            }
        }catch(Exception e){Problem(e.Message);}
    }
    internal void Locate(string p,int mode){
        if(busy||snapshot==null||p==null)return;
        if(restoring!=(mode==3)||reviewing!=(mode==2)||microsoft!=(mode==4))Fill(snapshot,mode==3,mode==2,mode==4);
        var target=list.Items.Cast<ListViewItem>().FirstOrDefault(i=>(string)i.Tag==p);
        if(target==null){FocusList();return;}
        list.Focus();target.Selected=true;target.Focused=true;target.EnsureVisible();
        Program.Speak(list,target.Text+". "+count.Text);
    }
}
}
