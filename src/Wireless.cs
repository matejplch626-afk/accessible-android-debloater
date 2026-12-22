using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace Aad {
// Never pass a pasted string to ADB until it has been reduced to a single approved endpoint.
internal static class Wireless {
    internal static bool Code(string value){return value!=null&&Regex.IsMatch(value,@"^[0-9]{6}\z");}
    internal static bool Endpoint(string value){
        if(value==null||!Regex.IsMatch(value,@"^[0-9]{1,3}(\.[0-9]{1,3}){3}:[1-9][0-9]{3,4}\z"))return false;
        string[] pair=value.Split(':');IPAddress address;
        if(!IPAddress.TryParse(pair[0],out address)||address.ToString()!=pair[0])return false;
        byte[] b=address.GetAddressBytes();int port=Int32.Parse(pair[1]);
        return port>=1024&&port<=65535&&port!=5555&&
            (b[0]==10||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168));
    }
    static bool Name(string id){return Regex.IsMatch(id,@"^adb-[a-zA-Z0-9_.-]{2,170}\._adb-tls-connect\._tcp\.?\z");}
    internal static Dictionary<string,string> Services(Result data,bool pair){
        var result=new Dictionary<string,string>(StringComparer.Ordinal);
        if(!data.Ok)return result;
        string type=pair?"_adb-tls-pairing._tcp":"_adb-tls-connect._tcp";
        foreach(string row in data.Out.Lines()){
            string[] cells=Regex.Split(row,@"\s+");
            if(cells.Length!=3||cells[1].TrimEnd('.')!=type||!Endpoint(cells[2]))continue;
            string name=cells[0]+"."+type;
            if(!Regex.IsMatch(cells[0],@"^adb-[a-zA-Z0-9_.-]{2,170}\z"))continue;
            if(result.ContainsKey(name)&&result[name]!=cells[2])result[name]="";
            else result[name]=cells[2];
        }
        return result;
    }
    internal static string Discover(IAdb bridge,bool pair){
        var data=Services(bridge.Run("mdns services"),pair);
        return data.Count==1?data.Values.First():"";
    }
    internal static void Pair(IAdb bridge,string endpoint,string code){
        if(!Endpoint(endpoint))throw new PhoneError(Ui.BadEndpoint);
        if(!Code(code)||!(bridge is IPairing))throw new PhoneError(Ui.PairFailed);
        try{if(((IPairing)bridge).Pair(endpoint,code).Ok)return;}catch(Exception){}
        throw new PhoneError(Ui.PairFailed);
    }
    internal static string[] Single(IAdb bridge){
        Result r=bridge.Run("devices -l");
        string[] lines=r.Out.Lines();
        if(!r.Ok||lines.Length<1||lines[0]!="List of devices attached")throw new PhoneError(Ui.DeviceListError);
        if(lines.Length>2)throw new PhoneError(Ui.ManyPhones);
        if(lines.Length==1)return null;
        string[] fields=Regex.Split(lines[1],@"\s+");
        if(fields.Length<3||fields[1]!="device"||(!Endpoint(fields[0])&&!Name(fields[0])))throw new PhoneError(Ui.ConnectFailed);
        var ids=fields.Where(f=>f.StartsWith("transport_id:",StringComparison.Ordinal)).ToArray();
        if(ids.Length!=1||!Regex.IsMatch(ids[0],@"^transport_id:[1-9][0-9]{0,18}\z"))throw new PhoneError(Ui.ConnectFailed);
        return new[]{fields[0],ids[0].Substring("transport_id:".Length)};
    }
    static bool Matches(IAdb bridge,string name,string endpoint){
        if(name==endpoint)return true;
        if(!Name(name))return false;
        var map=Services(bridge.Run("mdns services"),false);
        string resolved;
        return map.TryGetValue(name.TrimEnd('.'),out resolved)&&resolved==endpoint&&map.Values.Count(v=>v==endpoint)==1;
    }
    static string Property(IAdb bridge,string transport,string key){
        Result r=bridge.Run("-t "+transport+" shell getprop "+key);
        if(!r.Ok||r.Err.Length>0||r.Out.Length==0)throw new PhoneError(Ui.ConnectFailed);
        return r.Out;
    }
    // A transport is temporary. The history key uses the stable serial read from the phone.
    internal static Phone Read(IAdb bridge,string endpoint,Phone prior){
        if(!Endpoint(endpoint))throw new PhoneError(Ui.BadEndpoint);
        var row=Single(bridge);
        if(row==null)throw new PhoneError(Ui.ConnectFailed);
        if(prior!=null){
            if(prior.NetworkId!=row[0]||prior.Transport!=row[1])throw new PhoneError(Ui.ConnectionChanged);
        }else if(!Matches(bridge,row[0],endpoint))throw new PhoneError(Ui.ConnectFailed);
        string serial=Property(bridge,row[1],"ro.serialno");
        if(!Regex.IsMatch(serial,@"^[A-Za-z0-9_.-]{2,128}\z")||Regex.IsMatch(serial,@"(?i)^(0+|unknown|null|0123456789abcdef|emulator-.*)\z")||
            Property(bridge,row[1],"service.adb.tls.port")!=endpoint.Split(':')[1])throw new PhoneError(Ui.ConnectFailed);
        if(prior!=null&&serial!=prior.Serial)throw new PhoneError(Ui.ConnectionChanged);
        return new Phone{Serial=serial,NetworkId=row[0],Transport=row[1]};
    }
    internal static Phone Attach(IAdb bridge,string endpoint){
        if(!Endpoint(endpoint))throw new PhoneError(Ui.BadEndpoint);
        if(Single(bridge)==null){
            var result=bridge.Run("connect "+endpoint);
            if(!result.Ok||!(result.Out=="connected to "+endpoint||result.Out=="already connected to "+endpoint))
                throw new PhoneError(Ui.ConnectFailed);
        }
        return Read(bridge,endpoint,null);
    }
}
internal sealed partial class Engine {
    Phone bound;
    string address;
    internal bool IsWifi{get{return bound!=null;}}
    internal bool IsLive{get{return adb is LocalAdb;}}
    internal string FindEndpoint(bool pair){return Wireless.Discover(adb,pair);}
    internal void Pair(string endpoint,string code){Wireless.Pair(adb,endpoint,code);}
    internal void Connect(string endpoint){
        if(IsWifi)UseUsb();
        var target=Wireless.Attach(adb,endpoint);
        target.ApiLevel=ReadApi(target);
        if(target.ApiLevel<30)throw new PhoneError(Ui.ConnectFailed);
        Owner(target);
        address=endpoint;bound=target;
        try{Check(target);}catch{UseUsb();throw;}
    }
    internal void UseUsb(){address=null;bound=null;}
    internal void Disconnect(){
        if(bound==null)return;
        var row=Wireless.Single(adb);
        if(row!=null){
            if(row[0]!=bound.NetworkId||row[1]!=bound.Transport)throw new PhoneError(Ui.ConnectionChanged);
            var result=adb.Run("disconnect "+bound.NetworkId);
            if(!result.Ok||!result.Out.StartsWith("disconnected ",StringComparison.OrdinalIgnoreCase))throw new PhoneError(Ui.ConnectFailed);
        }
        UseUsb();
    }
}
}
