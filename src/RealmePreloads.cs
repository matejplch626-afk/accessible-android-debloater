using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Aad {
// Some removable factory apps on realme have neither FLAG_SYSTEM nor a recorded installer.
// Their immutable base APK and PackageManager's active code directory must agree exactly.
internal static class RealmePreloads {
    const string Root="/my_product/del-app-pre/";
    const string GamesRoot="/my_preload/del-app/";
    internal const string Partner="realme-partner:", Theme="com.oplus.themestore", Shopping="com.amazon.mShop.android.shopping";
    internal const string AmazonService="com.amazon.appmanager", Recorder="com.coloros.soundrecorder", Video="com.coloros.video";
    internal const string ThemeListener="com.nearme.themespace.ring.NotificationMonitorService";
    public static bool Media(string p){return OemPreloads.OptionalMedia(p);}
    internal static readonly Dictionary<string,string[]> Mirrors=new Dictionary<string,string[]>(StringComparer.Ordinal){
        {Shopping,new[]{"amazonshopping_ww"}},
        {"com.amazon.mp3",new[]{"amazonmusicunlimited_ww"}},
        {AmazonService,new[]{"amazonshopping_ww","amazonmusicunlimited_ww"}}
    };
    public static string AppCopy(string p){return "/data/app/"+p+"/"+p+".apk";}
    internal const string Game="realme-game:", Instant="com.nearme.instant.platform", Magazine="com.heytap.pictorial";
    internal static readonly Dictionary<string,string> Games=new Dictionary<string,string>(StringComparer.Ordinal){
        {"com.katanlabs.bubblepop","IAA_Bubblepop"},
        {"com.katanlabs.matchballgame","IAA_MatchEmAll"},
        {"com.katanlabs.worm.ioeatemall","IAA_Worm.io"},
        {"com.katanlabs.wordconnectwondersofview","IAA_WondersofView"},
        {"com.fullmetalgamedev.fruitshooting","IAA_FruitShooting"},
        {"com.block.juggle","BlockBlast_global"}
    };
    public static bool LocalOnly(string id){return id!="com.block.juggle"&&Games.ContainsKey(id);}
    internal static string GameApk(string p){return GamesRoot+Games[p]+"/"+p+".apk";}
    internal const string Stub="realme-stub:", Other="realme-review:";

    internal static bool ReadOnly(string mounts,string partition="/my_product"){
        var rows=mounts.Lines().Select(l=>Regex.Split(l,@"\s+")).Where(r=>r.Length>1&&
            (r[1]==partition||r[1].StartsWith(partition+"/",StringComparison.Ordinal))).ToArray();
        if(rows.Length!=1||rows[0].Length!=6||rows[0][1]!=partition||rows[0][2]!="erofs")return false;
        var flags=rows[0][3].Split(',');
        return flags.Contains("ro")&&!flags.Contains("rw");
    }
    static bool Exact(string dump,string field,string expected){
        var matches=Regex.Matches(dump,@"(?m)^[ \t]*"+field+@"=([^\r\n]*)");
        return matches.Count==1&&matches[0].Groups[1].Value.Trim()==expected;
    }
    internal static string Evidence(string p,string path,string dump){
        if(Catalog.Banned(p)||(!OemPreloads.ImagePath(path)&&!OemPreloads.CopyPath(path,p))||
            !Regex.IsMatch(dump,@"(?m)^[ \t]*Package \["+Regex.Escape(p)+@"\]\s*\(")||
            !Exact(dump,"codePath",path.Substring(0,path.LastIndexOf('/')))||
            !Exact(dump,"installerPackageName","null")||!Exact(dump,"installerPackageUid","-1")||
            !Exact(dump,"initiatingPackageName","null")||!Exact(dump,"originatingPackageName","null")||
            !Exact(dump,"packageSource","0"))return null;
        var row=Regex.Match(dump,@"(?m)^[ \t]*User 0:(?<state>[^\r\n]*\binstalled=true\b[^\r\n]*)\r?\n[ \t]*installReason=0[ \t]*\r?$");
        if(!row.Success||Regex.IsMatch(row.Value,@"\b(hidden|quarantined|suspended|instant|virtual)=true\b"))return null;
        bool copy=path.StartsWith("/data/",StringComparison.Ordinal);
        if(copy||!path.StartsWith(Root,StringComparison.Ordinal)){
            if(copy&&!OemPreloads.CopyPath(path,p))return null;
            if(path.StartsWith(GamesRoot,StringComparison.Ordinal)&&Games.ContainsKey(p)&&path!=GameApk(p))return null;
            var version=Regex.Matches(dump,@"(?m)^[ \t]*versionCode=([1-9][0-9]{0,9})[ \t]");
            if(version.Count==1&&Exact(dump,"splits","[base]")&&
                    Regex.IsMatch(row.Value,@"\bnotLaunched=true\b")&&Regex.IsMatch(row.Value,@"\bstopped=true\b")&&
                    Regex.IsMatch(row.Value,@"\benabled=0\b"))
                    return (Games.ContainsKey(p)?Game:Partner)+version[0].Groups[1].Value+":"+path;
            return Other+path;
        }
        bool meta=(p=="com.facebook.katana"&&path==Root+"Facebook/Facebook.apk")||
            (p=="com.instagram.android"&&path==Root+"InstagramStub/InstagramStub.apk");
        bool stub=meta&&Regex.IsMatch(row.Value,@"\bnotLaunched=true\b")&&
            Regex.IsMatch(dump,@"(?m)^[ \t]*versionCode=1[ \t]")&&
            Regex.IsMatch(dump,@"(?m)^[ \t]*versionName=stub \(\d+(\.\d+){1,5}\)[ \t]*\r?$");
        return (stub?Stub:Other)+path;
    }
    internal static Dictionary<string,string> Paths(string data){
        var paths=new Dictionary<string,string>(StringComparer.Ordinal);
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var line in data.Lines()){
            var pair=Regex.Match(line,@"^package:.+=([a-zA-Z0-9_.]+)\s+installer=\S+\z");
            if(!pair.Success||!seen.Add(pair.Groups[1].Value))return new Dictionary<string,string>();
            var m=Regex.Match(line,@"^package:(/[^ \t]+)=("+Catalog.NamePattern+@")[ \t]+installer=null\z");
            if(!m.Success)continue;
            string p=m.Groups[2].Value,path=m.Groups[1].Value;
            if(!OemPreloads.ImagePath(path)&&!OemPreloads.CopyPath(path,p))continue;
            paths.Add(p,path);
        }
        return paths;
    }
}
internal sealed partial class Engine {
    // Hash only canonical paths assembled from verified package IDs or immutable APK inventories.
    string FileDigest(Phone d,string path){
        if(!Regex.IsMatch(path,@"^/[A-Za-z0-9_./~=-]+\.apk\z")||path.Contains("..")||path.Length>512)return "";
        var m=Regex.Match(OptionalRead(d,"sha256sum "+path),@"^([a-f0-9]{64})[ \t]+"+Regex.Escape(path)+@"\z");
        return m.Success?m.Groups[1].Value:"";
    }
    string VerifiedCopy(Phone d,string p,string actual,string mounts,Dictionary<string,string[]> inventories,CancellationToken ct){
        if(!OemPreloads.CopyPath(actual,p))return "";
        string digest=FileDigest(d,actual);
        if(digest.Length==0)return "";
        if(RealmePreloads.Mirrors.ContainsKey(p)){
            foreach(string folder in RealmePreloads.Mirrors[p]){
                string apk="/my_preload/del-app/"+folder+"/"+p+".apk";
                if(OemPreloads.Immutable(apk,mounts)&&FileDigest(d,apk)==digest)return digest;
            }
        }
        foreach(string row in mounts.Lines()){
            ct.ThrowIfCancellationRequested();
            string[] fields=Regex.Split(row,@"\s+");
            if(fields.Length!=6||fields[1]=="/"||!OemPreloads.Immutable(fields[1]+"/app/check.apk",mounts))continue;
            string volume=fields[1];string[] files;
            if(!inventories.TryGetValue(volume,out files)){
                string data=OptionalRead(d,"find "+volume+" -maxdepth 7 -type f -name '*.apk'");
                files=data.Lines().Where(x=>x.StartsWith(volume+"/",StringComparison.Ordinal)&&OemPreloads.ImagePath(x)).Take(4096).ToArray();
                inventories.Add(volume,files);
            }
            foreach(string apk in files.Where(x=>x.EndsWith("/"+p+".apk",StringComparison.Ordinal)).Take(4))
                if(OemPreloads.Immutable(apk,mounts)&&FileDigest(d,apk)==digest)return digest;
        }
        return "";
    }
    void FactoryApps(Phone d,HashSet<string> factory,Dictionary<string,string> result,CancellationToken ct,string only){
        var paths=RealmePreloads.Paths(OptionalRead(d,"pm list packages -f -i --user 0"));
        if(paths.Count==0)return;
        var mounts=OptionalRead(d,"cat /proc/mounts");
        var inventories=new Dictionary<string,string[]>(StringComparer.Ordinal);
        foreach(var item in paths){
            ct.ThrowIfCancellationRequested();
            string p=item.Key;
            bool copy=item.Value.StartsWith("/data/",StringComparison.Ordinal);
            if(!copy&&!OemPreloads.Immutable(item.Value,mounts))continue;
            if((only!=null&&only!=p)||factory.Contains(p)||!Db.Names.ContainsKey(p)||
               Catalog.Banned(p)||XiaomiAds.IsService(p)||Catalog.Assistant(p))continue;
            var dump=OptionalRead(d,"dumpsys package "+p);
            if(Sensitive(p,dump))continue;
            var evidence=RealmePreloads.Evidence(p,item.Value,dump);
            if(evidence==null)continue;
            if(!d.IsRealme&&evidence.StartsWith(RealmePreloads.Stub,StringComparison.Ordinal))evidence=RealmePreloads.Other+item.Value;
            if(copy){
                if(!evidence.StartsWith(RealmePreloads.Game,StringComparison.Ordinal)&&!evidence.StartsWith(RealmePreloads.Partner,StringComparison.Ordinal))continue;
                if(!mounts.Lines().Any(l=>l.StartsWith("/dev/block/",StringComparison.Ordinal)))continue;
                string digest=VerifiedCopy(d,p,item.Value,mounts,inventories,ct);
                if(digest.Length==0)continue;
                evidence+=":"+digest;
            }
            if(evidence.StartsWith(RealmePreloads.Partner,StringComparison.Ordinal)&&
                (Db.ReviewOnly.Contains(p)||Db.Browsers.Contains(p)||Catalog.Social(p)||Catalog.AppMarket(p)))evidence=RealmePreloads.Other+evidence;
            result.Add(p,evidence);
        }
    }
}
}
