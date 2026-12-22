using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Aad {
internal sealed class DataSetInfo {
    internal static readonly string[] Resources={"uad","adl.aosp","adl.carrier","adl.google","adl.misc","adl.oem"};
    internal static readonly string[] Baseline={"61fda8ba7b07aff0fb1351e705455ae3961fb868","10c82498154523d29ba0f268e4ab8316ab19c16b"};
    internal static readonly int[] Limits={4000000,400000,400000,400000,700000,2400000};
    internal const int Limit=9000000;
    internal readonly string[] Head;
    internal readonly byte[][] Data;
    internal readonly Catalog Rules;
    internal readonly string Key;
    internal static bool IsRevision(string id){return id!=null&&Regex.IsMatch(id,@"^[a-f0-9]{40}\z");}
    internal static byte[] Embedded(string name){
        using(var input=typeof(Files).Assembly.GetManifestResourceStream(name))
        using(var output=new MemoryStream()){input.CopyTo(output);return output.ToArray();}
    }
    internal DataSetInfo(){
        Key="builtin";Head=(string[])Baseline.Clone();Rules=new Catalog();
        Data=Resources.Select(Embedded).ToArray();
    }
    internal DataSetInfo(string[] commits,byte[][] contents){
        if(commits.Length!=2||!commits.All(IsRevision)||contents.Length!=6)throw new InvalidDataException(Ui.BadData);
        Head=(string[])commits.Clone();Data=contents.Select(b=>(byte[])b.Clone()).ToArray();
        for(int i=0;i<6;i++)if(Data[i].Length>Limits[i]||Data[i].Length==0)throw new InvalidDataException(Ui.BadData);
        Rules=new Catalog(Data);
        using(var serialized=Serialize())Key=Files.Hash(serialized);
    }
    internal MemoryStream Serialize(){
        var output=new MemoryStream();
        using(var w=new BinaryWriter(output,Encoding.ASCII,true)){
            w.Write(0x31444141);foreach(string sha in Head)w.Write(Encoding.ASCII.GetBytes(sha));
            foreach(byte[] b in Data){w.Write(b.Length);w.Write(b);}
        }
        output.Position=0;return output;
    }
    internal static DataSetInfo Parse(Stream stream,string key){
        if(stream.Length>Limit||Files.Hash(stream)!=key)throw new InvalidDataException(Ui.BadData);
        stream.Position=0;
        using(var r=new BinaryReader(stream,Encoding.ASCII,true)){
            if(r.ReadInt32()!=0x31444141)throw new InvalidDataException(Ui.BadData);
            string[] heads={Encoding.ASCII.GetString(r.ReadBytes(40)),Encoding.ASCII.GetString(r.ReadBytes(40))};
            byte[][] data=new byte[6][];
            for(int i=0;i<6;i++){
                int n=r.ReadInt32();
                if(n<1||n>Limits[i]||stream.Length-stream.Position<n)throw new InvalidDataException(Ui.BadData);
                data[i]=r.ReadBytes(n);
            }
            if(stream.Position!=stream.Length)throw new InvalidDataException(Ui.BadData);
            var set=new DataSetInfo(heads,data);
            if(set.Key!=key)throw new InvalidDataException(Ui.BadData);
            return set;
        }
    }
}
internal delegate byte[] GetData(string url,int limit,CancellationToken cancel);
internal sealed class DataSource {
    internal static readonly string[] Repos={"Universal-Debloater-Alliance/universal-android-debloater-next-generation","MuntashirAkon/android-debloat-list"};
    internal static readonly string[] Paths={"resources/assets/uad_lists.json","aosp.json","carrier.json","google.json","misc.json","oem.json","LICENSE","COPYING"};
    internal static int Source(int i){return i==0||i==6?0:1;}
    readonly GetData fetch;
    internal DataSource(GetData read=null){fetch=read??Get;}
    internal sealed class Ref {public Node @object {get;set;}}
    internal sealed class Node {public string path {get;set;}public string type {get;set;}public string sha {get;set;}public string mode {get;set;}public int size {get;set;}}
    internal sealed class Tree {public bool? truncated {get;set;}public Node[] tree {get;set;}}
    internal sealed class Plan {
        internal readonly string[] Head=new string[2];
        internal readonly Node[] Files=new Node[8];
        internal readonly bool[] Changed=new bool[6];
        internal bool Available {get{return Changed.Any(x=>x);}}
        internal string Changes {get{return string.Join(", ",Paths.Take(6).Where((p,i)=>Changed[i]).Select(p=>Path.GetFileName(p)));}}
    }
    static byte[] Get(string url,int limit,CancellationToken ct){
        var uri=new Uri(url);
        if(uri.Scheme!=Uri.UriSchemeHttps||(uri.Host!="api.github.com"&&uri.Host!="raw.githubusercontent.com")||
            !uri.IsDefaultPort||uri.UserInfo.Length!=0)throw new InvalidDataException(Ui.BadData);
        var req=(HttpWebRequest)WebRequest.Create(uri);
        req.Method="GET";req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;
        req.UserAgent="AccessibleAndroidDebloater/1.5";req.Timeout=15000;req.ReadWriteTimeout=15000;
        req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        using(ct.Register(()=>req.Abort()))
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException(Ui.BadData);
            using(var src=response.GetResponseStream())using(var output=new MemoryStream()){
                byte[] buf=new byte[16384];int n;
                while((n=src.Read(buf,0,buf.Length))>0){
                    ct.ThrowIfCancellationRequested();
                    if(output.Length+n>limit)throw new InvalidDataException(Ui.BadData);
                    output.Write(buf,0,n);
                }
                if(output.Length==0||(response.ContentLength>=0&&response.ContentLength!=output.Length))throw new InvalidDataException(Ui.BadData);
                return output.ToArray();
            }
        }
    }
    T Api<T>(int repo,string suffix,CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        var body=fetch("https://api.github.com/repos/"+Repos[repo]+"/git/"+suffix,1000000,ct);
        return new JavaScriptSerializer{MaxJsonLength=1000000,RecursionLimit=12}.Deserialize<T>(new UTF8Encoding(false,true).GetString(body));
    }
    // GitHub identifies blobs by the native Git object ID. Offline cache integrity uses SHA-256.
    internal static string Blob(byte[] data){
        byte[] prefix=Encoding.ASCII.GetBytes("blob "+data.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\0");
        using(var h=SHA1.Create()){
            h.TransformBlock(prefix,0,prefix.Length,prefix,0);h.TransformFinalBlock(data,0,data.Length);
            return BitConverter.ToString(h.Hash).Replace("-","").ToLowerInvariant();
        }
    }
    static bool Matches(Node item,byte[] b){return b.Length==item.size&&Blob(b)==item.sha;}
    internal Plan Check(DataSetInfo current,CancellationToken ct){
        var plan=new Plan();
        for(int repo=0;repo<2;repo++){
            var head=Api<Ref>(repo,"ref/heads/"+(repo==0?"main":"master"),ct);
            if(head==null||head.@object==null||head.@object.type!="commit"||!DataSetInfo.IsRevision(head.@object.sha))throw new InvalidDataException(Ui.BadData);
            string revision=plan.Head[repo]=head.@object.sha;
            var tree=Api<Tree>(repo,"trees/"+revision+"?recursive=1",ct);
            if(tree==null||tree.truncated!=false||tree.tree==null)throw new InvalidDataException(Ui.BadData);
            for(int i=0;i<8;i++){
                if(Source(i)!=repo)continue;
                var row=tree.tree.SingleOrDefault(x=>x.path==Paths[i]);
                if(row==null||row.type!="blob"||row.mode!="100644"||!DataSetInfo.IsRevision(row.sha)||row.size<1)
                    throw new InvalidDataException(Ui.BadData);
                plan.Files[i]=row;
                if(i>=6){
                    if(!Matches(row,DataSetInfo.Embedded(i==6?"license":"agpl")))throw new InvalidDataException(Ui.LicenseChanged);
                }else{
                    if(row.size>DataSetInfo.Limits[i])throw new InvalidDataException(Ui.BadData);
                    plan.Changed[i]=!Matches(row,current.Data[i]);
                }
            }
        }
        return plan;
    }
    internal DataSetInfo Fetch(Plan plan,DataSetInfo current,CancellationToken ct){
        byte[][] data=new byte[6][];
        for(int i=0;i<6;i++){
            ct.ThrowIfCancellationRequested();int repo=Source(i);
            if(!DataSetInfo.IsRevision(plan.Head[repo]))throw new InvalidDataException(Ui.BadData);
            var row=plan.Files[i];
            data[i]=Matches(row,current.Data[i])?current.Data[i]:
                fetch("https://raw.githubusercontent.com/"+Repos[repo]+"/"+plan.Head[repo]+"/"+Paths[i],DataSetInfo.Limits[i],ct);
            if(!Matches(row,data[i]))throw new InvalidDataException(Ui.BadData);
        }
        ct.ThrowIfCancellationRequested();
        return new DataSetInfo(plan.Head,data);
    }
}
}
