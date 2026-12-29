using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Scrollbox {
    internal static class Art {
        public static readonly Color Teal=Color.FromArgb(65,240,195);
        public static readonly Color Ink=Color.FromArgb(15,25,32);
        public static void Corners(Graphics g,Rectangle r,Color color,int len, float width) {
            using(var pen=new Pen(color,width)){
                pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                foreach(int sx in new[]{1,-1})foreach(int sy in new[]{1,-1}){
                    int x=sx==1?r.Left:r.Right, y=sy==1?r.Top:r.Bottom;
                    g.DrawLines(pen,new[]{new Point(x+len*sx,y),new Point(x,y),new Point(x,y+len*sy)});
                }
            }
        }
    }

    internal class Picker : Form {
        Point origin;
        bool dragging;
        public Rectangle Area;
        readonly Label hint=new Label();
        readonly Rectangle desktop;
        public Picker(){
            StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;
            desktop=SystemInformation.VirtualScreen;
            Bounds=desktop;
            TopMost=true; ShowInTaskbar=false; Cursor=Cursors.Cross; KeyPreview=true;
            BackColor=Color.FromArgb(8,16,22);
            Opacity=0.58; DoubleBuffered=true;
            hint.AutoSize=true;
            hint.Text="  Drag to select the scroll area      •      Esc to cancel  ";
            hint.Font=new Font("Segoe UI",13,FontStyle.Bold);
            hint.ForeColor=Art.Ink; hint.BackColor=Art.Teal;
            hint.Padding=new Padding(12,10,12,10); hint.Enabled=true;
            Controls.Add(hint);
            hint.MouseDown+=(s,e)=>BeginDrag(e.Button,Cursor.Position);
            Shown+=(s,e)=>{Bounds=desktop; Activate(); PositionHint();};
        }
        void PositionHint(){
            var monitor=Screen.FromPoint(Cursor.Position).Bounds;
            hint.Location=new Point(monitor.X-desktop.X+(monitor.Width-hint.Width)/2,monitor.Y-desktop.Y+30);
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel; Close();}
            base.OnKeyDown(e);
        }
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(Visible && DialogResult==DialogResult.None) {DialogResult=DialogResult.Cancel;}
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            BeginDrag(e.Button,PointToScreen(e.Location));
        }
        void BeginDrag(MouseButtons button,Point at) {
            if(button==MouseButtons.Right){DialogResult=DialogResult.Cancel;Close();return;}
            if(button!=MouseButtons.Left) return;
            origin=at; dragging=true; Capture=true;
            hint.Visible=false;
            UpdateDrag(at);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(dragging) UpdateDrag(PointToScreen(e.Location));
            else PositionHint();
        }
        void UpdateDrag(Point p){
            Area=Rectangle.FromLTRB(Math.Min(origin.X,p.X),Math.Min(origin.Y,p.Y),Math.Max(origin.X,p.X),Math.Max(origin.Y,p.Y));
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(!dragging || e.Button!=MouseButtons.Left) return;
            UpdateDrag(PointToScreen(e.Location)); dragging=false; Capture=false;
            if(Area.Width<50 || Area.Height<50){
                hint.Text="  Choose at least 50 × 50 pixels      •      Esc to cancel  ";
                hint.Visible=true;Area=Rectangle.Empty; PositionHint();Invalidate();return;
            }
            DialogResult=DialogResult.OK; Close();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            if(!dragging || Area.Width<2 || Area.Height<2)return;
            var r=RectangleToClient(Area);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var tint=new SolidBrush(Color.FromArgb(38,145,129))) g.FillRectangle(tint,r);
            using(var border=new Pen(Art.Teal,2))g.DrawRectangle(border,r);
            Art.Corners(g,r,Color.White,Math.Min(19,Math.Min(r.Width,r.Height)/3),4);
            var c=Zone.Middle(r);
            using(var cross=new Pen(Color.White,2)){
                g.DrawLine(cross,c.X-10,c.Y,c.X+10,c.Y);
                g.DrawLine(cross,c.X,c.Y-10,c.X,c.Y+10);
            }
            string text=Area.Width+" × "+Area.Height;
            using(var f=new Font("Segoe UI",11,FontStyle.Bold)){
                var size=TextRenderer.MeasureText(text,f);
                int x=Math.Max(0,Math.Min(Width-size.Width-20,c.X-size.Width/2-10));
                int y=r.Top>size.Height+24?r.Top-size.Height-19:Math.Min(Height-size.Height-14,r.Bottom+7);
                using(var brush=new SolidBrush(Art.Teal)) g.FillRectangle(brush,x,y,size.Width+20,size.Height+12);
                TextRenderer.DrawText(g,text,f,new Point(x+10,y+6),Art.Ink);
            }
        }
    }

    // WS_EX_LAYERED + WS_EX_TRANSPARENT lets clicks pass through the entire outline.
    internal sealed class Frame : Form {
        readonly Rectangle box;
        string label="";
        Color color=Art.Teal;
        readonly int pad=5;
        public Frame(Rectangle area) {
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual; FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;DoubleBuffered=true;
            BackColor=Color.Magenta;TransparencyKey=BackColor;
            box=area; var b=box; b.Inflate(pad,pad); Bounds=b;
        }
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
        public void ShowPassive(){
            // Never let a new form take keyboard focus from the target.
            var b=box; b.Inflate(pad,pad);
            SetWindowPos(Handle,new IntPtr(-1),b.X,b.Y,b.Width,b.Height,0x0010|0x0040);
            Invalidate();Update();
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get{var p=base.CreateParams;p.ExStyle|=0x80000|0x20|0x80|0x08000000;return p;}
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84) {m.Result=new IntPtr(-1);return;}
            base.WndProc(ref m);
        }
        public void UpdateBadge(string text,bool waiting) {
            Color next=waiting?Color.FromArgb(255,203,114):Art.Teal;
            if(text==label && next==color) return;
            color=next;label=text;Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;
            var r=new Rectangle(pad-1,pad-1,box.Width+1,box.Height+1);
            using(var thin=new Pen(color,1))g.DrawRectangle(thin,r);
            Art.Corners(g,r,color,Math.Min(Math.Min(box.Width,box.Height)/3,23),3);
            if(label.Length==0 || box.Width<102 || box.Height<88)return;
            using(var f=new Font("Segoe UI",10,FontStyle.Bold)){
                var sz=TextRenderer.MeasureText(label,f);
                int width=Math.Min(box.Width-12,sz.Width+26);
                var badge=new Rectangle(pad+6,pad+6,width,sz.Height+9);
                using(var ink=new SolidBrush(Art.Ink))g.FillRectangle(ink,badge);
                using(var dot=new SolidBrush(color))g.FillEllipse(dot,badge.X+8,badge.Y+badge.Height/2-3,6,6);
                badge.X+=17;badge.Width-=19;
                TextRenderer.DrawText(g,label,f,badge,Color.White,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
        }
    }
}
