using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Net;
using System.Diagnostics;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Aad {
internal static class Files {
    internal static string Root = DataFolder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    internal static string DataFolder(string profile) {
        // Both editions must see the same recovery records and verified SDK tools.
        string legacy = Path.Combine(profile, "AndroidCisticka");
        return Directory.Exists(legacy) ? legacy : Path.Combine(profile, "AAD");
    }
    public static string Load(string name) {
        using (var stream = typeof(Files).Assembly.GetManifestResourceStream(name))
        using (var sr = new StreamReader(stream,Encoding.UTF8)) return sr.ReadToEnd();
    }
    public static string Hash(Stream stream) {
        using (var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");
    }
    public static string Id(string key) {
        using(var m=new MemoryStream(Encoding.UTF8.GetBytes(key))) return Hash(m).Substring(0,32);
    }
    public static void Atomic(string dest, string value) {
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                byte[] b=Encoding.UTF8.GetBytes(value);
                f.Write(b,0,b.Length); f.Flush(true);
            }
            if(File.Exists(dest)) File.Replace(tmp,dest,null); else File.Move(tmp,dest);
        } finally { if(File.Exists(tmp))File.Delete(tmp); }
    }
}
internal static class Tools {
    public const string Build="37.0.3";
    public const string Url="https://dl.google.com/android/repository/platform-tools_r"+Build+"-win.zip";
    const string ZipDigest="89D108360A3BF2924D3BEA837239EDACCC22FD6FF5BEFD3787C4348A9FE4F09D";
    public static string Home {get {return Path.Combine(Files.Root,"platform-tools-"+Build);}}
    static string Imported {get{return Path.Combine(Files.Root,"adb-"+Build);}}
    public static string Adb {get {return Path.Combine(Directory.Exists(Imported)?Imported:Home,"adb.exe");}}
    public static string Fastboot {get {return Path.Combine(Home,"fastboot.exe");}}
    static readonly Dictionary<string,string> expected=Files.Load("google.hash").Lines()
        .Select(x=>x.Trim().Split(' ')).ToDictionary(x=>x[0],x=>x[1],StringComparer.OrdinalIgnoreCase);
    static readonly string[] core={"adb.exe","AdbWinApi.dll","AdbWinUsbApi.dll"};
    public static bool Ready { get {return Directory.Exists(Imported)?Verify(Imported,true):Verify(Home);} }
    static bool Verify(string dir,bool minimal=false) {
        try {
            if(!Directory.Exists(dir)|| (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0) return false;
            if(Directory.GetFileSystemEntries(dir).Length!=(minimal?core.Length:expected.Count))return false;
            foreach(var pair in expected) {
                if(minimal&&!core.Contains(pair.Key))continue;
                string p=Path.Combine(dir,pair.Key);
                if(!File.Exists(p)||(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
                using(var f=File.OpenRead(p)) if(Files.Hash(f)!=pair.Value)return false;
            }
            return true;
        } catch {return false;}
    }
    // Copy only known files to an isolated directory. Never run a PATH entry or a DLL from the selected directory.
    public static void Import(string path) {
        if(!String.Equals(Path.GetFileName(path),"adb.exe",StringComparison.OrdinalIgnoreCase)||
            !Regex.IsMatch(path,@"^[A-Za-z]:\\"))throw new PhoneError(Ui.ImportError);
        string dir=Path.GetDirectoryName(Path.GetFullPath(path));
        Directory.CreateDirectory(Files.Root);
        string stage=Path.Combine(Files.Root,"import-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try{
            foreach(string name in core){
                string source=Path.Combine(dir,name);
                if(!File.Exists(source)||(File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new PhoneError(Ui.ImportError);
                using(var f=File.OpenRead(source)){
                    if(f.Length>32000000||Files.Hash(f)!=expected[name])throw new PhoneError(Ui.ImportError);
                    f.Position=0;
                    using(var dst=new FileStream(Path.Combine(stage,name),FileMode.CreateNew,FileAccess.Write,FileShare.None))f.CopyTo(dst);
                }
            }
            if(!Verify(stage,true))throw new PhoneError(Ui.ImportError);
            if(Verify(Imported,true))return;
            RetireImport();
            Directory.Move(stage,Imported);
        }finally{
            if(Directory.Exists(stage)){foreach(string name in core)File.Delete(Path.Combine(stage,name));Directory.Delete(stage);}
        }
    }
    static void RetireImport(){
        if(Directory.Exists(Imported))Directory.Move(Imported,Imported+"-old-"+Guid.NewGuid().ToString("N"));
    }
    public static void Download(CancellationToken ct) {
        Directory.CreateDirectory(Files.Root);
        string tmp=Path.Combine(Files.Root,"stazeni-"+Guid.NewGuid().ToString("N")+".zip");
        try {
            var req=(HttpWebRequest)WebRequest.Create(Url);
            req.Timeout=30000;req.ReadWriteTimeout=30000;req.AllowAutoRedirect=false;
            using(ct.Register(()=>req.Abort()))
            using(var r=(HttpWebResponse)req.GetResponse())
            using(var ins=r.GetResponseStream())
            using(var dest=File.Create(tmp)) {
                byte[] buf=new byte[65536];int n;
                while((n=ins.Read(buf,0,buf.Length))>0){
                    ct.ThrowIfCancellationRequested();
                    if(dest.Length+n>12000000)throw new IOException(Ui.UnexpectedSize);
                    dest.Write(buf,0,n);
                }
            }
            ct.ThrowIfCancellationRequested();
            Install(tmp);
        } finally {if(File.Exists(tmp))File.Delete(tmp);}
    }
    public static void Install(string path) {
        Directory.CreateDirectory(Files.Root);
        string stage=Path.Combine(Files.Root,"overeni-"+Guid.NewGuid().ToString("N"));
        using(var f=File.OpenRead(path)){
            if(Files.Hash(f)!=ZipDigest)throw new InvalidDataException(Ui.InvalidDownload);
            if(Ready)return;
            RetireImport();
            f.Position=0;Directory.CreateDirectory(stage);
            try {
                using(var z=new ZipArchive(f,ZipArchiveMode.Read)) {
                    foreach(var name in expected.Keys) {
                        var e=z.GetEntry("platform-tools/"+name);
                        if(e==null)throw new InvalidDataException(Ui.MissingFile+name);
                        using(var src=e.Open())using(var dst=File.Create(Path.Combine(stage,name)))src.CopyTo(dst);
                    }
                }
                if(!Verify(stage))throw new InvalidDataException(Ui.InvalidAdb);
                if(Directory.Exists(Home))Directory.Move(Home,Home+"-neplatne-"+Guid.NewGuid().ToString("N"));
                Directory.Move(stage,Home);
            } finally {if(Directory.Exists(stage)){foreach(var name in expected.Keys)File.Delete(Path.Combine(stage,name));Directory.Delete(stage);}}
        }
    }
}
internal class PhoneError:Exception {public PhoneError(string text):base(text){}}
internal class Result {
    public int Code; public string Out,Err;
    public Result(int n,string s,string e=""){Code=n;Out=s.Trim();Err=e.Trim();}
    public bool Ok {get {return Code==0&&!Regex.IsMatch(Out+"\n"+Err,@"(?im)^\s*(error\b|failure\b|exception\b|securityexception\b|java\.|unknown (command|option)|permission denial|adb(?:\.exe)?:)");}}
    public string Details {get {var x=String.IsNullOrEmpty(Err)?Out:Err;return Regex.Replace(x,@"\s+"," ").SubstringSafe(180);}}
}
internal static class TextExt {
    internal static string SubstringSafe(this string s,int length){return s.Length<=length?s:s.Substring(0,length);}
    internal static string[] Lines(this string s) {return s.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Trim()).Where(l=>l.Length>0).ToArray();}
}
internal interface IAdb {Result Run(string args);}
internal interface IPairing {Result Pair(string endpoint,string code);}
internal sealed class LocalAdb:IAdb,IPairing {
    public Result Pair(string endpoint,string code) {
        if(!Wireless.Endpoint(endpoint)||!Wireless.Code(code))throw new PhoneError(Ui.PairFailed);
        var r=Exec(Tools.Adb,"pair "+endpoint,35000,code);
        return new Result(r.Ok&&r.Out.Contains("Successfully paired")?0:1,"");
    }
    public Result Run(string args) {return Exec(Tools.Adb,args,args.Contains(" pull ")?180000:args.Contains("uninstall ")||args.Contains("install-existing ")?75000:25000);}
    internal static Result Exec(string exe,string args,int timeout,string input=null) {
        var si=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe),
            RedirectStandardInput=input!=null,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        foreach(string key in new[]{"ANDROID_SERIAL","ADB_SERVER_SOCKET","ANDROID_ADB_SERVER_ADDRESS","ANDROID_ADB_SERVER_PORT"})si.EnvironmentVariables.Remove(key);
        using(var p=Process.Start(si)){
            var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
            if(input!=null){
                try{
                    byte[] line=Encoding.ASCII.GetBytes(input+"\n");
                    try{using(var pipe=p.StandardInput.BaseStream){pipe.Write(line,0,line.Length);pipe.Flush();}}
                    finally{Array.Clear(line,0,line.Length);}
                }
                catch(IOException){try{p.Kill();}catch{}throw new PhoneError(Ui.PairFailed);}
            }
            if(!p.WaitForExit(timeout)){
                try{p.Kill();}catch{}
                throw new PhoneError(Ui.Timeout);
            }
            if(!System.Threading.Tasks.Task.WaitAll(new System.Threading.Tasks.Task[]{stdout,stderr},4000))throw new PhoneError(Ui.IncompleteReply);
            return new Result(p.ExitCode,stdout.Result,stderr.Result);
        }
    }
}
}
