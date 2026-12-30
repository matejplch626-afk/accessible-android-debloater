using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Aad {
// Known optional packages only. Never infer a permission from the manufacturer prefix.
internal static class ManualRules {
    internal const string GamePanel="com.hihonor.gameassistant", Mail="com.hihonor.email";
    internal const string Mirror="com.microsoft.mmx.screenmirroringsrc.accessibility.ScreenMirroringAccessibilityService",
        Swift="com.touchtype.KeyboardService";
    internal static bool Background(string id) {
        switch(id){
            case GamePanel: case "com.hihonor.hnmagicportal": case "com.hihonor.recordassistant":
            case "com.hihonor.search": case "com.hihonor.lens": case "com.hihonor.hnoffice":return true;
            default:return false;
        }
    }
    internal static bool IsOptionalService(string action,string p,string data){
        string name=action=="android.view.InputMethod"&&p==MicrosoftApps.Keyboard?Swift:
            action=="android.accessibilityservice.AccessibilityService"&&p==MicrosoftApps.Link?Mirror:null;
        if(name==null)return false;
        var matches=data.Lines().Where(x=>x.StartsWith(p+"/",StringComparison.Ordinal)).ToArray();
        return matches.Length>0&&matches.All(x=>x==p+"/"+name);
    }
    static string WithoutFilter(string dump,string p,string cls,string permission){
        var pattern=@"(?m)^[ \t]*[a-fA-F0-9]+ "+Regex.Escape(p+"/"+cls)+
            @" filter [a-fA-F0-9]+ permission android\.permission\."+permission+@"[ \t]*\r?$";
        return Regex.Replace(dump,pattern,"");
    }
    internal static string Declarations(string p,string dump){
        // Visibility queries do not declare providers. Keep real intent filters intact.
        dump=Regex.Replace(dump,@"(?m)^[ \t]*queriesIntents=\[[^\r\n]*\][ \t]*\r?$",
            m=>m.Value.Replace("android.speech.RecognitionService","").Replace("android.intent.action.TTS_SERVICE",""));
        if(p==MicrosoftApps.Keyboard)
            dump=WithoutFilter(dump,p,Swift,"BIND_INPUT_METHOD");
        if(p==GamePanel)
            dump=WithoutFilter(dump,p,"com.subao.gamemaster.GameMasterVpnService","BIND_VPN_SERVICE");
        if(p=="com.google.android.apps.tachyon"){
            dump=WithoutFilter(dump,p,".telecom.TachyonTelecomConnectionService","BIND_TELECOM_CONNECTION_SERVICE");
            dump=WithoutFilter(dump,p,"androidx.core.telecom.internal.JetpackConnectionService","BIND_TELECOM_CONNECTION_SERVICE");
        }
        if(p==MicrosoftApps.Link&&dump.Contains(p+"/"+Mirror+" filter ")){
            dump=WithoutFilter(dump,p,Mirror,"BIND_ACCESSIBILITY_SERVICE");
            dump=Regex.Replace(dump,@"(?m)^[ \t]*(android\.accessibilityservice\.AccessibilityService:|Action: ""android\.accessibilityservice\.AccessibilityService"")[ \t]*\r?$","");
        }
        if(p==MicrosoftApps.Link||p==Mail)
            dump=Regex.Replace(dump,@"(?m)^[ \t]*(android\.app\.action\.DEVICE_ADMIN_ENABLED:|Action: ""android\.app\.action\.DEVICE_ADMIN_ENABLED"")[ \t]*\r?$","");
        return dump;
    }
}
internal sealed partial class Engine {
    // Re-evaluate the runtime role during discovery and before each operation.
    bool ExtraRoleSafe(Phone d,string p,string dump){
        if(p==MicrosoftApps.Keyboard){
            var current=OptionalRead(d,"settings --user 0 get secure default_input_method");
            string alternate=ComponentPackage(current);
            if(alternate==""||alternate==p||!List(d,"-e ").ContainsKey(alternate))return false;
            if(!OptionalRead(d,"ime list -s").Lines().Contains(current))return false;
            return OptionalRead(d,"cmd package query-services --components --query-flags 524288 --user 0 -a android.view.InputMethod").Lines().Contains(current);
        }
        if((p==MicrosoftApps.Link||p==ManualRules.Mail)&&dump.Contains("DEVICE_ADMIN_ENABLED")){
            // This output is inspected in memory only. Do not retain device policies.
            string policy=OptionalRead(d,"dumpsys device_policy");
            if(!Regex.IsMatch(policy,@"(?m)^\s*Enabled Device Admins \(User 0(?:,|\))")||
                policy.IndexOf(p,StringComparison.OrdinalIgnoreCase)>=0)return false;
        }
        if(p==ManualRules.GamePanel&&dump.Contains("BIND_VPN_SERVICE")){
            string vpn=OptionalRead(d,"settings --user 0 get secure always_on_vpn_app");
            var live=OptionalRead(d,"dumpsys activity services "+p);
            if((vpn!="null"&&!Regex.IsMatch(vpn,"^"+Catalog.NamePattern+@"\z"))||vpn==p||
                !live.Contains("ACTIVITY MANAGER SERVICES")||live.Contains("GameMasterVpnService"))return false;
        }
        return true;
    }
}
}
