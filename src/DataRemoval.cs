using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Collections.Generic;

namespace Aad {
// Capture the approved scope in the scan. A manufacturer name never authorizes
// a device-wide removal. A missing profile list limits the scope to user 0.
internal sealed partial class Scan {
    internal readonly Dictionary<string,string> EraseVersions=new Dictionary<string,string>();
    internal readonly Dictionary<string,string> RemovableRoots=new Dictionary<string,string>();
    internal readonly Dictionary<string,string> WholeApks=new Dictionary<string,string>();
    internal static string RemovableRoot(string p,string dump){
        var headers=Regex.Matches(dump,@"(?m)^[ \t]*Package \[([^\]\r\n]+)\]");
        var paths=Regex.Matches(dump,@"(?m)^[ \t]*codePath=([^\r\n]+)\r?$");
        var flags=Regex.Matches(dump,@"(?m)^[ \t]*hwflags=([^\r\n]+)\r?$");
        if(headers.Count!=1||headers[0].Groups[1].Value!=p||paths.Count!=1||flags.Count!=1||
            !Regex.IsMatch(flags[0].Groups[1].Value,@"^\[[ \t]*PARSE_IS_REMOVABLE_PREINSTALLED_APK[ \t]*\]$")||
            Regex.IsMatch(dump,@"(?m)^[ \t]*(?:pkgFlags|flags)=\[[^\r\n]*\bUPDATED_SYSTEM_APP\b"))return null;
        return paths[0].Groups[1].Value;
    }
    // On updated system apps dumpsys also prints the inactive factory version.
    // Require both named sections, one package in each and a unique active version.
    internal static string ActiveVersion(string p,string dump,bool system){
        if(!system||!dump.Contains("Hidden system packages:"))return ExactVersion(dump);
        var sections=Regex.Split(dump,@"(?m)^Hidden system packages:\r?$");
        if(sections.Length!=2||Regex.Matches(sections[0],@"(?m)^Packages:\r?$").Count!=1)return null;
        string active=Regex.Split(sections[0],@"(?m)^Packages:\r?$")[1];
        foreach(var part in new[]{active,sections[1]}){
            var headers=Regex.Matches(part,@"(?m)^[ \t]*Package \[([^\]\r\n]+)\]");
            if(headers.Count!=1||headers[0].Groups[1].Value!=p||ExactVersion(part)==null)return null;
        }
        if(!Regex.IsMatch(active,@"(?m)^[ \t]*(?:pkgFlags|flags)=\[[^\r\n\]]*\bUPDATED_SYSTEM_APP\b")||
            !Regex.IsMatch(active,@"(?m)^[ \t]*User 0:[^\r\n]*\binstalled=true\b"))return null;
        return ExactVersion(active);
    }
    void RecordErasure(string p,string dump){
        var v=ActiveVersion(p,dump,SystemApps.Contains(p));
        if(v==null)return;
        EraseVersions[p]=v;
        string root=SystemApps.Contains(p)?RemovableRoot(p,dump):null;
        if(root!=null)RemovableRoots[p]=root;
    }
    internal bool CanErase(string p){return CanRemoveSelected(p)&&EraseVersions.ContainsKey(p);}
    internal bool SameErasure(Scan live,string p){
        if(!CanErase(p)||!live.CanErase(p)||EraseVersions[p]!=live.EraseVersions[p])return false;
        string a,b;
        return WholeApks.TryGetValue(p,out a)==live.WholeApks.TryGetValue(p,out b)&&a==b;
    }
    internal string RemovalHint(string p){
        return Ui.ReturnHint+" "+(!CanErase(p)?Ui.EraseUnavailable:
            Ui.EraseHint+" "+(WholeApks.ContainsKey(p)?Ui.EraseWhole:Ui.EraseOwner));
    }
}
internal sealed partial class Engine {
    internal static bool OnlyOwner(string listing){
        var rows=listing.Lines();
        return rows.Length==2&&rows[0]=="1 users:"&&Regex.IsMatch(rows[1],
            @"^0: id=0, name=[^,\r\n]*, type=full\.SYSTEM, flags=[A-Z_|]+(?: \([a-z]+\))*$");
    }
    bool SingleOwner(Phone d){return OnlyOwner(OptionalRead(d,"cmd user list -v --all"));}
    string VerifiedApk(Phone d,string p,string root,string mounts){
        var rows=OptionalRead(d,"pm path --user 0 "+p).Lines();
        if(rows.Length!=1||!rows[0].StartsWith("package:",StringComparison.Ordinal))return null;
        string apk=rows[0].Substring(8);
        return OemPreloads.Immutable(apk,mounts)&&(root==apk||root==apk.Substring(0,apk.LastIndexOf('/')))?apk:null;
    }
    void InspectErasure(Scan s,CancellationToken ct){
        if(!s.RemovableRoots.Keys.Any(s.CanErase)||!SingleOwner(s.Device))return;
        string mounts=OptionalRead(s.Device,"cat /proc/mounts");
        foreach(var p in s.RemovableRoots.Keys.Where(s.CanErase)){
            ct.ThrowIfCancellationRequested();
            string apk=VerifiedApk(s.Device,p,s.RemovableRoots[p],mounts);
            if(apk!=null)s.WholeApks[p]=apk;
        }
    }
    bool SameErasureTarget(Scan s,string p,string dump){
        if(!s.CanErase(p)||s.EraseVersions[p]!=Scan.ActiveVersion(p,dump,s.SystemApps.Contains(p)))return false;
        if(!s.WholeApks.ContainsKey(p))return true;
        string root=Scan.RemovableRoot(p,dump);
        return root!=null&&s.SystemApps.Contains(p)&&root==s.RemovableRoots[p]&&
            VerifiedApk(s.Device,p,root,OptionalRead(s.Device,"cat /proc/mounts"))==s.WholeApks[p];
    }
    // Back up only the immutable package, never app data. Do not overwrite
    // earlier copies, even if they have the same version number.
    string SaveApk(Scan s,string p,CancellationToken ct){
        var d=s.Device;
        string path=s.WholeApks[p];
        if(!OemPreloads.ImagePath(path))return null;
        var hash=OptionalRead(d,"sha256sum "+path);
        if(!Regex.IsMatch(hash,@"^[a-fA-F0-9]{64}  "+Regex.Escape(path)+@"\z"))return null;
        var folder=Path.Combine(Files.Root,"apk",d.Key);
        Directory.CreateDirectory(folder);
        string id=Guid.NewGuid().ToString("N");
        string name=p+"-"+s.EraseVersions[p]+"-"+id+".apk";
        if(folder.Length+name.Length+6>=260)name=id+".apk";
        string dest=Path.Combine(folder,name);
        string tmp=dest+".part";
        try{
            ct.ThrowIfCancellationRequested();
            var pull=adb.Run("-t "+d.Transport+" pull "+path+" \""+tmp+"\"");
            ct.ThrowIfCancellationRequested();
            if(!pull.Ok||!File.Exists(tmp))return null;
            using(var file=File.OpenRead(tmp))
                if(file.Length==0||!String.Equals(Files.Hash(file),hash.Substring(0,64),StringComparison.OrdinalIgnoreCase))return null;
            File.Move(tmp,dest);
            return dest;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
}
