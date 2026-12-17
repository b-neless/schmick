using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
internal sealed class Setup : Form {
    readonly CheckBox desktop=new CheckBox(),update=new CheckBox();
    readonly Button install=new Button(),remove=new Button();
    readonly Label message=new Label();
    static string Link(bool onDesktop){
        string dir=Environment.GetFolderPath(onDesktop?Environment.SpecialFolder.DesktopDirectory:Environment.SpecialFolder.Programs);
        if(String.IsNullOrEmpty(dir))throw new DirectoryNotFoundException("Windows shortcut folder unavailable.");
        return Path.Combine(dir,Game.Title+".lnk");
    }
    static void Shortcut(bool onDesktop,bool create){
        var path=Link(onDesktop);
        if(!create&&!File.Exists(path))return;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        try {
            dynamic link=shell.CreateShortcut(path);
            try {
                if(File.Exists(path)&&!String.Equals((string)link.TargetPath,Game.Exe,StringComparison.OrdinalIgnoreCase)){
                    if(create)throw new IOException("Another shortcut already uses "+path);
                    return;
                }
                if(create){
                    link.TargetPath=Game.Exe;
                    link.Arguments="";
                    link.WorkingDirectory=Game.Home;
                    link.Description="King Schmick - Endless Reign";
                    link.IconLocation=Game.Exe+",0";
                    link.Save();
                }else File.Delete(path);
            }finally{Marshal.FinalReleaseComObject(link);}
        }finally{Marshal.FinalReleaseComObject(shell);}
    }
    static Stream Resource(string name){
        Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(s==null)throw new InvalidDataException("Missing resource "+name);
        return s;
    }
    static byte[] Unpack(string name,bool zipped){
        using(var original=Resource(name))
        using(var input=zipped?(Stream)new GZipStream(original,CompressionMode.Decompress):original)
        using(var data=new MemoryStream()){input.CopyTo(data);return data.ToArray();}
    }
    static bool Extract(string folder,bool repair){
        Directory.CreateDirectory(folder);
        var local=Path.Combine(folder,Game.Name);
        var exe=Path.Combine(folder,Game.Launcher);
        var current=Game.Current(local);
        var build=new Version(Game.Build);
        bool refresh=current<build;
        bool replace=!File.Exists(exe);
        if(!replace){
            try{
                var version=AssemblyName.GetAssemblyName(exe).Version;
                var bundled=Assembly.GetExecutingAssembly().GetName().Version;
                replace=version<bundled || (version==bundled && (repair || Game.Digest(File.ReadAllBytes(exe))!=Payload.LaunchHash));
            }catch(BadImageFormatException){replace=true;}
        }
        if(refresh || (repair && current==build)){
            byte[] game=Unpack("Game.gz",true);
            if(Game.Digest(game)!=Payload.GameHash||Game.VersionOf(game)!=build)
                throw new InvalidDataException("Game content is damaged. Download KingSchmick.exe again.");
            Game.Save(local,game);
        }
        if(replace){
            byte[] launcher=Unpack("Launcher.exe",false);
            if(Game.Digest(launcher)!=Payload.LaunchHash)
                throw new InvalidDataException("Launcher is damaged. Download KingSchmick.exe again.");
            Game.Save(exe,launcher);
        }
        return refresh;
    }
    internal static void StartGame(string folder,Action shortcut,Action<bool> play){
        bool fresh=Extract(folder,false);
        try{shortcut();}
        catch(COMException){}
        catch(UnauthorizedAccessException){}
        catch(IOException){}
        play(fresh);
    }
    static void AddStartMenuLink(){
        if(!File.Exists(Link(false)))Shortcut(false,true);
    }
    void AddLabel(string text,Rectangle r,float size,Color color,bool title){
        var l=new Label{Bounds=r,Text=text,ForeColor=color,Font=new Font(title?"Georgia":"Segoe UI",size,title?FontStyle.Bold:FontStyle.Regular)};
        Controls.Add(l);
    }
    Setup(){
        Text="King Schmick  /  Settings";StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false;MinimizeBox=false;BackColor=Game.Navy;Icon=Game.Logo;
        AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);ClientSize=new Size(534,431);
        using(var banner=Resource("Banner.png"))using(var pic=Image.FromStream(banner))
            Controls.Add(new PictureBox{Bounds=new Rectangle(0,0,534,140),Image=new Bitmap(pic),SizeMode=PictureBoxSizeMode.StretchImage});
        AddLabel("KING SCHMICK",new Rectangle(23,152,480,39),20,Game.Gold,true);
        AddLabel("ENDLESS REIGN     /     WINDOWS     /     v"+Game.Build,new Rectangle(26,192,483,24),10,Color.White,false);
        bool installed=File.Exists(Game.Exe);
        foreach(var box in new[]{desktop,update}){box.Font=new Font("Segoe UI",10);box.ForeColor=Color.White;Controls.Add(box);}
        update.Text="Automatically update game content on launch";
        update.Bounds=new Rectangle(26,226,476,27);update.Checked=!File.Exists(Game.OptOut);
        desktop.Text="Also create a desktop shortcut";desktop.Checked=installed&&File.Exists(Link(true));
        desktop.Bounds=new Rectangle(26,255,476,27);
        message.Font=new Font("Segoe UI",9);message.ForeColor=Color.LightSteelBlue;message.Bounds=new Rectangle(25,295,485,55);
        message.Text="Installs for your account and adds a Start menu shortcut.\r\n"+Game.Home;
        Controls.Add(message);
        install.Text=installed?"Save and repair":"Save settings";
        install.Font=new Font("Segoe UI",11,FontStyle.Bold);install.BackColor=Game.Gold;install.FlatStyle=FlatStyle.Flat;
        install.Bounds=new Rectangle(307,361,201,46);Controls.Add(install);
        remove.Text=installed?"Uninstall":"Cancel";remove.FlatStyle=FlatStyle.Flat;remove.ForeColor=Color.White;
        remove.Font=new Font("Segoe UI",10);remove.Bounds=new Rectangle(26,363,128,42);Controls.Add(remove);
        remove.Click+=delegate{
            if(!File.Exists(Game.Exe)){Close();return;}
            if(MessageBox.Show(this,"Remove King Schmick and its shortcuts? Browser save data will stay on this PC.",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            try{
                Shortcut(false,false);Shortcut(true,false);
                File.Delete(Game.Exe);File.Delete(Game.Local);File.Delete(Game.OptOut);
                if(Directory.GetFileSystemEntries(Game.Home).Length==0)Directory.Delete(Game.Home,false);
                Close();
            }catch(Exception e){Game.Error(e);}
        };
        install.Click+=async delegate{
            install.Enabled=remove.Enabled=desktop.Enabled=update.Enabled=false;message.Text="Verifying and installing game files ...";
            try{
                await Task.Run(()=>Extract(Game.Home,true));
                if(!update.Checked)Game.Save(Game.OptOut,new byte[0]);else File.Delete(Game.OptOut);
                Shortcut(false,true);Shortcut(true,desktop.Checked);
                Close();
            }catch(Exception e){message.Text="Could not save changes. Close any open launcher and try again.";Game.Error(e);desktop.Enabled=update.Enabled=true;}
            finally{install.Enabled=remove.Enabled=true;}
        };
    }
    [STAThread] static void Main(string[] args){
        try{
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(Array.IndexOf(args,"--manage")>=0 || (Control.ModifierKeys & Keys.Shift)!=0){
                using(var f=new Setup())Application.Run(f);
                return;
            }
            StartGame(Game.Home,AddStartMenuLink,Launch.Run);
        }
        catch(Exception e){Game.Error(e);}
    }
}
