using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Input;
using System.Reflection;
using System.Threading;
using Forms=System.Windows.Forms;

[assembly: AssemblyTitle("Scrollbox")]
[assembly: AssemblyProduct("Scrollbox")]
[assembly: AssemblyDescription("Local area-based mouse wheel timer")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Scrollbox {
    internal sealed class Shell {
        internal readonly Window Win;
        readonly Options settings;
        readonly DispatcherTimer timer=new DispatcherTimer();
        readonly Cadence cadence=new Cadence(new Random());
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly bool test;
        readonly IntPtr hwnd;
        readonly bool[] registered = new bool[3];
        internal Zone target;
        Frame frame;
        bool running, paused, selecting, optionsOpen, closing, pendingTest;
        double last, resumeAt, deadline, toastUntil, lastSent=-100;
        int sent;
        string message="", oldBadge=null;
        bool oldHeld;
        double Now {get{return clock.Elapsed.TotalSeconds;}}
        internal T Ui<T>(string name) where T:class {return (T)Win.FindName(name);}
        Button Btn(string name){return Ui<Button>(name);}
        CheckBox Switch(string name){return Ui<CheckBox>(name);}
        TextBlock Label(string name){return Ui<TextBlock>(name);}
        TextBox Field(string name){return Ui<TextBox>(name);}
        static Brush Paint(string color){return (SolidColorBrush)new BrushConverter().ConvertFromString(color);}
        public Shell(bool isTest=false) {
            test=isTest;
            settings=test?new Options():Options.Load();
            using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("Shell.xaml")){
                Win=(Window)XamlReader.Load(data);
            }
            double factor=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-18)/Win.Height,(SystemParameters.WorkArea.Width-12)/Win.Width));
            if(factor>0){Win.Width*=factor;Win.Height*=factor;}
            using(var appIcon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location)){
                if(appIcon!=null)Win.Icon=Imaging.CreateBitmapSourceFromHIcon(appIcon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            }
            Ui<Grid>("TitleBar").MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed) Win.DragMove();};
            Btn("Exit").Click+=(s,e)=>Win.Close();
            Btn("Minimize").Click+=(s,e)=>Win.WindowState=WindowState.Minimized;
            Btn("Gear").Click+=(s,e)=>OptionsToggle();
            Btn("Done").Click+=(s,e)=>OptionsToggle();
            Btn("Less").Click+=(s,e)=>{settings.Ticks=Math.Max(1,settings.Ticks-1);UpdateControls();};
            Btn("More").Click+=(s,e)=>{settings.Ticks=Math.Min(8,settings.Ticks+1);UpdateControls();};
            Btn("Up").Click+=(s,e)=>{settings.Up=true;UpdateControls();};
            Btn("Down").Click+=(s,e)=>{settings.Up=false;UpdateControls();};
            Btn("Run").Click+=(s,e)=>Toggle();
            Btn("Once").Click+=(s,e)=>RequestTest();
            Btn("Draw").Click+=(s,e)=>Pick();
            Field("Low").Text=settings.Min.ToString();Field("High").Text=settings.Max.ToString();
            Field("Chance").Text=settings.QuickChance.ToString();
            Switch("Quick").IsChecked=settings.Quick;
            Switch("Pointer").IsChecked=settings.UsePointer;
            Switch("Outline").IsChecked=settings.Outline;
            Switch("Clock").IsChecked=settings.Clock;
            Switch("Outline").Click+=(s,e)=>UpdateControls();
            Switch("Pointer").Click+=(s,e)=>UpdateControls();
            Switch("Quick").Click+=(s,e)=>UpdateControls();
            foreach(string name in new[]{"Low","High","Chance"}){
                var field=Field(name);
                field.GotKeyboardFocus+=(s,e)=>field.Dispatcher.BeginInvoke(new Action(()=>field.SelectAll()));
                field.PreviewTextInput+=(s,e)=>{foreach(char c in e.Text)if(c<'0'||c>'9')e.Handled=true;};
                field.PreviewKeyDown+=(s,e)=>{
                    if(e.Key==Key.Up||e.Key==Key.Down){
                        int n;
                        if(int.TryParse(field.Text,out n))field.Text=Math.Max(1,Math.Min(field==Field("Chance")?50:3600,n+(e.Key==Key.Up?1:-1))).ToString();
                        e.Handled=true;
                    }
                };
            }
            Win.PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape && !selecting) {
                    if(optionsOpen) OptionsToggle();else Stop();
                    e.Handled=true;
                }
            };
            Win.StateChanged+=(s,e)=>{
                if(selecting||closing) return;
                if(Win.WindowState==WindowState.Normal) {
                    if(running)Pause();
                    pendingTest=false;
                    HideFrame();
                    UpdateControls();
                }
            };
            Win.Closing+=(s,e)=>Close();
            hwnd=new WindowInteropHelper(Win).EnsureHandle();
            HwndSource.FromHwnd(hwnd).AddHook(WindowProc);
            if(!test){
                for(int i=0;i<3;i++){
                    registered[i]=Native.RegisterHotKey(hwnd,1200+i,0x4000,(uint)(0x77+i));
                    if(!registered[i]) {
                        registered[i]=Native.RegisterHotKey(hwnd,1200+i,0x4003,(uint)(i==2?0x30:0x38+i));
                        Label("HK"+(i+1)).Text=registered[i]?("Ctrl+Alt+"+(i==2?0:i+8)):"—";
                    }
                }
            }
            timer.Interval=TimeSpan.FromMilliseconds(85);
            timer.Tick+=(s,e)=>Tick(); timer.Start();
            UpdateControls();
        }
        IntPtr WindowProc(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
            if(msg==0x0312 && !selecting && !closing){
                int id=w.ToInt32();
                if(id<1200 || id>1202)return IntPtr.Zero;
                handled=true;
                Win.Dispatcher.BeginInvoke(new Action(()=>{
                    if(closing||selecting)return;
                    if(id==1202){Stop();return;}
                    if(optionsOpen)return;
                    if(id==1200) Toggle(); else RequestTest();
                }));
            }
            if(msg==0x007E && target!=null && !closing){
                Win.Dispatcher.BeginInvoke(new Action(()=>{if(closing)return;target=null;Stop();Status("Display changed. Select a new area.",true);}));
            }
            return IntPtr.Zero;
        }
        void OptionsToggle(){
            if(selecting)return;
            if(optionsOpen){
                if(!ReadOptions())return;
            }else{
                if(running)Pause();
                pendingTest=false;
            }
            optionsOpen=!optionsOpen;
            Ui<Grid>("OptionsPage").Visibility=optionsOpen?Visibility.Visible:Visibility.Collapsed;
            Ui<Grid>("MainPage").Visibility=optionsOpen?Visibility.Collapsed:Visibility.Visible;
            Btn("Gear").Content=optionsOpen?"\uE72B":"\uE713";
            Btn("Gear").ToolTip=optionsOpen?"Back":"Options";
            UpdateControls();
        }
        bool ReadOptions(){
            int n;
            if(!int.TryParse(Field("Chance").Text,out n)||n<1||n>50){
                Label("OptionsError").Text="Enter a percentage from 1 to 50.";return false;
            }
            Label("OptionsError").Text="";
            settings.QuickChance=n;settings.Outline=Switch("Outline").IsChecked==true;
            settings.Clock=Switch("Clock").IsChecked==true;settings.UsePointer=Switch("Pointer").IsChecked==true;
            settings.Quick=Switch("Quick").IsChecked==true;
            return true;
        }
        bool Sync(bool warn){
            int a,b;
            if(!int.TryParse(Field("Low").Text,out a)||!int.TryParse(Field("High").Text,out b)||a<1||b<a||b>3600){
                if(warn)Status("Use 1–3600 seconds, with the shorter wait first.",true);return false;
            }
            bool changed=settings.Min!=a||settings.Max!=b||settings.Quick!=(Switch("Quick").IsChecked==true);
            if(!ReadOptions())return false;
            settings.Min=a;settings.Max=b;
            if(changed)cadence.Reset();
            if(!test)settings.Save();
            return true;
        }
        void UpdateControls(){
            bool chosen=target!=null;
            Label("AreaName").Text=chosen?"Area selected":"Scroll area";
            Label("AreaHint").Text=chosen?target.Box.Width+" × "+target.Box.Height+" px    ·    "+(settings.UsePointer?"Pointer":"Center point"):"Draw a box over your feed.";
            Label("DrawText").Text=chosen?"Redraw area":"Select area";
            Label("SkipHint").Text=Switch("Quick").IsChecked==true?settings.QuickChance+"% chance of a 2–5 second wait":"Use only the interval above";
            Label("PointerNote").Text=Switch("Pointer").IsChecked==true?"Keep the pointer inside the box. The timer waits when it leaves.":"Off uses the center of your box. Turn this on if your app ignores the test scroll.";
            Switch("Clock").IsEnabled=Switch("Outline").IsChecked==true;
            Switch("Clock").Opacity=Switch("Clock").IsEnabled?1:.42;
            Label("Ticks").Text=settings.Ticks.ToString();
            Btn("More").IsEnabled=settings.Ticks<8;Btn("Less").IsEnabled=settings.Ticks>1;
            foreach(string d in new[]{"Up","Down"}){
                bool active=(d=="Up")==settings.Up;
                Btn(d).Background=Paint(active?"#224941":"#262D37");Btn(d).Foreground=Paint(active?"#86FAD8":"#CAD2DF");
            }
            Btn("Run").IsEnabled=chosen;Btn("Once").IsEnabled=chosen&&!running;
            Label("RunSymbol").Text=running?"\uE769":"\uE768";
            Label("RunText").Text=running?"Pause":paused?"Resume scrolling":"Start scrolling";
            if(!chosen)Status("Select an area to begin.");
            else if(paused) Status("Paused   ·   "+sent+" scrolls sent");
            else if(!running)Status(settings.UsePointer?"Keep your pointer in the box while scrolling.":"Ready   ·   Keep the selected window in front.");
        }
        internal void Status(string s,bool warn=false){
            if(Label("Status").Text!=s)Label("Status").Text=s;
            string c=warn?"#FFCD7A":target==null?"#91A3AD":"#66F0C6";
            if((string)Ui<System.Windows.Shapes.Ellipse>("Led").Tag!=c){
                var dot=Ui<System.Windows.Shapes.Ellipse>("Led");dot.Tag=c;dot.Fill=Paint(c);
            }
        }
        async void Pick(){
            if(selecting||closing)return;
            running=paused=pendingTest=false;cadence.Reset();sent=0;selecting=true;
            HideFrame();Win.Hide();
            try{
                await System.Threading.Tasks.Task.Delay(190);
                if(closing)return;
                using(var pick=new Picker()){
                    if(pick.ShowDialog()==Forms.DialogResult.OK){
                        var area=pick.Area;
                        await System.Threading.Tasks.Task.Delay(130);
                        target=Zone.Pick(area);
                        message=target==null?"Center the box on an open app and try again.":"";
                    }else message="";
                }
            }finally{
                selecting=false;
                if(!closing){
                    Restore();UpdateControls();
                    if(!string.IsNullOrEmpty(message))Status(message,true);
                }
            }
        }
        void Restore(){
            if(!Win.IsVisible)Win.Show();
            Win.WindowState=WindowState.Normal;
            Win.Activate();
        }
        void ShowFrame(){
            HideFrame();
            if(target==null||!settings.Outline)return;
            frame=new Frame(target.Box);frame.ShowPassive();oldBadge=null;
        }
        void HideFrame(){
            if(frame!=null){frame.Close();frame.Dispose();frame=null;}
        }
        void Badge(string s,bool held){
            if(frame==null)return;
            if(!settings.Clock)s="";
            if(s==oldBadge && held==oldHeld)return;
            oldBadge=s;oldHeld=held;
            frame.UpdateBadge(s,held);
        }
        internal void Toggle(){
            if(selecting||optionsOpen||closing)return;
            if(running){Pause();return;}
            if(target==null){Restore();Status("First, select a scroll area.",true);return;}
            if(!Sync(true)){Restore();return;}
            pendingTest=false;paused=false;running=true;toastUntil=0;
            if(cadence.Remaining<=0)cadence.Schedule(settings,true);
            last=Now;resumeAt=last+.55;
            if(Win.WindowState!=WindowState.Minimized)Win.WindowState=WindowState.Minimized;
            ShowFrame();UpdateControls();Tick();
        }
        void Pause(){
            running=false;paused=true;pendingTest=false;
            Badge("Paused",true); UpdateControls();
        }
        internal void Stop(){
            running=paused=pendingTest=false;toastUntil=0;cadence.Reset();
            HideFrame();
            if(!test)Restore();
            UpdateControls();
            if(target!=null)Status("Stopped   ·   "+sent+" scrolls sent");
            sent=0;
        }
        void RequestTest(){
            if(target==null || pendingTest || selecting || optionsOpen || closing || Now-lastSent<.65)return;
            if(!Sync(true))return;
            if(running){Pause();}
            pendingTest=true;
            deadline=Now+5;resumeAt=Now+.55;
            if(Win.WindowState!=WindowState.Minimized)Win.WindowState=WindowState.Minimized;
            ShowFrame(); Badge("Testing…",false);
        }
        void Tick(){
            if(closing||selecting||target==null||(!running&&!pendingTest))return;
            double time=Now, dt=time-last;last=time;
            string hold=target.Check(settings.UsePointer);
            if(hold!=null){
                resumeAt=time+.6;
                if(hold.StartsWith("Window closed")||hold.StartsWith("Window moved")){
                    target=null;Stop();Status(hold,true);return;
                }
                if(pendingTest && time>=deadline){pendingTest=false;HideFrame();Restore();Status(hold+". Test cancelled.",true);return;}
                Badge(hold,true);Status(hold,true);return;
            }
            if(time<resumeAt){Badge("Ready",false);return;}
            if(pendingTest){
                pendingTest=false;
                if(time>deadline){HideFrame();Restore();Status("Test expired. Try again.",true);return;}
                string error=target.Wheel(settings);
                if(error!=null){HideFrame();Restore();Status(error,true);return;}
                lastSent=time;
                Badge("Test sent",false);Status("Test scroll sent.");
                return;
            }
            if(cadence.Advance(dt)){
                string error=target.Wheel(settings);
                if(error!=null){Pause();HideFrame();Restore();Status(error,true);return;}
                sent++;lastSent=time;toastUntil=time+.6;
                cadence.Schedule(settings,false);
            }
            string remain=(cadence.Quick?"Skip in ":"")+Math.Ceiling(cadence.Remaining)+"s";
            Badge(time<toastUntil?"Scrolled":remain,false);
            Status("Next scroll in "+Math.Ceiling(cadence.Remaining)+"s   ·   "+sent+" sent");
        }
        void Close(){
            closing=true;timer.Stop();HideFrame();
            if(!test){
                Sync(false);
                for(int i=0;i<3;i++)if(registered[i])Native.UnregisterHotKey(hwnd,1200+i);
            }
        }
    }
    internal static class Program {
        [STAThread] public static void Main(){
            bool first;
            using(var instance=new Mutex(true,@"Local\Scrollbox-A206B38E-AC7D-4F1C-B9B0-D6FB316FD069",out first)){
                if(!first){MessageBox.Show("Scrollbox is already open. Select it on your taskbar.","Scrollbox");return;}
                try{
                    var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                    var shell=new Shell();
                    app.Run(shell.Win);
                }catch(Exception ex){
                    MessageBox.Show(ex.GetBaseException().Message,"Scrollbox",MessageBoxButton.OK,MessageBoxImage.Warning);
                }
            }
        }
    }
}
