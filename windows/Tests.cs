using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Web.Script.Serialization;

static class Tests {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Failed: "+name);
        Console.WriteLine("PASS "+name);
    }
    static string Hash(string file){return Game.Digest(File.ReadAllBytes(file));}
    static void Main(){
        var root=Path.GetFullPath(Path.Combine("obj","Test build "+Guid.NewGuid().ToString("N")));
        string path=Path.Combine(root,Game.Name);
        var setup=Assembly.LoadFile(Path.GetFullPath("dist/KingSchmick.exe"));
        var start=setup.GetType("Setup").GetMethod("StartGame",BindingFlags.NonPublic|BindingFlags.Static);
        int links=0,plays=0;
        bool immediate=false;
        Action link=()=>{links++;};
        Action<bool> play=fast=>{plays++;immediate=fast;};
        start.Invoke(null,new object[]{root,link,play});
        Check(links==1&&plays==1&&immediate,"first launch goes directly to play after shortcut creation");
        Check(Hash(path)==Hash("dist/"+Game.Name),"one-click download contains the exact offline game");
        Check(Hash(Path.Combine(root,Game.Launcher))==Hash("obj/"+Game.Launcher),"launcher integrity");
        var time=File.GetLastWriteTimeUtc(path);
        Action blocked=()=>{throw new UnauthorizedAccessException();};
        start.Invoke(null,new object[]{root,blocked,play});
        Check(plays==2&&!immediate,"repeat launch checks for updates even if shortcuts are disabled");
        Check(File.GetLastWriteTimeUtc(path)==time,"repeat launch avoids reinstalling");
        File.WriteAllText(path,"damaged");
        start.Invoke(null,new object[]{root,link,play});
        Check(plays==3&&immediate&&Hash(path)==Hash("dist/"+Game.Name),"recover damaged game header");
        var args=Launch.Window("browser.exe",path);
        Check(!args.UseShellExecute && args.Arguments.Contains("Test%20build") && args.Arguments.StartsWith("--app=\"file:///"),"paths with spaces");
        Version now=new Version(Game.Build),next=new Version(now.Major,now.Minor,now.Build+1),v;
        Check(Game.Current(path)==now,"installed version");
        var data=Encoding.UTF8.GetBytes("<!doctype html><!-- KingSchmick v"+next+" --><html></html>");
        var asset=new Asset{name=Game.Name,state="uploaded",browser_download_url=Updates.Prefix+"v"+next+"/"+Game.Name,digest=Game.Digest(data),size=data.Length};
        var release=new Release{tag_name="v"+next,assets=new[]{asset}};
        string json=new JavaScriptSerializer().Serialize(release);
        Check(Updates.Find(json,now,out v)!=null&&v==next,"accept newer release");
        Check(Updates.Find(json,next,out v)==null,"reject same version");
        Check(Updates.Find(json,new Version(9,0,0),out v)==null,"reject downgrade");
        Check(Updates.Find(json.Replace("github.com","example.com"),now,out v)==null,"reject different host");
        Check(Updates.Find(json.Replace("sha256:","other:"),now,out v)==null,"require SHA-256");
        Check(Updates.Find(json.Replace("false","true"),now,out v)==null,"ignore unpublished builds");
        byte[] bad=(byte[])data.Clone();bad[bad.Length-1]^=1;
        try{ Updates.Apply(path,asset,next,bad);throw new Exception("corrupt update accepted"); }catch(InvalidDataException){}
        try{ Updates.Apply(path,asset,next,new byte[1]);throw new Exception("partial update accepted"); }catch(InvalidDataException){}
        try{ Updates.Apply(path,asset,now,data);throw new Exception("wrong build accepted"); }catch(InvalidDataException){}
        Check(Hash(path)==Hash("dist/"+Game.Name),"damaged, partial and mislabeled downloads leave game intact");
        Updates.Apply(path,asset,next,data);
        Check(Game.Current(path)==next && Hash(path)==asset.digest,"apply verified update");
        start.Invoke(null,new object[]{root,link,play});
        Check(Game.Current(path)==next&&plays==4&&!immediate,"older download opens newer game without downgrading");
        File.Delete(path);
        File.Delete(Path.Combine(root,Game.Launcher));
        Directory.Delete(root);
    }
}
