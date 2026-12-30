using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Aad {
// Do not infer the install source from the brand or the absence of an installer.
// A system image path needs matching, immutable mount information, including its children.
internal static class OemPreloads {
    static readonly Regex root=new Regex(@"^/(?:product|system|system_ext|vendor|oem|odm|cust|preload|product_h|prism|optics|version|my_preload|my_product|my_region|my_stock|hw_product|hw_cust|mi_ext|oppo_product)\z");
    static readonly Regex apk=new Regex(@"^/[A-Za-z0-9_]+/(?:[A-Za-z0-9_-][A-Za-z0-9._-]*/){1,9}[A-Za-z0-9_-][A-Za-z0-9._-]*\.apk\z");
    static readonly Regex directory=new Regex(@"^/(?:app|priv-app|preload|preloads|preinstall|preinstalled|preloadapp|preinstallapp|system-app|third-app|data-app|del-app|del-app-pre|removable|apps|uninstall|delapp|partner|carrier)(/|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    public static bool ImagePath(string path){
        if(!apk.IsMatch(path)||path.Contains("..")||path.Length>512)return false;
        int split=path.IndexOf('/',1);
        if(split<0||!root.IsMatch(path.Substring(0,split)))return false;
        string rel=path.Substring(split);
        return path.StartsWith("/version/cust/app/",StringComparison.Ordinal)||
            path.StartsWith("/product_h/region_comm/oversea/app/",StringComparison.Ordinal)||directory.IsMatch(rel)||Regex.IsMatch(rel,@"^/(?:etc|region|country|custom|cota|carrier|product|[A-Z]{2,4})/(?:preload|preinstall|app|apps|del-app)/");
    }
    public static bool Immutable(string path,string mounts){
        if(!ImagePath(path))return false;
        string volume=path.Substring(0,path.IndexOf('/',1));
        var entries=mounts.Lines().Select(l=>Regex.Split(l,@"\s+")).Where(r=>r.Length>=2).ToArray();
        if(entries.Any(r=>r[1].StartsWith(volume+"/",StringComparison.Ordinal)&&(path==r[1]||path.StartsWith(r[1]+"/",StringComparison.Ordinal))))return false;
        var rows=entries.Where(r=>r[1]==volume).ToArray();
        if(rows.Length==0&&volume=="/system")rows=entries.Where(r=>r[1]=="/").ToArray();
        if(rows.Length!=1||rows[0].Length!=6||!rows[0][0].StartsWith("/dev/block/",StringComparison.Ordinal))return false;
        string[] fields=rows[0],flags=fields[3].Split(',');
        return (fields[2]=="erofs"||fields[2]=="ext4"||fields[2]=="squashfs")&&flags.Contains("ro")&&!flags.Contains("rw");
    }
    public static bool CopyPath(string path,string p){
        if(Catalog.Banned(p)||path.Length>512||path.Contains(".."))return false;
        return path==RealmePreloads.AppCopy(p)||Regex.IsMatch(path,@"^/data/app/(?:~~[A-Za-z0-9_=-]+/)?"+Regex.Escape(p)+@"-[A-Za-z0-9_=-]+/base\.apk\z");
    }
    public static bool Video(string p){
        return new[]{"com.coloros.video","com.samsung.android.video","com.sec.android.app.videoplayer",
            "com.miui.videoplayer","com.miui.video","com.lge.videoplayer","com.zte.videoplayer","com.tct.android.video","cn.nubia.video"}.Contains(p);
    }
    public static bool Recorder(string p){
        return new[]{"com.coloros.soundrecorder","com.huawei.soundrecorder","com.oneplus.soundrecorder",
            "com.vivo.soundrecorder","com.motorola.audiorecorder","com.tct.soundrecorder","com.ape.soundrecorder","com.nothing.soundrecorder",
            "com.hihonor.soundrecorder","com.asus.soundrecorder","com.transsion.soundrecorder","com.google.android.apps.recorder"}.Contains(p);
    }
    public static bool Theme(string p){
        return new[]{"com.heytap.themestore","com.oplus.themestore","com.nearme.themestore","com.nearme.themespace","com.samsung.android.themestore"}.Contains(p);
    }
    public static bool OptionalMedia(string p){return Recorder(p)||Video(p);}
    // The enabled listener settings and actual accessibility/voice roles are checked separately.
    public static bool OptionalListener(string p){
        return p==MicrosoftApps.Link||Theme(p)||OptionalMedia(p)||RealmePreloads.Mirrors.ContainsKey(p)||
            new[]{"com.spotify.music","com.netflix.mediaclient","com.linkedin.android","com.zhiliaoapp.musically",
            "com.einnovation.temu","com.booking","com.amazon.avod.thirdpartyclient","com.amazon.kindle"}.Contains(p);
    }
}
internal sealed partial class Engine {
    public void OpenAppSettings(Scan previous,string p){
        if(!previous.Available(p)||Catalog.Banned(p)||!Db.Names.ContainsKey(p))throw new PhoneError(Ui.SettingsFailed);
        Phone d=Identify();
        if(!previous.Device.Same(d))throw new PhoneError(Ui.PhoneChanged);
        var live=List(d,"-U ");
        if(!live.ContainsKey(p)||live[p]!=previous.Installed[p]||live.Values.Count(u=>u==live[p])!=1||
            Safety(d,System.Threading.CancellationToken.None).Contains(p)||Before(previous,p)==null||!RoleSafe(previous,p))
            throw new PhoneError(Ui.SettingsFailed);
        const string intent="android.settings.APPLICATION_DETAILS_SETTINGS -d package:";
        string handler=ComponentPackage(OptionalRead(d,resolve+intent+p));
        if(handler!="com.android.settings"||!List(d,"-s ").ContainsKey(handler))throw new PhoneError(Ui.SettingsFailed);
        Check(d);
        string response=OptionalRead(d,"am start --user 0 -W -a "+intent+p+" -p com.android.settings");
        if(!Regex.IsMatch(response,@"(?m)^Status: ok\r?$")||
            !Regex.IsMatch(response,@"(?m)^Activity: com\.android\.settings/"))throw new PhoneError(Ui.SettingsFailed);
    }
}
}
