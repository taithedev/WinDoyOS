using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Data;

namespace WinDoyOS;

static class Program
{
    [STAThread]
    public static void Main()
    {
        var app = new Application();
        app.Run(new Shell());
    }
}

sealed class Flower : FrameworkElement
{
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly Typeface face = new("Consolas");
    readonly FormattedText[,] glyphs = new FormattedText[18, 4];
    public double Time => watch.Elapsed.TotalSeconds;
    public Flower()
    {
        for (int a=0;a<18;a++)
        for (int b=0;b<4;b++)
        {
            double q=a/17.0;
            var brush=new SolidColorBrush(Color.FromRgb((byte)(75+180*q),(byte)(18+211*q),(byte)(49+196*q)));
            brush.Freeze();
            glyphs[a,b]=new FormattedText(".:+*"[b].ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,9,brush,1);
        }
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double t=Time;
        double bloom=Math.Pow(Math.Abs(Math.Sin(t*Math.PI/8.5)),.8);
        double scale=Math.Min(ActualWidth,ActualHeight)*.35*(.025+.975*bloom);
        double angle=t*.48, tilt=.48+.35*Math.Sin(t*.6);
        double cx=ActualWidth/2, cy=ActualHeight*.45;
        var dots=new List<(double x,double y,double z,int shade,int glyph)>();
        for(int petal=0;petal<5;petal++)
        for(int i=1;i<=19;i++)
        for(int j=0;j<19;j++)
        {
            double u=i/19.0,v=(j/18.0)*2-1;
            double a=petal*Math.PI*2/5 + angle + v*.78*Math.Sin(Math.PI*u*.86);
            double r=u*(.96-.12*v*v);
            double x=r*Math.Cos(a), y=r*Math.Sin(a);
            double z=.42*Math.Sin(u*Math.PI)-.29*v*v*u+.14*u*Math.Sin(a*2+t);
            double yy=y*Math.Cos(tilt)-z*Math.Sin(tilt), zz=y*Math.Sin(tilt)+z*Math.Cos(tilt);
            double perspective=1/(1-.21*zz);
            int shade=(int)Math.Clamp(8+6*Math.Sin(u*5.8+v*2)+4*zz+2*Math.Cos(a*3),0,17);
            dots.Add((cx+x*scale*perspective,cy+yy*scale*perspective,zz,shade,(i+j+petal)%4));
        }
        foreach(var d in dots.OrderBy(d=>d.z))
            dc.DrawText(glyphs[d.shade,d.glyph],new Point(d.x,d.y));
        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255,173,196)),null,new Point(cx,cy),Math.Max(2,scale*.026),Math.Max(2,scale*.026));
    }
}

sealed class Shell : Window
{
    readonly Grid root=new();
    readonly Canvas desk=new() { ClipToBounds=true };
    readonly Dictionary<string,Border> windows=new();
    readonly string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WinDoyOS");
    readonly DispatcherTimer clockTimer=new() { Interval=TimeSpan.FromSeconds(1) };
    readonly TextBlock clock=new();
    int z=10;
    bool dark=true;
    string wallpaper="Aurora";
    Border? control;
    public Shell()
    {
        Title="WinDoyOS"; Width=1280; Height=800; MinWidth=840; MinHeight=560;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        WindowState=WindowState.Maximized;
        FontFamily=new FontFamily("Segoe UI");
        Background=Brushes.Black; Content=root;
        Directory.CreateDirectory(data);
        var settings=Path.Combine(data,"settings.txt");
        if(File.Exists(settings))
        {
            var parts=File.ReadAllLines(settings);
            if(parts.Length>0) dark=parts[0]!="Light";
            if(parts.Length>1) wallpaper=parts[1];
        }
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.F11){WindowStyle=WindowStyle==WindowStyle.None?WindowStyle.SingleBorderWindow:WindowStyle.None;WindowState=WindowState.Maximized;e.Handled=true;}};
        Boot();
    }
    static SolidColorBrush B(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    Brush Ink=>dark?B("#F4F5FA"):B("#202331");
    Brush Panel=>dark?B("#F2282C38"):B("#F4F7FAFF");
    Brush Field=>dark?B("#343B49"):B("#E3E8F2");
    TextBlock Text(string s,double size=14,Brush? color=null)
        =>new(){Text=s,FontSize=size,Foreground=color??Ink,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    Button Btn(string s,Action action,Brush? bg=null)
    {
        var b=new Button{Content=s,Padding=new Thickness(12,7,12,7),Margin=new Thickness(3),Background=bg??Field,Foreground=Ink,BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
        b.Click+=(_,_)=>action();return b;
    }
    TextBox Box(string value="",bool multi=false)=>new(){Text=value,AcceptsReturn=multi,TextWrapping=multi?TextWrapping.Wrap:TextWrapping.NoWrap,Background=Field,Foreground=Ink,BorderThickness=new Thickness(0),Padding=new Thickness(10),CaretBrush=Ink,VerticalScrollBarVisibility=multi?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled};
    StackPanel Stack()=>new(){Margin=new Thickness(18)};
    void Boot()
    {
        clockTimer.Stop();
        root.Children.Clear();root.Background=Brushes.Black;
        var flower=new Flower();root.Children.Add(flower);
        var status=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Width=340,Margin=new Thickness(0,0,0,56)};
        var title=Text("W i n D o y O S",27,Brushes.White);title.HorizontalAlignment=HorizontalAlignment.Center;status.Children.Add(title);
        var phase=Text("Initializing",12,B("#C1A3B6"));phase.HorizontalAlignment=HorizontalAlignment.Center;phase.Margin=new Thickness(0,10,0,12);status.Children.Add(phase);
        var progress=new ProgressBar{Height=4,Maximum=30,Foreground=B("#E986B5"),Background=B("#241923"),BorderThickness=new Thickness(0)};status.Children.Add(progress);
        var skip=Btn("Skip animation",()=>{flower.Tag=true;},B("#24212B"));skip.Foreground=Brushes.White;skip.HorizontalAlignment=HorizontalAlignment.Center;status.Children.Add(skip);
        root.Children.Add(status);
        string[] phases={"Starting WinDoy runtime","Preparing desktop environment","Checking local workspace","Loading window manager","Initializing built-in apps","Preparing your desktop"};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
        timer.Tick+=(_,_)=>{
            var t=flower.Time;flower.InvalidateVisual();progress.Value=Math.Min(t,30);
            phase.Text=phases[Math.Min(5,(int)(t/5))]+"   "+Math.Min(100,(int)(t/30*100))+"%";
            if(t>=30||flower.Tag is true){timer.Stop();Desktop();}
        };timer.Start();
    }
    void Desktop()
    {
        if(desk.Parent is System.Windows.Controls.Panel previous)previous.Children.Remove(desk);
        root.Children.Clear();root.Background=Brushes.Black;windows.Clear();desk.Children.Clear();control=null;
        var layout=new Grid();layout.RowDefinitions.Add(new(){Height=new GridLength(32)});layout.RowDefinitions.Add(new());layout.RowDefinitions.Add(new(){Height=new GridLength(83)});root.Children.Add(layout);
        var bg=new Border{Background=Wallpaper()};layout.Children.Add(bg);Grid.SetRowSpan(bg,3);
        var top=new DockPanel{Background=Panel,LastChildFill=true};layout.Children.Add(top);
        var logo=Btn("◈",Menu,Brushes.Transparent);logo.Padding=new Thickness(7,0,7,0);DockPanel.SetDock(logo,Dock.Left);top.Children.Add(logo);
        foreach(var pair in new[]{("WinDoy", "About"),("File","Files"),("View","Settings"),("Go","Launchpad"),("Window","Activity")})
        {
            var b=Btn(pair.Item1,()=>Open(pair.Item2),Brushes.Transparent);b.Padding=new Thickness(8,0,8,0);DockPanel.SetDock(b,Dock.Left);top.Children.Add(b);
        }
        clock.Foreground=Ink;clock.Margin=new Thickness(8,0,14,0);DockPanel.SetDock(clock,Dock.Right);top.Children.Add(clock);
        var cc=Btn("☷",Menu,Brushes.Transparent);cc.Padding=new Thickness(8,0,8,0);DockPanel.SetDock(cc,Dock.Right);top.Children.Add(cc);
        top.Children.Add(new Border());
        Grid.SetRow(desk,1);layout.Children.Add(desk);
        var greeting=Text("WinDoyOS",42,Brushes.White);greeting.Opacity=.78;Canvas.SetLeft(greeting,32);Canvas.SetTop(greeting,28);desk.Children.Add(greeting);
        var date=Text(DateTime.Now.ToString("dddd, MMMM d"),17,Brushes.White);Canvas.SetLeft(date,35);Canvas.SetTop(date,85);desk.Children.Add(date);
        var dock=new Border{Background=Panel,CornerRadius=new CornerRadius(22),Padding=new Thickness(8),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,BorderBrush=B("#448F9EB8"),BorderThickness=new Thickness(1)};
        var icons=new StackPanel{Orientation=Orientation.Horizontal};dock.Child=icons;
        foreach(var app in Apps)
        {
            var tile=new StackPanel{Width=59};
            var b=Btn(app.icon,()=>Open(app.name),B(app.color));b.FontSize=24;b.Height=44;b.Foreground=Brushes.White;b.Padding=new Thickness(0);b.Margin=new Thickness(4,0,4,2);b.ToolTip=app.name;tile.Children.Add(b);
            var label=Text(app.name,10);label.HorizontalAlignment=HorizontalAlignment.Center;tile.Children.Add(label);icons.Children.Add(tile);
        }
        Grid.SetRow(dock,2);layout.Children.Add(dock);
        clockTimer.Tick-=Tick;clockTimer.Tick+=Tick;Tick(this,EventArgs.Empty);clockTimer.Start();
    }
    void Tick(object? sender,EventArgs e)=>clock.Text=DateTime.Now.ToString("ddd MMM d   h:mm tt");
    Brush Wallpaper()
    {
        var stops=new GradientStopCollection();
        string[] colors=wallpaper switch{"Midnight"=>new[]{"#080C20","#24254E","#613764"},"Ocean"=>new[]{"#042442","#1C6A9B","#48A8B5"},"Rose"=>new[]{"#23143C","#9C4475","#E9A9AA"},_=>new[]{"#101D4F","#4354A2","#A67BBD","#F1A59D"}};
        for(int i=0;i<colors.Length;i++)stops.Add(new((Color)ColorConverter.ConvertFromString(colors[i]),i/(double)(colors.Length-1)));
        return new LinearGradientBrush(stops,32);
    }
    readonly (string name,string icon,string color)[] Apps={
        ("Files","▣","#337BE5"),("Launchpad","⠿","#6B7196"),("Notes","≡","#D2A12C"),("Terminal","›_","#242735"),("Calculator","±","#DD8D37"),("Activity","∿","#21866C"),("Settings","⚙","#69758C"),("About","◈","#8056B7")
    };
    void Menu()
    {
        if(control!=null){desk.Children.Remove(control);control=null;return;}
        var s=Stack();s.Children.Add(Text("Control Center",19));
        s.Children.Add(Btn("Appearance",()=>Open("Settings")));
        s.Children.Add(Btn("Toggle fullscreen (F11)",()=>{WindowStyle=WindowStyle==WindowStyle.None?WindowStyle.SingleBorderWindow:WindowStyle.None;WindowState=WindowState.Maximized;}));
        s.Children.Add(Btn("Restart WinDoyOS",()=>Boot()));
        s.Children.Add(Btn("Exit to Windows",Close));
        control=new Border{Background=Panel,CornerRadius=new CornerRadius(14),Width=240,Child=s};Canvas.SetRight(control,12);Canvas.SetTop(control,8);System.Windows.Controls.Panel.SetZIndex(control,++z);desk.Children.Add(control);
    }
    void Open(string name)
    {
        if(windows.TryGetValue(name,out var existing)){existing.Visibility=Visibility.Visible;System.Windows.Controls.Panel.SetZIndex(existing,++z);return;}
        var outer=new Border{Width=Math.Min(680,Math.Max(480,desk.ActualWidth-40)),Height=Math.Min(465,Math.Max(300,desk.ActualHeight-40)),CornerRadius=new CornerRadius(13),Background=Panel,BorderBrush=B("#668897AE"),BorderThickness=new Thickness(1),ClipToBounds=true};
        var grid=new Grid();grid.RowDefinitions.Add(new(){Height=new GridLength(43)});grid.RowDefinitions.Add(new());outer.Child=grid;
        var bar=new DockPanel{Background=Field,LastChildFill=true};grid.Children.Add(bar);
        var traffic=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center};
        bool max=false;double oldX=0,oldY=0,oldW=0,oldH=0;
        void Max()
        {
            if(!max){oldX=Canvas.GetLeft(outer);oldY=Canvas.GetTop(outer);oldW=outer.Width;oldH=outer.Height;Canvas.SetLeft(outer,0);Canvas.SetTop(outer,0);outer.Width=desk.ActualWidth;outer.Height=desk.ActualHeight;}
            else{Canvas.SetLeft(outer,oldX);Canvas.SetTop(outer,oldY);outer.Width=oldW;outer.Height=oldH;}max=!max;
        }
        foreach(var spec in new[]{("#FF6058","Close"),("#FFBD2E","Minimize"),("#28C840","Maximize")})
        {
            var dot=new Border{Width=13,Height=13,CornerRadius=new CornerRadius(8),Background=B(spec.Item1),Margin=new Thickness(4),Cursor=Cursors.Hand,ToolTip=spec.Item2};
            dot.MouseLeftButtonDown+=(_,e)=>{e.Handled=true;if(spec.Item2=="Close"){desk.Children.Remove(outer);windows.Remove(name);}else if(spec.Item2=="Minimize")outer.Visibility=Visibility.Collapsed;else Max();};traffic.Children.Add(dot);
        }
        DockPanel.SetDock(traffic,Dock.Left);bar.Children.Add(traffic);
        var title=Text(name,14);title.HorizontalAlignment=HorizontalAlignment.Center;title.FontWeight=FontWeights.SemiBold;bar.Children.Add(title);
        Point start=new();double sx=0,sy=0;
        bar.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2){Max();return;}if(max)return;start=e.GetPosition(desk);sx=Canvas.GetLeft(outer);sy=Canvas.GetTop(outer);bar.CaptureMouse();};
        bar.MouseMove+=(_,e)=>{if(!bar.IsMouseCaptured)return;var p=e.GetPosition(desk);Canvas.SetLeft(outer,Math.Clamp(sx+p.X-start.X,0,Math.Max(0,desk.ActualWidth-120)));Canvas.SetTop(outer,Math.Clamp(sy+p.Y-start.Y,0,Math.Max(0,desk.ActualHeight-43)));};
        bar.MouseLeftButtonUp+=(_,_)=>bar.ReleaseMouseCapture();
        var content=AppContent(name);Grid.SetRow(content,1);grid.Children.Add(content);
        outer.PreviewMouseDown+=(_,_)=>System.Windows.Controls.Panel.SetZIndex(outer,++z);
        Canvas.SetLeft(outer,Math.Max(0,(desk.ActualWidth-outer.Width)/2+windows.Count*14));Canvas.SetTop(outer,Math.Max(0,(desk.ActualHeight-outer.Height)/2+windows.Count*12));
        System.Windows.Controls.Panel.SetZIndex(outer,++z);desk.Children.Add(outer);windows[name]=outer;
    }
    FrameworkElement AppContent(string name)
    {
        var s=Stack();
        switch(name)
        {
            case "Files":return Files();
            case "Notes":
            {
                var p=Path.Combine(data,"notes.txt");var editor=Box(File.Exists(p)?File.ReadAllText(p):"",true);
                var d=new DockPanel{Margin=new Thickness(14)};var save=Btn("Save notes",()=>{File.WriteAllText(p,editor.Text);});DockPanel.SetDock(save,Dock.Top);d.Children.Add(save);d.Children.Add(editor);return d;
            }
            case "Terminal":return Terminal();
            case "Calculator":
            {
                var input=Box();var result=Text("0",32);s.Children.Add(input);s.Children.Add(result);
                void Eval(){try{if(input.Text.Any(c=>!"0123456789.+-*/()% ".Contains(c)))throw new Exception();result.Text=Convert.ToString(new DataTable().Compute(input.Text,null),CultureInfo.InvariantCulture)??"0";}catch{result.Text="Invalid expression";}}
                var pad=new UniformGridCompat(4);foreach(string key in new[]{"7","8","9","/","4","5","6","*","1","2","3","-","0",".","=","+"})pad.Children.Add(Btn(key,()=>{if(key=="=")Eval();else input.Text+=key;}));s.Children.Add(pad);s.Children.Add(Btn("Clear",()=>{input.Clear();result.Text="0";}));input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Eval();};break;
            }
            case "Activity":
            {
                var stats=Text("",16);s.Children.Add(stats);var list=new ListBox{Height=220,Background=Field,Foreground=Ink,BorderThickness=new Thickness(0)};s.Children.Add(list);
                void Refresh(){using var current=Process.GetCurrentProcess();stats.Text=$"WinDoyOS memory: {current.WorkingSet64/1048576} MB\nLogical processors: {Environment.ProcessorCount}\nWindows uptime: {TimeSpan.FromMilliseconds(Environment.TickCount64):d\\.hh\\:mm\\:ss}";list.Items.Clear();foreach(var p in Process.GetProcesses().OrderBy(p=>p.Id)){using(p){try{list.Items.Add(p.ProcessName+"  ·  "+p.Id);}catch{}}}}
                s.Children.Add(Btn("Refresh running processes",Refresh));Refresh();break;
            }
            case "Settings":
            {
                s.Children.Add(Text("Appearance",25));s.Children.Add(Btn(dark?"Switch to Light":"Switch to Dark",()=>{dark=!dark;SaveSettings();Desktop();Open("Settings");}));
                s.Children.Add(Text("Wallpaper",18));foreach(var w in new[]{"Aurora","Midnight","Ocean","Rose"})s.Children.Add(Btn(w,()=>{wallpaper=w;SaveSettings();Desktop();Open("Settings");}));break;
            }
            case "Launchpad":
            {
                s.Children.Add(Text("Applications",25));var pad=new UniformGridCompat(3);foreach(var a in Apps.Where(a=>a.name!="Launchpad"))pad.Children.Add(Btn(a.icon+"  "+a.name,()=>Open(a.name)));s.Children.Add(pad);break;
            }
            default:
                s.Children.Add(Text("◈  WinDoyOS",37));s.Children.Add(Text("Version 0.1.0  ·  Native Windows shell",17));s.Children.Add(Text("Runs inside Windows. It does not replace the Windows kernel or install macOS."));s.Children.Add(Text(Environment.OSVersion.VersionString));s.Children.Add(Text("Close unused apps manually for a cleaner session. Your Windows desktop stays intact."));break;
        }
        return new ScrollViewer{Content=s,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    }
    void SaveSettings()=>File.WriteAllLines(Path.Combine(data,"settings.txt"),new[]{dark?"Dark":"Light",wallpaper});
    FrameworkElement Files()
    {
        var dock=new DockPanel{Margin=new Thickness(14)};
        string path=Path.Combine(data,"Files");Directory.CreateDirectory(path);
        var address=Text(path,12);var bar=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(bar,Dock.Top);dock.Children.Add(bar);
        var rows=new ListBox{Background=Field,Foreground=Ink,BorderThickness=new Thickness(0)};
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);dock.Children.Add(bottom);
        bottom.Children.Add(address);var filename=Box("New file.txt");bottom.Children.Add(filename);
        string[] items=Array.Empty<string>();
        void Refresh(){try{address.Text=path;items=Directory.GetFileSystemEntries(path).OrderBy(x=>!Directory.Exists(x)).ThenBy(x=>x).ToArray();rows.Items.Clear();foreach(var x in items)rows.Items.Add((Directory.Exists(x)?"▸  ":"     ")+Path.GetFileName(x));}catch(Exception ex){address.Text=ex.Message;}}
        void Go(string p){if(Directory.Exists(p)){path=p;Refresh();}}
        bar.Children.Add(Btn("Home",()=>Go(Path.Combine(data,"Files"))));bar.Children.Add(Btn("Documents",()=>Go(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))));bar.Children.Add(Btn("Up",()=>{var p=Directory.GetParent(path);if(p!=null)Go(p.FullName);}));bar.Children.Add(Btn("Refresh",Refresh));
        bottom.Children.Add(Btn("Create empty file",()=>{try{var f=filename.Text.Trim();if(f.Length==0||f!=Path.GetFileName(f)||f=="."||f=="..")throw new IOException("Invalid filename");using(File.Open(Path.Combine(path,f),FileMode.CreateNew)){}Refresh();}catch(Exception ex){address.Text=ex.Message;}}));
        rows.MouseDoubleClick+=(_,_)=>{if(rows.SelectedIndex<0||rows.SelectedIndex>=items.Length)return;var item=items[rows.SelectedIndex];if(Directory.Exists(item))Go(item);else{try{if(new FileInfo(item).Length>1000000||!new[]{".txt",".md",".json",".csv",".log",".xml",".cs"}.Contains(Path.GetExtension(item).ToLowerInvariant())){address.Text="Preview supports small text files only.";return;}MessageBox.Show(this,File.ReadAllText(item),Path.GetFileName(item));}catch(Exception ex){address.Text=ex.Message;}}};
        dock.Children.Add(rows);Refresh();return dock;
    }
    FrameworkElement Terminal()
    {
        var d=new DockPanel{Margin=new Thickness(12)};
        var input=Box();DockPanel.SetDock(input,Dock.Bottom);d.Children.Add(input);
        var output=Box("WinDoy Terminal 0.1\nType help for commands.\n",true);output.IsReadOnly=true;output.FontFamily=new FontFamily("Consolas");d.Children.Add(output);
        input.KeyDown+=(_,e)=>{if(e.Key!=Key.Enter)return;string cmd=input.Text.Trim();input.Clear();if(cmd=="clear"){output.Clear();return;}string result=cmd.ToLowerInvariant() switch{"help"=>"help, clear, date, time, whoami, uptime, sysinfo, ipconfig, apps","date"=>DateTime.Now.ToLongDateString(),"time"=>DateTime.Now.ToLongTimeString(),"whoami"=>Environment.UserName,"uptime"=>TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(),"sysinfo"=>Environment.OSVersion+" / "+Environment.ProcessorCount+" logical CPUs","ipconfig"=>string.Join("\n",NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up).Select(n=>n.Name+": "+string.Join(", ",n.GetIPProperties().UnicastAddresses.Select(a=>a.Address.ToString())))),"apps"=>string.Join(", ",Apps.Select(a=>a.name)),_=>"Unknown command"};output.AppendText("\nwinDoy > "+cmd+"\n"+result+"\n");output.ScrollToEnd();};
        return d;
    }
}
sealed class UniformGridCompat : System.Windows.Controls.Primitives.UniformGrid
{
    public UniformGridCompat(int columns){Columns=columns;Margin=new Thickness(0,12,0,0);}
}
