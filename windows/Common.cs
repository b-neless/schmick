using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;

[assembly:AssemblyProduct("King Schmick - Endless Reign")]
[assembly:AssemblyCompany("b-neless")]
[assembly:AssemblyCopyright("King Schmick")]
internal static class Game {
    internal const string Title="King Schmick";
    internal const string Name="KingSchmick.html";
    internal const string Launcher="KingSchmick.exe";
    internal static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KingSchmick");
    internal static readonly string Local=Path.Combine(Home, Name);
    internal static readonly string Exe=Path.Combine(Home,Launcher);
    internal static readonly string OptOut=Path.Combine(Home,"offline.flag");
    internal static readonly string Build=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
    internal static readonly Color Navy=Color.FromArgb(19,20,40), Gold=Color.FromArgb(255,209,100);
    internal static Icon Logo { get {return Icon.ExtractAssociatedIcon(Application.ExecutablePath);} }
    internal static string Digest(byte[] data) {
        using (SHA256 hash=SHA256.Create()) return "sha256:"+BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant();
    }
    internal static Version VersionOf(byte[] data) {
        string head=Encoding.UTF8.GetString(data,0,Math.Min(data.Length,512));
        Match m=Regex.Match(head,@"^<!doctype html><!-- KingSchmick v([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}) -->");
        if(!m.Success) throw new InvalidDataException("Unrecognized game build.");
        return new Version(m.Groups[1].Value);
    }
    internal static Version Current(string path) {
        try { using(var f=File.OpenRead(path)) { byte[] head=new byte[512];f.Read(head,0,512);return VersionOf(head); } }
        catch(InvalidDataException) { return new Version(0,0,0); }
        catch(IOException) { return new Version(0,0,0); }
    }
    internal static void Save(string file, byte[] data) {
        string temp=file+"."+Guid.NewGuid().ToString("N")+".part";
        try {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {stream.Write(data,0,data.Length);stream.Flush(true);}
            if(File.Exists(file)) File.Replace(temp,file,null);
            else File.Move(temp,file);
        } finally {if(File.Exists(temp))File.Delete(temp);}
    }
    internal static void Error(Exception e) {MessageBox.Show(e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);}
}
internal sealed class Asset {
    public string name {get;set;}
    public string browser_download_url {get;set;}
    public string digest {get;set;}
    public long size {get;set;}
    public string state {get;set;}
}
internal sealed class Release {
    public string tag_name {get;set;}
    public bool draft {get;set;}
    public bool prerelease {get;set;}
    public Asset[] assets {get;set;}
}
internal static class Updates {
    internal const string Repo="b-neless/schmick";
    internal const string Feed="https://api.github.com/repos/"+Repo+"/releases/latest";
    internal const string Prefix="https://github.com/"+Repo+"/releases/download/";
    const int Max=80*1024*1024;
    internal static Asset Find(string json, Version current, out Version version) {
        version=null;
        var r=new JavaScriptSerializer {MaxJsonLength=1048576}.Deserialize<Release>(json);
        if(r==null||r.prerelease||r.draft||r.assets==null||!Regex.IsMatch(r.tag_name??"",@"^v\d{1,5}\.\d{1,5}\.\d{1,5}$"))return null;
        version=new Version(r.tag_name.Substring(1)); if(version<=current)return null;
        foreach(var a in r.assets) {
            if(a.name==Game.Name && a.state=="uploaded" && a.size>0 && a.size<=Max &&
              a.browser_download_url==Prefix+r.tag_name+"/"+Game.Name &&
              Regex.IsMatch(a.digest??"",@"^sha256:[0-9a-f]{64}$"))return a;
        }
        return null;
    }
    internal static void Apply(string file, Asset a, Version version, byte[] data) {
        if(data.LongLength!=a.size||Game.Digest(data)!=a.digest||Game.VersionOf(data)!=version)
            throw new InvalidDataException("Update verification failed.");
        if(Game.Current(file)<version)Game.Save(file,data);
    }
    static byte[] Fetch(string url, int limit, int timeout, CancellationToken cancel) {
        Uri uri=new Uri(url);
        for(int i=0;i<5;i++){
            cancel.ThrowIfCancellationRequested();
            string h=uri.Host.ToLowerInvariant();
            if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo.Length!=0||
                !(h=="api.github.com"||h=="github.com"||h=="release-assets.githubusercontent.com"||h=="objects.githubusercontent.com"))
                throw new InvalidDataException("Unexpected release location.");
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent="KingSchmick/"+Game.Build;
            req.AllowAutoRedirect=false;
            req.Timeout=timeout;req.ReadWriteTimeout=timeout;
            ServicePointManager.CheckCertificateRevocationList=true;
            using(cancel.Register(req.Abort))
            using(var res=(HttpWebResponse)req.GetResponse()){
                if((int)res.StatusCode/100==3){
                    uri=new Uri(uri,res.Headers["Location"]);continue;
                }
                if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)throw new InvalidDataException("Unexpected release response.");
                using(var stream=res.GetResponseStream())
                using(var dst=new MemoryStream()){
                    byte[] b=new byte[65536];int n;
                    while((n=stream.Read(b,0,b.Length))>0){
                        cancel.ThrowIfCancellationRequested();
                        if(dst.Length+n>limit)throw new InvalidDataException("Release exceeds its expected size.");
                        dst.Write(b,0,n);
                    }
                    return dst.ToArray();
                }
            }
        }
        throw new InvalidDataException("Too many redirects.");
    }
    internal static void Check(CancellationToken cancel,Action<string> status){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Version version;
        string json=Encoding.UTF8.GetString(Fetch(Feed,1024*1024,4200,cancel));
        var a=Find(json,Game.Current(Game.Local),out version);
        if(a==null)return;
        status("Downloading version "+version+" ...");
        byte[] data=Fetch(a.browser_download_url,(int)a.size,30000,cancel);
        cancel.ThrowIfCancellationRequested();
        Apply(Game.Local,a,version,data);
    }
}
