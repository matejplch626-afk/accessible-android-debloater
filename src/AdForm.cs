using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace Aad {
// Native controls keep each checkbox's state available to NVDA. The guide is
// the initial focus. No default button commits changes when Enter is pressed.
internal sealed class AdForm:Form {
    internal string[] Selection {get; private set;}
    internal string NotificationApp {get; private set;}
    static Button ActionButton(string caption){
        return new Button{Text=caption,AutoSize=true,UseVisualStyleBackColor=true,Padding=new Padding(5,3,5,3)};
    }
    public AdForm(Scan s,Catalog db,Font font){
        Text=Ui.AdsTitle; Font=font; AutoScaleMode=AutoScaleMode.Font;
        StartPosition=FormStartPosition.CenterParent;
        Size=new Size(810,640); MinimumSize=new Size(470,400);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(9),AutoScroll=true};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        for(int i=1;i<4;i++)body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(body);
        var guide=new TextBox{ReadOnly=true,Multiline=true,TabIndex=0,ScrollBars=ScrollBars.Vertical,
            AccessibleName=Ui.AdsTitle,Dock=DockStyle.Fill,MinimumSize=new Size(200,100),
            Text=AdCenter.Guide(s,db).Replace("\r","").Replace("\n","\r\n")};
        body.Controls.Add(guide,0,0);
        var services=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,
            TabIndex=1,Dock=DockStyle.Fill,AccessibleName=Ui.AdServices};
        body.Controls.Add(services,0,1);
        var targets=AdCenter.Targets(s);
        var selected=ActionButton(Ui.AdSelected);
        var all=ActionButton(Ui.AdsConfirm);
        selected.Enabled=false;
        var boxes=targets.Select((p,i)=>new CheckBox{Tag=p,TabIndex=i,AutoSize=true,
            Text=AdCenter.Label(p,db)+" ("+p+")",AccessibleDescription=Ui.AdsDetails}).ToArray();
        foreach(var box in boxes){
            box.CheckedChanged+=(sender,e)=>selected.Enabled=boxes.Any(c=>c.Checked);
            services.Controls.Add(box);
        }
        var actions=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,TabIndex=2};
        body.Controls.Add(actions,0,2);
        if(boxes.Length>0){
            selected.TabIndex=0; all.TabIndex=1;
            selected.Click+=(sender,e)=>{
                Selection=boxes.Where(b=>b.Checked).Select(b=>(string)b.Tag).ToArray();
                if(Selection.Length>0)DialogResult=DialogResult.OK;
            };
            all.Click+=(sender,e)=>{Selection=targets;DialogResult=DialogResult.OK;};
            all.AccessibleDescription=Ui.AdsScope;
            actions.Controls.Add(selected);actions.Controls.Add(all);
        }
        var bottom=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,TabIndex=3};
        body.Controls.Add(bottom,0,3);
        var apps=AdCenter.Apps(s).Where(a=>AdCenter.CanOpen(s,a.Key)).ToArray();
        if(apps.Length>0){
            var pick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=Ui.AdNotificationApp,
                TabIndex=0,Width=235,DropDownWidth=425,AccessibleDescription=Ui.AdChannels};
            foreach(var app in apps)pick.Items.Add(app.Value+" ("+app.Key+")");
            pick.SelectedIndex=0;
            var open=ActionButton(Ui.AdOpen);open.TabIndex=1;
            open.Click+=(sender,e)=>{
                if(pick.SelectedIndex<0)return;
                NotificationApp=apps[pick.SelectedIndex].Key;DialogResult=DialogResult.Yes;
            };
            bottom.Controls.Add(pick);bottom.Controls.Add(open);
        }
        var restore=ActionButton(Ui.Recovery);restore.TabIndex=2;restore.DialogResult=DialogResult.Retry;
        restore.AccessibleDescription=Ui.AdsRecovery;
        var close=ActionButton(Ui.Close);close.TabIndex=3;close.DialogResult=DialogResult.Cancel;
        bottom.Controls.Add(restore);bottom.Controls.Add(close);CancelButton=close;
        Shown+=(sender,e)=>{guide.Focus();guide.Select(0,0);};
    }
}
}
