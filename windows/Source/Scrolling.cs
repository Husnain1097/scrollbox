using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Xml.Serialization;
using Forms = System.Windows.Forms;

namespace Scrollbox {
    public sealed class Options {
        public int Min = 30, Max = 45, Ticks = 1, QuickChance = 12;
        public bool Up, UsePointer, Quick = true, Outline = true, Clock = true;
        static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Scrollbox"); } }
        static string FileName { get { return Path.Combine(Folder,"Settings.xml"); } }
        public static Options Load() {
            try {
                using(var file=File.OpenRead(FileName)){
                    var xml=new XmlSerializer(typeof(Options));
                    var o=(Options)xml.Deserialize(file);
                    if(o.Valid) return o;
                }
            } catch (Exception) { }
            return new Options();
        }
        public bool Valid { get {return Min>=1 && Min<=Max && Max<=3600 && Ticks>=1 && Ticks<=8 && QuickChance>=1 && QuickChance<=50;} }
        public bool Save() {
            try{
                if(!Valid) return false;
                Directory.CreateDirectory(Folder);
                using(var file=File.Create(FileName)) new XmlSerializer(typeof(Options)).Serialize(file,this);
                return true;
            } catch (Exception) {return false;}
        }
    }

    internal class Cadence {
        readonly Random random;
        public double Remaining {get;private set;}
        public bool Quick {get;private set;}
        public Cadence(Random source){random=source;}
        public void Reset(){Quick=false; Remaining=0;}
        public void Schedule(Options opt, bool first) {
            // Quick skips never occur back to back or before the first normal interval.
            Quick=opt.Quick && !first && !Quick && random.Next(100)<opt.QuickChance;
            double min=Quick?2:opt.Min, max=Quick?5:opt.Max;
            Remaining=min+(max-min)*random.NextDouble();
        }
        public bool Advance(double dt){
            // Ignore suspension or a stalled event loop. Never deliver catch-up scrolls.
            if(dt<=0 || dt>0.75) return false;
            Remaining=Math.Max(0,Remaining-dt);
            return Remaining<=0;
        }
    }

    internal static class Native {
        [StructLayout(LayoutKind.Sequential)] internal struct Rect {
            public int L,T,R,B;
            public Rectangle ToRect(){return Rectangle.FromLTRB(L,T,R,B);}
        }
        [StructLayout(LayoutKind.Sequential)] internal struct MouseInput {
            public int dx,dy,mouseData,flags,time;
            public UIntPtr extra;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Input {
            public uint type;
            public MouseInput mouse;
        }
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        internal static IntPtr Foreground() {
            IntPtr current=GetForegroundWindow();
#if LOCAL_TEST
            // Some noninteractive test desktops do not designate any foreground window.
            // Only the test build can use a window on the test's own UI thread instead.
            if(current==IntPtr.Zero) return Check.GetActiveWindow();
#endif
            return current;
        }
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out Rect r);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,int flag);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool PostMessage(IntPtr h,uint message,IntPtr wParam,IntPtr lParam);
        [DllImport("user32.dll",SetLastError=true)] internal static extern uint SendInput(uint count,Input[] items,int size);
        internal static IntPtr Root(IntPtr hwnd){return GetAncestor(hwnd,2);}
        internal static bool Held(){
            // Avoid Ctrl+wheel zoom, Shift+wheel horizontal scroll, or scrolling during drags.
            return GetAsyncKeyState(0x11)<0 || GetAsyncKeyState(0x10)<0 || GetAsyncKeyState(0x12)<0 ||
              GetAsyncKeyState(0x5b)<0 || GetAsyncKeyState(0x5c)<0 || GetAsyncKeyState(1)<0 ||
              GetAsyncKeyState(2)<0 || GetAsyncKeyState(4)<0;
        }
    }

    internal sealed class Zone {
        public readonly Rectangle Box;
        public readonly Point Center;
        public readonly IntPtr Window;
        readonly Rectangle original;
        readonly uint pid;
        Zone(Rectangle b,IntPtr w,uint process, Rectangle bounds){
            Box=b; Center=Middle(b); Window=w; pid=process; original=bounds;
        }
        public static Point Middle(Rectangle r) { return new Point(r.X+r.Width/2,r.Y+r.Height/2); }
        public static Zone Pick(Rectangle b, bool allowOwnWindow=false) {
            if (b.Width<50 || b.Height<50) return null;
            var p=Middle(b);
            var win=Native.Root(Native.WindowFromPoint(p));
            if(win==IntPtr.Zero || win==Native.GetDesktopWindow() || win==Native.GetShellWindow()) return null;
            uint id;
            Native.Rect r;
            if(Native.GetWindowThreadProcessId(win,out id)==0 || (!allowOwnWindow && id==Process.GetCurrentProcess().Id)
                || !Native.GetWindowRect(win,out r) || !r.ToRect().Contains(p)) return null;
            return new Zone(b,win,id,r.ToRect());
        }
        public string Check(bool pointer,out Point p,out IntPtr receiver) {
            p=Center;
            receiver=IntPtr.Zero;
            uint now;
            if(!Native.IsWindow(Window) || Native.GetWindowThreadProcessId(Window,out now)==0 || now!=pid)
                return "Window closed. Draw a new area.";
            if(Native.IsIconic(Window) || Native.Root(Native.Foreground())!=Window)
                return "Focus the selected window";
            Native.Rect bounds;
            if(!Native.GetWindowRect(Window,out bounds) || original!=bounds.ToRect())
                return "Window moved. Redraw the area.";
            if(pointer && (!Native.GetCursorPos(out p) || !Box.Contains(p))) return "Move the pointer inside the area";
            if(!Box.Contains(p)) return "Outside the selected area";
            receiver=Native.WindowFromPoint(p);
            if(receiver==IntPtr.Zero || Native.Root(receiver)!=Window) return "Scroll point covered";
            if(Native.Held()) return "Release mouse buttons and modifiers";
            return null;
        }
        public string Check(bool pointer) {
            Point p; IntPtr w; return Check(pointer,out p,out w);
        }
        public string Wheel(Options o){
            Point p; IntPtr dest;
            string error=Check(o.UsePointer,out p,out dest);
            if(error!=null) return error;
            int delta=(o.Up?120:-120)*o.Ticks;
            if(o.UsePointer){
                // Compatibility mode: normal wheel input at the unmoved pointer.
                Point latest;
                if(!Native.GetCursorPos(out latest) || latest!=p || Native.GetForegroundWindow()!=Window)
                    return "Keep the pointer inside the area";
                var input=new Native.Input {mouse=new Native.MouseInput{mouseData=delta,flags=0x0800}};
                if(Native.SendInput(1,new[]{input},Marshal.SizeOf(typeof(Native.Input)))==1) return null;
            }else{
                if(p.X<short.MinValue || p.X>short.MaxValue || p.Y<short.MinValue || p.Y>short.MaxValue)
                    return "Use pointer mode on this display";
                int coords=unchecked((p.Y<<16)|(p.X & 65535));
                if(Native.PostMessage(dest,0x020A,new IntPtr(unchecked(delta<<16)),new IntPtr(coords))) return null;
            }
            return "Windows blocked the scroll";
        }
    }
}
