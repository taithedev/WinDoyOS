using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace WinDoyOS;
static class Program
{
    [STAThread] static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Desktop());
    }
}

sealed class Desktop : Form
{
    readonly WebView2 web = new(){Dock=DockStyle.Fill, DefaultBackgroundColor=Color.Black};
    readonly string system;
    readonly HttpClient http=new(){BaseAddress=new Uri("https://windoyos-auth.vercel.app/"),Timeout=TimeSpan.FromSeconds(20)};
    string? token;
    bool full=true;
    public Desktop()
    {
        Text="WinDoyOS"; BackColor=Color.Black; FormBorderStyle=FormBorderStyle.None; WindowState=FormWindowState.Maximized;
        KeyPreview=true; Controls.Add(web);
        system=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WinDoyOS","System67");
        foreach(var part in new[]{"Documents","Downloads","Settings","Logs","Profiles","Cache","Runtime","Applications","Themes"})Directory.CreateDirectory(Path.Combine(system,part));
        Shown+=async (_,_)=>{try{
            var env=await CoreWebView2Environment.CreateAsync(userDataFolder:Path.Combine(system,"Runtime","WebView2"));
            await web.EnsureCoreWebView2Async(env);
            var core=web.CoreWebView2;
            core.SetVirtualHostNameToFolderMapping("windoy.local",Path.Combine(AppContext.BaseDirectory,"ui"),CoreWebView2HostResourceAccessKind.DenyCors);
            core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreBrowserAcceleratorKeysEnabled=false;
            core.NavigationStarting+=(_,e)=>{if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out var u)||u.Scheme!="https"||u.Host!="windoy.local")e.Cancel=true;};
            core.NewWindowRequested+=(_,e)=>e.Handled=true;
            core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.WebMessageReceived+=OnMessage;
            core.Navigate("https://windoy.local/index.html");
        }catch(Exception ex){MessageBox.Show("WinDoyOS requires the Microsoft Edge WebView2 Runtime and the bundled ui directory.\n"+ex.Message);Close();}};
        FormClosed+=(_,_)=>http.Dispose();
    }
    void Fullscreen(){full=!full;WindowState=FormWindowState.Normal;FormBorderStyle=full?FormBorderStyle.None:FormBorderStyle.Sizable;WindowState=full?FormWindowState.Maximized:FormWindowState.Normal;if(!full)Size=new Size(1280,800);}
    void Reply(string id,object value,bool ok=true)=>web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new{id,ok,value}));
    string Arg(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    async void OnMessage(object? sender,CoreWebView2WebMessageReceivedEventArgs e)
    {
        if(!Uri.TryCreate(e.Source,UriKind.Absolute,out var u)||u.Scheme!="https"||u.Host!="windoy.local")return;
        string id="";
        try{
            using var doc=JsonDocument.Parse(e.WebMessageAsJson);var r=doc.RootElement;id=Arg(r,"id");var cmd=Arg(r,"cmd");
            switch(cmd){
                case "fullscreen":Fullscreen();Reply(id,full);break;
                case "exit":Reply(id,true);Close();break;
                case "minimize":WindowState=FormWindowState.Minimized;Reply(id,true);break;
                case "system":Reply(id,new{os=Environment.OSVersion.VersionString,cores=Environment.ProcessorCount,ram=GC.GetGCMemoryInfo().TotalAvailableMemoryBytes/1048576,uptime=Environment.TickCount64/1000,root=system,user=Environment.UserName});break;
                case "processes":{
                    var names=new List<object>();foreach(var p in Process.GetProcesses()){using(p){try{names.Add(new{name=p.ProcessName,pid=p.Id,memory=p.WorkingSet64/1048576});}catch{}}}Reply(id,names);break;}
                case "files":{
                    var folder=Folder(Arg(r,"folder"));Reply(id,Directory.EnumerateFiles(folder).Take(1000).Select(p=>new{name=Path.GetFileName(p),bytes=new FileInfo(p).Length}).ToArray());break;}
                case "write":{
                    var folder=Folder(Arg(r,"folder"));var name=Arg(r,"name");var body=Arg(r,"body");
                    if(string.IsNullOrWhiteSpace(name)||name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!name.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)||body.Length>100000)throw new Exception("Use a valid .txt filename.");
                    using(var stream=new FileStream(Path.Combine(folder,name),FileMode.CreateNew,FileAccess.Write))using(var writer=new StreamWriter(stream))writer.Write(body);Reply(id,true);break;}
                case "openFolder":Launch(Folder(Arg(r,"folder")));Reply(id,true);break;
                case "launch":LaunchApp(Arg(r,"app"));Reply(id,true);break;
                case "pickExe":{
                    using var picker=new OpenFileDialog{Filter="Windows executable (*.exe)|*.exe",CheckFileExists=true,Multiselect=false};
                    if(picker.ShowDialog(this)==DialogResult.OK&&MessageBox.Show(this,"Launch this executable with your Windows permissions?\n"+picker.FileName,"Confirm launch",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){Launch(picker.FileName);Reply(id,true);}else Reply(id,false);break;}
                case "auth":{
                    var action=Arg(r,"action");if(!new[]{"register","login","me","logout","preferences"}.Contains(action))throw new Exception("Invalid account action");
                    using var req=new HttpRequestMessage(HttpMethod.Post,"api/account");
                    if(token!=null)req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
                    req.Content=JsonContent.Create(new{action,username=Arg(r,"username"),password=Arg(r,"password"),theme=Arg(r,"theme")});
                    using var response=await http.SendAsync(req);
                    var json=await response.Content.ReadFromJsonAsync<JsonElement>();
                    if(!response.IsSuccessStatusCode)throw new Exception(Arg(json,"error") is {Length:>0} err?err:"Account service unavailable");
                    if(json.TryGetProperty("token",out var t))token=t.GetString();
                    if(action=="logout")token=null;
                    var clean=new Dictionary<string,JsonElement>();foreach(var prop in json.EnumerateObject())if(prop.Name!="token")clean[prop.Name]=prop.Value.Clone();
                    Reply(id,clean);break;}
                default:throw new Exception("Unknown command");
            }
        }catch(Exception ex){if(id.Length>0)Reply(id,ex.Message,false);}
    }
    string Folder(string name)
    {
        if(!new[]{"Documents","Downloads","Applications","Settings","Logs"}.Contains(name))throw new Exception("Invalid folder");
        var path=Path.Combine(system,name);
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new Exception("Linked directories are not supported");
        return path;
    }
    static void Launch(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
    static void LaunchApp(string app)
    {
        var win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        switch(app){
            case "firefox":
                foreach(var p in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}){var f=Path.Combine(p,"Mozilla Firefox","firefox.exe");if(File.Exists(f)){Launch(f);return;}}
                throw new Exception("Firefox is not installed in a standard location. Install it or choose its EXE from Applications.");
            case "notepad":Launch(Path.Combine(win,"System32","notepad.exe"));break;
            case "paint":Launch(Path.Combine(win,"System32","mspaint.exe"));break;
            case "explorer":Launch(Path.Combine(win,"explorer.exe"));break;
            case "calculator":Launch("ms-calculator:");break;
            case "windowsSettings":Launch("ms-settings:");break;
            case "taskmgr":Launch(Path.Combine(win,"System32","Taskmgr.exe"));break;
            default:throw new Exception("Unknown app");
        }
    }
}