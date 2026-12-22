using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Aad {
// Never overwrite the active data. Commit both references together only after re-reading the new file.
internal sealed class DataStore {
    readonly string folder;
    internal readonly DataSetInfo Builtin;
    internal DataSetInfo Current {get;private set;}
    internal string Previous {get;private set;}
    internal bool Recovered {get;private set;}
    internal string Folder {get{return folder;}}
    internal string Pointer {get{return Path.Combine(folder,"active");}}
    string Settings {get{return Path.Combine(folder,"weekly");}}
    string LastCheck {get{return Path.Combine(folder,"checked");}}
    internal bool Weekly {get{return File.Exists(Settings);} set{
        Directory.CreateDirectory(folder);
        if(value)Files.Atomic(Settings,"on");else if(File.Exists(Settings))File.Delete(Settings);
    }}
    internal bool Due(DateTime now){
        if(!Weekly)return false;
        long ticks;
        try{
            if(!File.Exists(LastCheck)||new FileInfo(LastCheck).Length>32||!Int64.TryParse(File.ReadAllText(LastCheck),out ticks))return true;
            return ticks<=0||ticks>now.Ticks||now.Ticks-ticks>=TimeSpan.TicksPerDay*7;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    internal void Checked(DateTime now){
        try{Files.Atomic(LastCheck,now.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static bool ValidKey(string key){return key=="builtin"||Regex.IsMatch(key,@"^[A-F0-9]{64}\z");}
    internal string Location(string key){
        if(!ValidKey(key)||key=="builtin")throw new InvalidDataException(Ui.BadData);
        return Path.Combine(folder,key+".aad");
    }
    static string Protect(string key,string previous){
        var bytes=Encoding.ASCII.GetBytes("aad1 "+key+" "+previous);
        return Convert.ToBase64String(ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
    }
    string[] ReadPointer(){
        if(new FileInfo(Pointer).Length>8192)throw new InvalidDataException(Ui.BadData);
        string text=File.ReadAllText(Pointer);
        var bytes=ProtectedData.Unprotect(Convert.FromBase64String(text),null,DataProtectionScope.CurrentUser);
        var pieces=Encoding.ASCII.GetString(bytes).Split(' ');
        if(pieces.Length!=3||pieces[0]!="aad1"||!ValidKey(pieces[1])||!ValidKey(pieces[2]))
            throw new InvalidDataException(Ui.BadData);
        return pieces;
    }
    DataSetInfo Load(string key){
        if(key=="builtin")return Builtin;
        string path=Location(key);
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException(Ui.BadData);
        using(var file=File.OpenRead(path))return DataSetInfo.Parse(file,key);
    }
    internal DataStore(string root,DataSetInfo builtin=null){
        folder=Path.Combine(root,"databases-v1");
        Current=Builtin=builtin??new DataSetInfo();Previous=Builtin.Key;
        if(!File.Exists(Pointer))return;
        try{
            var ids=ReadPointer();
            try{Current=Load(ids[1]);Previous=ids[2];}
            catch(Exception){Recovered=true;Current=Load(ids[2]);}
        }catch(Exception){Recovered=true;Current=Builtin;Previous=Builtin.Key;}
    }
    void Activate(DataSetInfo next){
        if(next.Key==Current.Key)return;
        string prior=Current.Key,obsolete=Previous;
        Files.Atomic(Pointer,Protect(next.Key,prior));
        Previous=prior;Current=next;Recovered=false;
        if(obsolete!="builtin"&&obsolete!=prior&&obsolete!=next.Key){
            try{File.Delete(Location(obsolete));}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    internal void Install(DataSetInfo data){
        if(Current.Key==data.Key)return;
        Directory.CreateDirectory(folder);
        string target=Location(data.Key),temporary=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var src=data.Serialize())
            using(var dst=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){src.CopyTo(dst);dst.Flush(true);}
            DataSetInfo verified;
            using(var file=File.OpenRead(temporary))verified=DataSetInfo.Parse(file,data.Key);
            if(File.Exists(target))File.Replace(temporary,target,null);else File.Move(temporary,target);
            Activate(verified);
        }finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    internal void Revert(bool builtin){
        var set=Load(builtin?Builtin.Key:Previous);
        Activate(set);
    }
}
}
