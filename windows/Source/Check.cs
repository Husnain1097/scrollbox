using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;
using System.Windows.Threading;

namespace Scrollbox {
    // Tests only use directed wheel messages to the small window created here.
    // Pointer-mode system input is never sent during tests.
    internal class Check {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetActiveWindow();
        sealed class WheelTarget:Forms.Form {
            public int Count, Delta;
            public Drawing.Point LastPoint;
            public WheelTarget(){
                StartPosition=Forms.FormStartPosition.Manual;Text="Scrollbox • local input test";
                Bounds=new Drawing.Rectangle(140,130,430,390);
            }
            protected override void WndProc(ref Forms.Message m){
                if(m.Msg==0x020A){
                    Count++;Delta=(short)(m.WParam.ToInt64()>>16);
                    LastPoint=new Drawing.Point((short)m.LParam.ToInt64(),(short)(m.LParam.ToInt64()>>16));
                    m.Result=IntPtr.Zero;
                    return;
                }
                base.WndProc(ref m);
            }
        }
        static string Output {get{return AppDomain.CurrentDomain.BaseDirectory;}}
        static void Assert(bool ok,string description) {
            if(!ok)throw new Exception("FAILED: "+description);
            Console.WriteLine("PASS   "+description);
        }
        static void Render(Window win,string file){
            win.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)Math.Ceiling(win.ActualWidth),(int)Math.Ceiling(win.ActualHeight),96,96,PixelFormats.Pbgra32);
            bmp.Render(win);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
            using(var stream=File.Create(Path.Combine(Output,file+".png"))) enc.Save(stream);
        }
        static void Pump(int ms){
            var until=Stopwatch.StartNew();
            while(until.ElapsedMilliseconds<ms){
                Forms.Application.DoEvents();
                Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Background,new Action(()=>{}));
                System.Threading.Thread.Sleep(6);
            }
        }
        static void Timing(){
            var plan=new Cadence(new Random(64));var opt=new Options();
            int skips=0, eligible=0;bool good=true, prev=false;
            for(int i=0;i<100000;i++){
                plan.Schedule(opt,i==0);
                if(!prev&&i!=0)eligible++;
                if(plan.Quick){skips++;good&=i!=0&&!prev&&plan.Remaining>=2&&plan.Remaining<=5;}
                else good&=plan.Remaining>=30 && plan.Remaining<=45;
                prev=plan.Quick;
            }
            Assert(good,"100,000 intervals respect both ranges, first wait and no adjacent quick skips");
            Assert(Math.Abs((double)skips/eligible-.12)<.006,"Quick skip chance across eligible waits");
            opt.Min=opt.Max=2;opt.Quick=false;
            for(int i=0;i<1000;i++){plan.Schedule(opt,false);good&=plan.Remaining==2&&!plan.Quick;}
            Assert(good,"Fixed cadence and disabled skips");
            Assert(!plan.Advance(90) && plan.Remaining==2,"No catch-up burst after sleeping");
            Assert(!plan.Advance(.5)&&!plan.Advance(.5)&&!plan.Advance(.5)&&plan.Advance(.5),"One scroll becomes due at the configured time");
            opt.Min=3;Assert(!opt.Valid,"Reversed range is invalid");
            Assert(Zone.Middle(new Drawing.Rectangle(-1142,-850,360,480))==new Drawing.Point(-962,-610),"Negative monitor coordinates");
            Assert(Marshal.SizeOf(typeof(Native.Input))==(IntPtr.Size==8?40:28),"Correct native input structure size");
        }
        static void PickTest() {
            using(var picker=new Picker())
            using(var timeout=new Forms.Timer{Interval=4000}){
                timeout.Tick+=(s,e)=>{timeout.Stop();picker.Close();};
                picker.Shown+=(s,e)=>{
                    picker.BeginInvoke(new Action(()=>{
                        var h=picker.Handle;
                        Native.PostMessage(h,0x201,new IntPtr(1),new IntPtr((354<<16)|472));
                        Native.PostMessage(h,0x200,new IntPtr(1),new IntPtr((158<<16)|180));
                        Native.PostMessage(h,0x202,IntPtr.Zero,new IntPtr((158<<16)|180));
                    }));
                };
                timeout.Start();
                var result=picker.ShowDialog();
                var desktop=Forms.SystemInformation.VirtualScreen;
                Assert(result==Forms.DialogResult.OK && picker.Area==new Drawing.Rectangle(desktop.X+180,desktop.Y+158,292,196),
                    "Reverse drag in the actual area picker");
            }
        }
        [STAThread] static int Main(){
            try{
                Timing();
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                var shell=new Shell(true);var win=shell.Win;win.WindowStartupLocation=WindowStartupLocation.Manual;
                win.Left=-5000;win.Top=-5000;win.ShowInTaskbar=false;win.ShowActivated=false;win.Show();
                Pump(130);
                Render(win,"home");
                var button=shell.Ui<Button>("Gear");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(60); Render(win,"options");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert(!shell.Ui<Button>("Run").IsEnabled,"Start disabled without a selection");
                win.Hide();
                PickTest();
                using(var target=new WheelTarget()){
                    target.Show();target.Activate();Pump(210);
                    bool active=SetForegroundWindow(target.Handle);Pump(200);
                    if(!active && Native.GetForegroundWindow()==IntPtr.Zero)
                        Console.WriteLine("No foreground desktop. Testing focus with the test thread's active window.");
                    var area=target.RectangleToScreen(new Drawing.Rectangle(55,57,240,180));
                    var o=new Options{Quick=false};
                    var z=Zone.Pick(area,true);
                    Assert(z!=null && z.Window==target.Handle,"Box center resolves to test window");
                    Assert(Zone.Pick(area)==null,"Real picker rejects the control panel");
                    Assert(z.Check(false)==null,"Test window is active and unobscured");
                    Drawing.Point before,after;Native.GetCursorPos(out before);
                    using(var frame=new Frame(area)){
                        int paints=0;
                        frame.Paint+=(s,e)=>paints++;
                        frame.ShowPassive();frame.UpdateBadge("40s",false);Pump(120);
                        Assert(paints>0,"Countdown frame is painted");
                        Assert(z.Check(false)==null&&Native.WindowFromPoint(z.Center)==target.Handle,"Click-through frame leaves target active");
                        if(!area.Contains(before))Assert(z.Check(true)!=null,"Pointer mode blocks a pointer outside the box");
                        Assert(z.Wheel(o)==null,"Directed wheel event dispatched");Pump(100);
                        Native.GetCursorPos(out after);
                        Assert(target.Count==1&&target.Delta==-120&&target.LastPoint==z.Center,"One downward wheel tick at exact box center");
                        Assert(before==after,"Center mode leaves the pointer in place");
                        o.Up=true;o.Ticks=3;z.Wheel(o);Pump(80);
                        Assert(target.Count==2&&target.Delta==360,"Three upward wheel ticks");
                        frame.Close();
                    }
                    using(var cover=new Forms.Form{StartPosition=Forms.FormStartPosition.Manual,Bounds=area,TopMost=true}){
                        cover.Show();cover.Activate();Pump(130);
                        Assert(z.Wheel(o)!=null,"Another foreground window blocks scrolling");
                        cover.Close();
                    }
                    target.Activate();Pump(120);target.Left+=15;Pump(120);
                    Assert(z.Wheel(o)!=null&&target.Count==2,"Moved window blocks scrolling");
                    target.Left-=15;target.Activate();Pump(110);
                    Assert(z.Check(false)==null,"Original window position restores target");
                    shell.target=z;
                    shell.Ui<TextBox>("Low").Text="1";shell.Ui<TextBox>("High").Text="1";
                    shell.Ui<CheckBox>("Quick").IsChecked=false;
                    var mainHandle=new System.Windows.Interop.WindowInteropHelper(win).Handle;
                    Native.PostMessage(mainHandle,0x312,new IntPtr(1200),IntPtr.Zero);
                    target.Activate();Pump(1880);
                    Assert(target.Count==3,"Real timer produces one wheel event in the test window");
                    Native.PostMessage(mainHandle,0x312,new IntPtr(1200),IntPtr.Zero);Pump(1230);
                    Assert(target.Count==3,"Pause stops the timer");
                    Native.PostMessage(mainHandle,0x312,new IntPtr(1202),IntPtr.Zero);Pump(110);
                    Assert(shell.Ui<TextBlock>("Status").Text.StartsWith("Stopped"),"Stop hotkey handler");
                    target.Close();Pump(60);
                    Assert(z.Check(false)!=null,"Closed window is rejected");
                }
                win.Close();app.Shutdown();
                Console.WriteLine("All checks passed.");
                return 0;
            }catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
        }
    }
}


