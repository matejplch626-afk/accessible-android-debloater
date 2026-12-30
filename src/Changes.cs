using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;

namespace Aad {
internal sealed class Journal {
    readonly string file;
    public readonly Dictionary<string,string> Items=new Dictionary<string,string>();
    public Journal(Phone d,Catalog db) {
        file=Path.Combine(Files.Root,"obnova",d.Key+".txt");
        if(File.Exists(file))foreach(string line in File.ReadAllLines(file)){
            string[] parts=line.Split(' ');
            if(parts.Length!=2||Items.ContainsKey(parts[0])||!db.Names.ContainsKey(parts[0])||Catalog.Banned(parts[0])||
                !Regex.IsMatch(parts[1],@"^(?:[PRD][01]|[PR]3)$"))
                throw new PhoneError(Ui.JournalCorrupt);
            Items.Add(parts[0],parts[1]);
        }
    }
    public void Set(string p,string action){
        if(action==null)Items.Remove(p);else Items[p]=action;
        Files.Atomic(file,string.Join("\r\n",Items.Select(e=>e.Key+" "+e.Value)));
    }
}
internal sealed class Report {
    readonly Catalog catalog;
    public Report(Catalog db){catalog=db;}
    public int Removed,Disabled,Skipped,Restored;
    public bool Cancelled,DisableOnly;
    public string Problem="";
    public readonly StringBuilder Log=new StringBuilder();
    public void Note(string p,string text){
        string name;
        var label = catalog.Names.TryGetValue(p, out name) ? name+" ("+p+")" : p;
        Log.AppendLine(label+" — "+text);
    }
    public void Skip(string p,string text){Skipped++;Note(p,text);}
    public string Summary(bool restore){
        return (Cancelled?Ui.Cancelled:Problem.Length>0?Ui.Interrupted:Ui.Complete)+
          (restore?Ui.CountRestored+Restored:DisableOnly?Ui.CountDisabled+Disabled:Ui.CountRemoved+Removed+Ui.AlsoDisabled+Disabled)+Ui.CountSkipped+Skipped+". "+Problem;
    }
}
internal sealed partial class Engine {
    static readonly Regex forbidden=new Regex(@"(?i)BIND_ACCESSIBILITY_SERVICE|AccessibilityService|android\.intent\.action\.TTS_SERVICE|android\.speech\.tts|BIND_INPUT_METHOD|BIND_DEVICE_ADMIN|BIND_TRUST_AGENT|DEVICE_ADMIN_ENABLED|android\.speech\.RecognitionService|BIND_TEXT_SERVICE|BIND_NOTIFICATION_LISTENER_SERVICE|BIND_VPN_SERVICE|BIND_INCALL_SERVICE|BIND_AUTOFILL_SERVICE|BIND_CREDENTIAL_PROVIDER_SERVICE|android\.intent\.category\.HOME\b|android\.permission\.BIND_TELECOM_CONNECTION_SERVICE");
    static bool Sensitive(string p,string dump){
        dump=ManualRules.Declarations(p,dump);
        if(OemPreloads.OptionalListener(p))
            dump=Regex.Replace(dump,@"(?m)^[ \t]*[a-fA-F0-9]+ "+Regex.Escape(p)+
                @"/[a-zA-Z0-9_.$]+ filter [a-fA-F0-9]+ permission android\.permission\.BIND_NOTIFICATION_LISTENER_SERVICE[ \t]*\r?$","");
        return forbidden.IsMatch(dump) || (!Catalog.Assistant(p)&&
            dump.IndexOf("BIND_VOICE_INTERACTION",StringComparison.OrdinalIgnoreCase)>=0);
    }
    // Recheck the exact app, declared services, version and original user state.
    string Before(Scan s,string p,bool eraseData=false){
        if(s.Accessory(p)||Db.Withheld.Contains(p)||!s.Available(p)||Catalog.Banned(p)||!Db.Names.ContainsKey(p))return null;
        if(AdCenter.IsService(p)&&!AdCenter.Supported(s,p))return null;
        string dump=Shell(s.Device,"dumpsys package "+p);
        if(WatchGuard.Declared(dump)){s.Companions.Add(p);return null;}
        if(eraseData&&!SameErasureTarget(s,p,dump))return null;
        if(!ExtraRoleSafe(s.Device,p,dump))return null;
        bool ms=MicrosoftApps.Matches(p);
        if(ms&&(!s.MicrosoftChoices.Contains(p)||!MicrosoftApps.Allowed(Db,p)))return null;
        var original=EligibleState(s,p,CheckSamsungSetup(s.Device,p,dump),ms);
        if(original==null||(s.Versions.ContainsKey(p)&&Scan.ExactVersion(dump)!=s.Versions[p]))return null;
        var now=List(s.Device,"-U ");
        int uid;
        if(!now.TryGetValue(p,out uid)||uid!=s.Installed[p]||now.Values.Count(v=>v==uid)!=1)return null;
        return original;
    }
    static string EligibleState(Scan s,string p,string dump,bool microsoft=false){
        if(!dump.Contains("Package ["+p+"]")||Sensitive(p,dump)||
            (s.SystemApps.Contains(p)&&!Regex.IsMatch(dump,@"(?im)^\s*(pkgFlags|flags)=\[[^\]\r\n]*\bSYSTEM\b"))||
            (!s.SystemApps.Contains(p)&&!s.Provisioned.ContainsKey(p)&&!(microsoft&&MicrosoftApps.Matches(p)))||
            Regex.IsMatch(dump,@"(?im)^\s*(pkgFlags|flags)=\[[^\]\r\n]*\bPERSISTENT\b"))return null;
        // Check the whole user row. OEMs may put restrictions after the enabled field.
        var row = Regex.Match(dump, @"(?m)^[ \t]*User 0:[^\r\n]*");
        if (!row.Success || !Regex.IsMatch(row.Value, @"\binstalled=true\b") ||
            Regex.IsMatch(row.Value, @"\b(hidden|suspended|instant|quarantined)=true\b")) return null;
        if(s.Disabled.Contains(p))return s.DisabledCandidate(p)&&Regex.IsMatch(row.Value,@"\benabled=3\b")?"3":null;
        var m = Regex.Match(row.Value, @"\benabled=([01])\b");
        if (!m.Success) return null;
        return m.Groups[1].Value;
    }
    string Status(Phone d,string p){
        bool installed = List(d, "").ContainsKey(p);
        bool enabled = List(d, "-e ").ContainsKey(p);
        bool disabled = List(d, "-d ", true).ContainsKey(p);
        CheckState(installed, enabled, disabled);
        Check(d);
        return !installed ? "R" : disabled ? "D" : "A";
    }
    static bool PolicyBlock(Result r){
        return Regex.IsMatch(r.Out+" "+r.Err,@"(?i)owner.blocked|device.policy|device.admin|user.restricted|protected.package|not.allowed.by|cancelled|aborted|blocked.by");
    }
    void Remove(Scan s,string p,Journal j,Report r,CancellationToken ct,bool preferOff,bool manualRemove,bool eraseData){
        Phone d=s.Device;
        bool whole=eraseData&&s.WholeApks.ContainsKey(p);
        if(whole){
            Check(d);
            if(!SingleOwner(d)||Before(s,p,true)==null){r.Skip(p,Ui.ManualChanged);return;}
            string backup=SaveApk(s,p,ct);
            if(backup==null){r.Skip(p,Ui.EraseBackupFailed);return;}
            r.Note(p,Ui.EraseBackup+backup);
        }
        string original=Before(s,p,eraseData);
        if(original==null){r.Skip(p,Ui.UnsafeState);return;}
        if(s.Provisioned.ContainsKey(p)){
            var sources=Partners(d,s.SystemApps,ct,p);
            if(!sources.ContainsKey(p)||sources[p]!=s.Provisioned[p]){r.Skip(p,Ui.UnknownInstaller);return;}
        }
        if(!manualRemove&&original=="3"){r.Skip(p,Ui.DisabledRemove);return;}
        if(manualRemove&&(!s.CanRemoveSelected(p)||List(d,"-s -u ").ContainsKey(p)!=s.SystemApps.Contains(p))){r.Skip(p,Ui.ManualOff);return;}
        bool direct=!manualRemove&&(preferOff||s.DefaultDisable(p));
        if(!RoleSafe(s,p)||Safety(d,ct).Contains(p)){r.Skip(p,Ui.NowProtected);return;}
        if(whole&&!SingleOwner(d)){r.Skip(p,Ui.ManualChanged);return;}
        Check(d);ct.ThrowIfCancellationRequested();
        bool wasDisabled=original=="3";
        string prior;
        j.Items.TryGetValue(p,out prior);
        if(wasDisabled&&prior!=null){
            if(prior[0]!='D'){r.Skip(p,Ui.RestorePending);return;}
            original=prior.Substring(1);
        }
        j.Set(p,"P"+original);
        // Keep the prior undo target when upgrading an AAD disable to a removal.
        // Match the exact version for non-system apps inside PackageManager.
        if(!direct){
            string version=manualRemove&&!s.SystemApps.Contains(p)?"--versionCode "+s.Versions[p]+" ":s.FactoryApk(p)?"--versionCode "+s.Provisioned[p].Split(':')[1]+" ":"";
            string args=eraseData?(whole?"":"--user 0 ")+"--versionCode "+s.EraseVersions[p]+" ":"-k --user 0 "+version;
            var del=adb.Run(d.Prefix+"pm uninstall "+args+p);
            string state=Status(d,p);
            if(state=="R"){
                j.Set(p,"R"+original);r.Removed++;
                r.Note(p,eraseData?(del.Ok&&del.Out=="Success"?(whole?Ui.ErasedWhole:Ui.ErasedOwner):Ui.EraseUnconfirmed):
                    Ui.RemovedForOwner+(!s.SystemApps.Contains(p)?Ui.GameWarning:""));
                return;
            }
            if(wasDisabled){
                j.Set(p,prior);
                r.Skip(p,Ui.ManualFailed+del.Details);return;
            }
            if(state=="D"){j.Set(p,"D"+original);r.Disabled++;r.Note(p,Ui.DisabledForOwner);return;}
            j.Set(p,null);
            if(PolicyBlock(del)){r.Skip(p,Ui.PolicyDenied+del.Details);return;}
            if(del.Ok){r.Skip(p,Ui.RemovalUnconfirmed);return;}
            if(manualRemove){r.Skip(p,Ui.ManualFailed+del.Details);return;}
            ct.ThrowIfCancellationRequested();
            if(Before(s,p)!=original||!RoleSafe(s,p)||Safety(d,ct).Contains(p)||
                (s.FactoryApk(p)&&!Partners(d,s.SystemApps,ct,p).Contains(new KeyValuePair<string,string>(p,s.Provisioned[p])))){r.Skip(p,Ui.CannotDisable);return;}
            Check(d);ct.ThrowIfCancellationRequested();
            j.Set(p,"P"+original);
        }
        var off=adb.Run(d.Prefix+"pm disable-user --user 0 "+p);
        string now=Status(d,p);
        if(now=="D"){j.Set(p,"D"+original);r.Disabled++;r.Note(p,AdCenter.IsService(p)?Ui.AdsVerified:Ui.DisabledForOwner);}
        else if(now=="A"){j.Set(p,null);r.Skip(p,Ui.StillEnabled+(off.Ok?Ui.DisableUnconfirmed:off.Details)+Ui.SettingsHint+(AdCenter.IsService(p)?Ui.AdsManualHint:""));}
        else throw new PhoneError(Ui.MissingAfterDisable);
    }
    // A package can acquire a protected service after the original change or an OS update.
    bool CanRestore(Phone d,string p,Report r,CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        string dump=Shell(d,"dumpsys package "+p);
        if(!dump.Contains("Package ["+p+"]") || Sensitive(p,CheckSamsungSetup(d,p,dump)) || Safety(d,ct).Contains(p)){
            r.Skip(p,Ui.RestoreSafety);
            return false;
        }
        Check(d);
        ct.ThrowIfCancellationRequested();
        return true;
    }
    void Restore(Scan s,string p,Journal j,Report r,CancellationToken ct){
        Phone d=s.Device;
        string entry;
        if(!j.Items.TryGetValue(p,out entry)){r.Skip(p,Ui.NotRecorded);return;}
        var current=Status(d,p);
        if(current=="A"){j.Set(p,null);r.Note(p,Ui.AlreadyEnabled);return;}
        if(entry[1]=='3'&&current=="D"){j.Set(p,null);r.Restored++;r.Note(p,Ui.RestoredOff);return;}
        if(current=="R"&&!List(d,"-s -u ").ContainsKey(p)) {r.Skip(p,Ui.GameRestore);return;}
        if(current=="R"&&entry[0]=='D'){r.Skip(p,Ui.RemovedSince);return;}
        if(current=="R"){
            if(!CanRestore(d,p,r,ct))return;
            Result back=adb.Run(d.Prefix+"cmd package install-existing --user 0 "+p);
            if(Status(d,p)=="R"){r.Skip(p,Ui.RestoreFailed+back.Details);return;}
        }
        if(entry[1]=='3'){
            // This invocation just reinstalled an externally disabled app.
            if(Status(d,p)=="A"){
                if(!CanRestore(d,p,r,ct))return;
                if(s.Accessory(p)||WatchGuard.Declared(Shell(d,"dumpsys package "+p))){r.Skip(p,Ui.RestoreSafety);return;}
                Check(d);ct.ThrowIfCancellationRequested();
                adb.Run(d.Prefix+"pm disable-user --user 0 "+p);
            }
            if(Status(d,p)=="D"){j.Set(p,null);r.Restored++;r.Note(p,Ui.RestoredOff);}
            else r.Skip(p,Ui.RestorePending);
            return;
        }
        if(entry[0]=='D'||Status(d,p)=="D"||entry[1]=='1'){
            if(!CanRestore(d,p,r,ct))return;
            var on=adb.Run(d.Prefix+"pm "+(entry[1]=='1'?"enable":"default-state")+" --user 0 "+p);
            if(!on.Ok&&Status(d,p)=="D")r.Note(p,on.Details);
        }
        if(Status(d,p)=="A"){j.Set(p,null);r.Restored++;r.Note(p,Ui.RestoredVerified);}
        else r.Skip(p,Ui.RestorePending);
    }
    public Report Batch(Scan previous,IEnumerable<string> packages,bool restore,CancellationToken ct,Action<string> progress,bool review=false,bool preferOff=false,bool microsoft=false,bool manualRemove=false,bool allowNoCopy=false,bool eraseData=false) {
        var r=new Report(Db);
        try {
            // Disable offers before removing their installers, preserving provenance.
            var requested=packages.Distinct().OrderBy(p=>!restore&&previous.Provisioned.ContainsKey(p)?(p==RealmePreloads.AmazonService?1:0):2).ToArray();
            if(eraseData&&(!manualRemove||requested.Any(p=>!previous.CanErase(p)))){
                foreach(string p in requested)r.Skip(p,Ui.EraseUnavailable);
                return r;
            }
            if(manualRemove&&(preferOff||restore||(review&&microsoft)||requested.Length==0||
                requested.Any(p=>!previous.CanRemoveSelected(p)||(!previous.SystemApps.Contains(p)&&!allowNoCopy)||MicrosoftApps.Matches(p)!=microsoft||previous.Review.Contains(p)!=review))){
                foreach(string p in requested)r.Skip(p,Ui.ManualOff);
                return r;
            }
            if(!restore&&!manualRemove&&requested.Any(previous.Disabled.Contains)){
                foreach(string p in requested)r.Skip(p,Ui.DisabledRemove);
                return r;
            }
            r.DisableOnly=!manualRemove&&!restore&&(microsoft||preferOff||requested.All(previous.DefaultDisable));
            Scan live=Inspect(ct,progress);
            if(!previous.Device.Same(live.Device))throw new PhoneError(Ui.PhoneChanged);
            if(manualRemove&&requested.Any(p=>!previous.SameRemoval(live,p)||live.Review.Contains(p)!=review||
                (eraseData&&!previous.SameErasure(live,p)))){
                foreach(string p in requested)r.Skip(p,Ui.ManualChanged);
                return r;
            }
            var journal=new Journal(live.Device,Db);
            int i=0;
            foreach(string p in requested){
                ct.ThrowIfCancellationRequested(); i++;
                if((microsoft&&(restore||review))||(!restore&&MicrosoftApps.Matches(p)!=microsoft)){
                    r.Skip(Ui.Item+i,Ui.Ineligible);continue;
                }
                if(!restore&&(previous.Accessory(p)||live.Accessory(p))){
                    r.Skip(Ui.Item+i,WatchGuard.Known(p)?Ui.WatchProtected:Ui.AccessoryProtected);continue;
                }
                if(!Db.Names.ContainsKey(p)||Catalog.Banned(p)||live.Protected.Contains(p)||
                    (XiaomiAds.IsService(p)&&(!live.Device.IsXiaomi||(live.Installed.ContainsKey(p)&&!live.SystemApps.Contains(p))))){
                    r.Skip(Ui.Item+i,Ui.ProtectedUnknown);continue;
                }
                progress((restore?Ui.Restoring:!manualRemove&&(preferOff||live.DefaultDisable(p))?Ui.Disabling:Ui.Processing)+i+Ui.Of+requested.Length+". "+Db.Names[p]+".");
                if(restore)Restore(live,p,journal,r,ct);
                else if(microsoft){
                    if(!MicrosoftApps.Allowed(Db,p)||!previous.MicrosoftChoices.Contains(p)||!live.MicrosoftChoices.Contains(p)||
                        previous.Installed[p]!=live.Installed[p]||previous.SystemApps.Contains(p)!=live.SystemApps.Contains(p)||
                        previous.Provisioned.ContainsKey(p)!=live.Provisioned.ContainsKey(p)||
                        (previous.Provisioned.ContainsKey(p)&&previous.Provisioned[p]!=live.Provisioned[p]))r.Skip(p,Ui.Ineligible);
                    else Remove(live,p,journal,r,ct,!manualRemove,manualRemove,eraseData);
                }
                else if(review==live.NeedsReview(Db,p)&&
                    (review?previous.Review.Contains(p)&&live.Review.Contains(p):previous.Offer(p)&&live.Offer(p))&&
                    previous.Installed[p]==live.Installed[p]&&
                    previous.SystemApps.Contains(p)==live.SystemApps.Contains(p)&&
                    (live.SystemApps.Contains(p)||previous.Provisioned[p]==live.Provisioned[p]))Remove(live,p,journal,r,ct,preferOff,manualRemove,eraseData);
                else r.Skip(p,Ui.Ineligible);
            }
        } catch(OperationCanceledException){r.Cancelled=true;}
        catch(Exception ex){r.Problem=ex.Message;r.Note(Ui.Stopped,ex.Message);}
        return r;
    }
}
}
