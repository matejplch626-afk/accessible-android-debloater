using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace Aad {
internal static partial class Tests {
    static byte[] AsBytes(string s){return Encoding.UTF8.GetBytes(s);}
    static readonly string[] future={new string('a',40),new string('b',40)};
    static string ReplaceIn(string content,string id,string original,string replacement){
        int pos=content.IndexOf("\""+id+"\":",StringComparison.Ordinal);
        int index=content.IndexOf(original,pos,StringComparison.Ordinal);
        if(index<0||index>=content.IndexOf("\n  }",pos,StringComparison.Ordinal))throw new Exception("Test fixture "+id);
        return content.Substring(0,index)+replacement+content.Substring(index+original.Length);
    }
    static byte[][] UpdatedData(DataSetInfo bundled){
        var bytes=(byte[][])bundled.Data.Clone();
        string json=Encoding.UTF8.GetString(bytes[0]);
        json=ReplaceIn(json,Game,"\"Recommended\"","\"Unsafe\"");
        json=ReplaceIn(json,Office,"\"neededBy\": []","\"neededBy\": [\"org.example.dependent\"]");
        json=json.Insert(json.IndexOf('{')+1,"\"org.example.newapp\":{\"description\":\"Test\",\"list\":\"Misc\",\"removal\":\"Recommended\",\"neededBy\":[],\"dependencies\":[],\"labels\":[]},");
        bytes[0]=AsBytes(json);
        return bytes;
    }
    sealed class SampleServer {
        internal byte[][] Files;
        internal bool CutOff,WrongHash,WrongLicense,Stopped,Partial;
        internal int Downloads;
        internal readonly List<string> Calls=new List<string>();
        internal SampleServer(byte[][] bytes){Files=bytes;}
        internal byte[] Get(string url,int limit,CancellationToken cancel){
            Calls.Add(url);
            if(Stopped)throw new System.Net.WebException();
            int repo=Array.FindIndex(DataSource.Repos,r=>url.Contains("/"+r+"/"));
            if(repo<0)throw new Exception("unknown repository");
            var serializer=new JavaScriptSerializer();
            string api="https://api.github.com/repos/"+DataSource.Repos[repo]+"/git/";
            if(url==api+"ref/heads/"+(repo==0?"main":"master"))
                return AsBytes(serializer.Serialize(new {@object=new {type="commit",sha=future[repo]}}));
            if(url==api+"trees/"+future[repo]+"?recursive=1"){
                var rows=new List<DataSource.Node>();
                for(int i=0;i<8;i++){
                    if(DataSource.Source(i)!=repo)continue;
                    byte[] b=i<6?Files[i]:DataSetInfo.Embedded(i==6?"license":"agpl");
                    if(WrongLicense&&i==7)b=AsBytes("different");
                    rows.Add(new DataSource.Node{mode="100644",type="blob",size=b.Length,sha=DataSource.Blob(b),path=DataSource.Paths[i]});
                }
                return AsBytes(serializer.Serialize(new {truncated=Partial,tree=rows}));
            }
            for(int i=0;i<6;i++)if(url=="https://raw.githubusercontent.com/"+DataSource.Repos[repo]+"/"+future[repo]+"/"+DataSource.Paths[i]){
                Downloads++;
                var b=(byte[])Files[i].Clone();
                if(CutOff)return b.Take(b.Length-10).ToArray();
                if(WrongHash)b[2]^=1;
                return b;
            }
            throw new Exception("unexpected URL");
        }
    }
    static bool FailsData(Action operation){
        try{operation();return false;}catch(InvalidDataException){return true;}catch(DecoderFallbackException){return true;}
    }
    static void CheckLists(){
        Files.Root=Fresh();
        var bundled=new DataSetInfo();
        var store=new DataStore(Files.Root,bundled);
        var moment=new DateTime(2026,12,22,10,0,0,DateTimeKind.Utc);
        Check(store.Current==bundled&&!store.Weekly&&!store.Due(moment)&&!Directory.Exists(store.Folder),"offline by default, no cache needed");
        store.Weekly=true;
        Check(store.Due(moment),"weekly check opt-in");
        store.Checked(moment);
        Check(!store.Due(moment.AddDays(6))&&store.Due(moment.AddDays(7)),"weekly check interval");
        store.Weekly=false;
        Check(!store.Due(moment.AddDays(9)),"disable automatic checks");
        var mirror=new SampleServer(bundled.Data);
        var source=new DataSource(mirror.Get);
        var token=CancellationToken.None;
        var unchanged=source.Check(bundled,token);
        Check(!unchanged.Available&&mirror.Downloads==0&&mirror.Calls.Count==4,"project-only changes cause no data download");
        Check(mirror.Calls.All(u=>u.StartsWith("https://api.github.com/repos/")&&!u.Contains("RTEST829")&&!u.Contains(Office)),"requests limited to public repository metadata");
        mirror.Partial=true;
        Check(FailsData(()=>source.Check(bundled,token)),"incomplete Git tree rejected");
        mirror.Partial=false;mirror.WrongLicense=true;
        Check(FailsData(()=>source.Check(bundled,token)),"licence change stops updates");
        mirror.WrongLicense=false;mirror.Files=UpdatedData(bundled);
        var plan=source.Check(bundled,token);
        Check(plan.Available&&plan.Changes=="uad_lists.json","only modified data files announced");
        mirror.Stopped=true;
        bool offline=false;
        try{source.Fetch(plan,bundled,token);}catch(System.Net.WebException){offline=true;}
        Check(offline&&store.Current==bundled&&View(new Engine(new Fake(Game),store.Current.Rules)).Offer(Game),"offline use after network failure");
        mirror.Stopped=false;mirror.CutOff=true;
        Check(FailsData(()=>source.Fetch(plan,bundled,token))&&!File.Exists(store.Pointer),"partial download leaves active set intact");
        mirror.CutOff=false;mirror.WrongHash=true;
        Check(FailsData(()=>source.Fetch(plan,bundled,token))&&!File.Exists(store.Pointer),"same-size substitution rejected");
        mirror.WrongHash=false;bool cancelled=false;
        try{source.Fetch(plan,bundled,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
        Check(cancelled&&!File.Exists(store.Pointer),"cancelled before commit");
        var next=source.Fetch(plan,bundled,token);
        Check(next.Rules.Withheld.SetEquals(new[]{Game,Office})&&next.Rules.DecisionCount==db.Names.Count-2,
            "changed risk and new dependency veto prior choices");
        Check(!next.Rules.Names.ContainsKey("org.example.newapp")&&next.Rules.ReviewOnly.SetEquals(db.ReviewOnly),
            "downloaded recommendations never promote a new app");
        var fake=new Fake(Game,Office,Ordinary,"org.example.newapp","org.mystery.accessibility");
        fake.Access="org.mystery.accessibility/.Service";
        var engine=new Engine(fake,bundled.Rules);
        var old=View(engine);
        Check(Batch(engine,old,new[]{Game}).Removed==1,"create historical recovery record");
        store.Install(next);
        Check(store.Current.Key==next.Key&&store.Previous=="builtin"&&engine.Db==bundled.Rules&&old.Offer(Game),
            "committing an entire set cannot mutate a running engine or snapshot");
        var updated=new Engine(fake,store.Current.Rules);
        var active=View(updated);
        Check(active.Offered.SequenceEqual(new[]{Ordinary})&&active.Protected.Contains("org.mystery.accessibility")&&
            !active.Available("org.example.newapp"),"live protections and local limits remain in force");
        Check(Batch(updated,active,new[]{Game},true).Restored==1&&!View(updated).Offer(Game),
            "new veto permits safe recovery of prior entry but blocks a new removal");
        fake.Writes.Clear();
        Check(Batch(updated,old,new[]{Game,Office}).Skipped==2&&fake.Writes.Count==0,"old selection cannot bypass a new veto");
        using(var pane=new DatabaseForm(store,System.Drawing.SystemFonts.MessageBoxFont,source)){
            Check(Files.Load("help").Contains("Alt+B")&&pane.details.AccessibleName==Ui.DbStatus&&pane.details.Text.Contains("aaaaaaa")&&
                pane.weekly.Text==Ui.DbAuto&&Children(pane).OfType<Button>().Any(b=>b.Text==Ui.DbRevert&&b.Enabled),
                "keyboard-labelled database dialog and available rollback");
        }
        var same=new DataStore(Files.Root,bundled);
        Check(same.Current.Key==next.Key&&same.Current.Rules.Withheld.SetEquals(next.Rules.Withheld),"verified cache reopened offline");
        same.Revert(false);
        Check(same.Current==bundled&&same.Previous==next.Key,"explicit rollback to embedded data");
        same.Revert(false);
        byte[][] changed=(byte[][])next.Data.Clone();changed[1]=changed[1].Concat(AsBytes("\n")).ToArray();
        var second=new DataSetInfo(future,changed);
        same.Install(second);
        Check(same.Previous==next.Key&&same.Current.Key==second.Key,"old and new data not mixed across updates");
        File.AppendAllText(same.Location(second.Key),"#");
        var fallback=new DataStore(Files.Root,bundled);
        Check(fallback.Recovered&&fallback.Current.Key==next.Key,"corrupted active data falls back to previous complete set");
        File.WriteAllText(fallback.Pointer,"invalid");
        var reset=new DataStore(Files.Root,bundled);
        Check(reset.Recovered&&reset.Current==bundled,"unreadable index falls back to embedded lists");
        string uad=Encoding.UTF8.GetString(bundled.Data[0]);
        Action<string> parse=x=>ListParser.Read(AsBytes(x),true,new Dictionary<string,Catalog.Entry>(),1);
        Check(FailsData(()=>parse(ReplaceIn(uad,"com.aura.oobe.kddi","\"Recommended\"","\"Unsafe\""))),"inconsistent upstream duplicates rejected");
        Check(FailsData(()=>parse("{\"org.test.app\":{\"removal\":\"Recommended\",\"removal\":\"Unsafe\"}}")),"duplicate field rejected");
        Check(FailsData(()=>parse(ReplaceIn(uad,Game,"\"Recommended\"","\"Unknown\""))),"unrecognised classification rejected");
        Check(FailsData(()=>parse(uad.Substring(0,1000)))&&FailsData(()=>parse(uad+"[]")),"invalid or trailing JSON rejected");
        Check(FailsData(()=>ListParser.Read(new byte[]{0xff,0xff},true,new Dictionary<string,Catalog.Entry>(),1)),"invalid UTF-8 rejected");
        Check(FailsData(()=>new DataSetInfo(future,bundled.Data.Take(5).ToArray())),"missing list rejected");
        Check(FailsData(()=>new DataSetInfo(new[]{"../bad",future[1]},bundled.Data)),"malformed revision rejected");
        var equivalent=new DataSetInfo(future,bundled.Data);
        Check(equivalent.Rules.Withheld.Count==0&&equivalent.Rules.Names.Keys.SequenceEqual(db.Names.Keys)&&
            equivalent.Rules.Optional.SetEquals(db.Optional)&&equivalent.Rules.Browsers.SetEquals(db.Browsers),
            "strict parser preserves all original recommendations");
        File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"update-catalogue.txt"),
            next.Rules.Names.Keys.Where(p=>!next.Rules.Withheld.Contains(p)).OrderBy(p=>p,StringComparer.Ordinal));
        Files.Root=Fresh();
    }
}
}
