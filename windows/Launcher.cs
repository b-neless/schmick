using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle("King Schmick")]
[assembly:AssemblyDescription("King Schmick game launcher")]
internal sealed class Launch : Form {
    readonly Label status=new Label();
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    bool opening;
    static string Browser(){
        foreach(string suffix in new[]{@"Microsoft\Edge\Application\msedge.exe",@"Google\Chrome\Application\chrome.exe"})
            foreach(var special in new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.LocalApplicationData}){
                var dir=Environment.GetFolderPath(special);
                if(dir.Length==0)continue;
                string path=Path.Combine(dir,suffix);
                if(File.Exists(path))return path;
            }
        return null;
    }
    internal static ProcessStartInfo Window(string browser,string local){
        if(browser==null)return new ProcessStartInfo(local){UseShellExecute=true};
        return new ProcessStartInfo(browser,"--app=\""+new Uri(local).AbsoluteUri+"\""){UseShellExecute=false};
    }
    Launch(){
        Text=Game.Title;BackColor=Game.Navy;Icon=Game.Logo;
        FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=false;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(420,170);
        Controls.Add(new Label {Text="KING SCHMICK",Bounds=new Rectangle(22,18,380,38),ForeColor=Game.Gold,Font=new Font("Georgia",18,FontStyle.Bold)});
        status.Text="Checking for game updates ...";status.ForeColor=Color.White;status.Font=new Font("Segoe UI",11);status.Bounds=new Rectangle(24,66,375,32);Controls.Add(status);
        var skip=new Button{Text="Play offline now",Bounds=new Rectangle(23,109,160,37),BackColor=Game.Gold,FlatStyle=FlatStyle.Flat};
        skip.Click+=delegate{Play();};Controls.Add(skip);
        Shown+=async delegate{
            try{
                stop.CancelAfter(90000);
                await Task.Run(()=>Updates.Check(stop.Token,msg=>{
                    if(!stop.IsCancellationRequested&&IsHandleCreated)BeginInvoke((Action)(()=>status.Text=msg));
                }));
            }catch(Exception){ /* An offline or invalid release never replaces the local game. */ }
            if(!IsDisposed&&!opening)Play();
        };
        FormClosing+=delegate{stop.Cancel();};
    }
    void Play(){
        if(opening||IsDisposed)return;opening=true;stop.Cancel();
        try {OpenGame();}catch(Exception e){Game.Error(e);}finally{Close();}
    }
    static void OpenGame(){
        if(!File.Exists(Game.Local))throw new FileNotFoundException("Game data is missing. Open the downloaded KingSchmick.exe again to repair it.");
        Process.Start(Window(Browser(),Game.Local));
    }
    internal static void Run(bool immediate){
        if(immediate||File.Exists(Game.OptOut)){OpenGame();return;}
        using(var f=new Launch())Application.Run(f);
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{Run(false);}catch(Exception e){Game.Error(e);}
    }
}
