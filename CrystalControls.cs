using System.ComponentModel;
using System.Drawing.Drawing2D;
namespace Vexor;

internal static class Crystal
{
    internal static readonly Color Background=Color.FromArgb(12,12,12), Surface=Color.FromArgb(24,24,24),
        Text=Color.FromArgb(240,240,240), Muted=Color.FromArgb(151,151,151),
        Line=Color.FromArgb(48,48,48), Hover=Color.FromArgb(36,36,36);
    internal static Color ParentColor(Control c)
    {
        for(Control? p=c.Parent;p!=null;p=p.Parent)if(p.BackColor.A==255)return p.BackColor;
        return Background;
    }
    internal static GraphicsPath Shape(RectangleF r,float radius)
    {
        var p=new GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
        if(d<=1){p.AddRectangle(r);return p;}
        p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
}
internal class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
    }
}
internal sealed class BufferedTable : TableLayoutPanel
{
    public BufferedTable()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
    }
}
internal sealed class BufferedLabel : Label
{
    public BufferedLabel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);
    }
}
internal class GlassButton : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph {get;set;}="";
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Primary {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Quiet {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Chevron {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool LeftAligned {get;set;}
    bool hovering,pressed;
    public GlassButton()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
        BackColor=Crystal.Surface;ForeColor=Crystal.Text;Cursor=Cursors.Hand;
        Font=new Font("Segoe UI",10);
    }
    protected override void OnMouseEnter(EventArgs e){hovering=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hovering=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)pressed=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Width<3||Height<3)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var background=new SolidBrush(Crystal.ParentColor(this)))g.FillRectangle(background,e.ClipRectangle);
        var rect=new RectangleF(0.75f,0.75f,Width-1.5f,Height-1.5f);
        using var shape=Crystal.Shape(rect,10);
        var fill=!Enabled?Color.FromArgb(23,23,23):Primary?(pressed?Color.FromArgb(194,194,194):hovering?Color.White:Color.FromArgb(232,232,232)):Selected?Color.FromArgb(41,41,41):pressed?Color.FromArgb(47,47,47):hovering?Crystal.Hover:Quiet?Crystal.ParentColor(this):Color.FromArgb(28,28,28);
        var top=Primary||Quiet&&!Selected&&!hovering?fill:Color.FromArgb(Math.Min(fill.R+5,255),Math.Min(fill.G+5,255),Math.Min(fill.B+5,255));
        using(var brush=new LinearGradientBrush(rect,top,fill,90f))g.FillPath(brush,shape);
        if(!Quiet||Selected||hovering||Focused){using var edge=new Pen(Focused?Color.FromArgb(104,104,104):Primary?Color.FromArgb(210,210,210):Crystal.Line);g.DrawPath(edge,shape);}
        if(Selected){using var marker=new SolidBrush(Color.FromArgb(215,215,215));g.FillRectangle(marker,1,Height/2-9,2,18);}
        var ink=!Enabled?Color.FromArgb(102,102,102):Primary?Crystal.Background:Crystal.Text;
        int x=LeftAligned?13:4;
        if(Glyph.Length>0)
        {
            using var glyphFont=new Font("Segoe MDL2 Assets",12);
            var iconRect=new Rectangle(LeftAligned?12:0,0,LeftAligned?23:Width,Height);
            TextRenderer.DrawText(g,Glyph,glyphFont,iconRect,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            x=43;
        }
        if(Text.Length>0)TextRenderer.DrawText(g,Text,Font,new Rectangle(x,0,Math.Max(1,Width-x-(Chevron?28:8)),Height),ink,
            TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(LeftAligned?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
        if(Chevron){using var p=new Pen(ink,1.5f){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawLines(p,new PointF[]{new(Width-20,Height/2f-2),new(Width-15,Height/2f+3),new(Width-10,Height/2f-2)});}
    }
}
internal sealed class GlassSelect : GlassButton
{
    readonly List<string> choices=new();int index=-1;
    public event EventHandler? SelectedIndexChanged;
    public GlassSelect(){Chevron=true;LeftAligned=true;AccessibleRole=AccessibleRole.ComboBox;}
    public void SetChoices(IEnumerable<string> values){choices.Clear();choices.AddRange(values);SelectedIndex=choices.Count>0?0:-1;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex {get=>index;set{if(value< -1||value>=choices.Count)throw new ArgumentOutOfRangeException(nameof(value));if(index==value)return;index=value;Text=index>=0?choices[index]:"";SelectedIndexChanged?.Invoke(this,EventArgs.Empty);Invalidate();}}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem {get=>index>=0?choices[index]:null;set=>SelectedIndex=value is string s?choices.IndexOf(s):-1;}
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if(choices.Count==0)return;
        var menu=new ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=false,BackColor=Crystal.Surface,ForeColor=Crystal.Text,Renderer=new CrystalMenuRenderer(),AutoSize=false,Size=new Size(Math.Max(Width,150),choices.Count*36+8),Padding=new Padding(4)};
        for(int i=0;i<choices.Count;i++){int selected=i;var item=new ToolStripMenuItem((i==index?"✓   ":"     ")+choices[i]){AutoSize=false,Size=new Size(menu.Width-8,36),ForeColor=Crystal.Text,BackColor=Crystal.Surface};item.Click+=(_,_)=>SelectedIndex=selected;menu.Items.Add(item);}
        menu.Closed+=(_,_)=>menu.Dispose();menu.Show(this,new Point(0,Height+3));
    }
    protected override bool IsInputKey(Keys keyData)=>(keyData&Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End||base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(choices.Count>0&&!e.Alt){switch(e.KeyCode){case Keys.Up:SelectedIndex=Math.Max(0,index-1);e.Handled=true;break;case Keys.Down:SelectedIndex=Math.Min(choices.Count-1,index+1);e.Handled=true;break;case Keys.Home:SelectedIndex=0;e.Handled=true;break;case Keys.End:SelectedIndex=choices.Count-1;e.Handled=true;break;}}
        if(e.Alt&&e.KeyCode==Keys.Down){OnClick(EventArgs.Empty);e.Handled=true;}base.OnKeyDown(e);
    }
}
internal sealed class CrystalMenuRenderer:ToolStripProfessionalRenderer
{
    public CrystalMenuRenderer():base(new ProfessionalColorTable()){RoundedEdges=false;}
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Crystal.Surface);}
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using var p=new Pen(Crystal.Line);e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){using var b=new SolidBrush(e.Item.Selected?Crystal.Hover:Crystal.Surface);e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));}
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=Crystal.Text;base.OnRenderItemText(e);}
}
internal sealed class GlassSurface:BufferedPanel
{
    public GlassSurface(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Crystal.Surface;}
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if(Width<3||Height<3){base.OnPaintBackground(e);return;}
        using(var background=new SolidBrush(Crystal.ParentColor(this)))e.Graphics.FillRectangle(background,e.ClipRectangle);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        var r=new RectangleF(.7f,.7f,Width-1.4f,Height-1.4f);using var p=Crystal.Shape(r,15);
        using var b=new LinearGradientBrush(r,Color.FromArgb(32,32,32),Color.FromArgb(21,21,21),90f);e.Graphics.FillPath(b,p);
        using var line=new Pen(Crystal.Line);e.Graphics.DrawPath(line,p);
    }
}
internal sealed class GlassScroll : Control
{
    int maximum,position,page=1,dragOffset=-1;
    public event Action<int>? Moved;
    public GlassScroll(){Width=14;TabStop=false;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);BackColor=Crystal.Surface;}
    public void Sync(int value,int max,int visible){max=Math.Max(0,max);visible=Math.Max(1,visible);value=Math.Clamp(value,0,max);if(maximum==max&&page==visible&&position==value)return;maximum=max;page=visible;position=value;Invalidate();}
    Rectangle Thumb(){int h=Math.Clamp((int)(Height*(double)page/(maximum+page)),Math.Min(22,Height),Height);return new Rectangle(4,maximum==0?0:(int)((Height-h)*(double)position/maximum),Math.Max(1,Width-8),h);}
    protected override void OnPaint(PaintEventArgs e){using(var background=new SolidBrush(BackColor))e.Graphics.FillRectangle(background,e.ClipRectangle);if(maximum==0||Height<1)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var p=Crystal.Shape(Thumb(),3);using var b=new SolidBrush(Color.FromArgb(dragOffset>=0?135:82,dragOffset>=0?135:82,dragOffset>=0?135:82));e.Graphics.FillPath(b,p);}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||maximum==0)return;var thumb=Thumb();dragOffset=thumb.Contains(e.Location)?e.Y-thumb.Y:thumb.Height/2;Capture=true;MoveThumb(e.Y);}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragOffset>=0)MoveThumb(e.Y);}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragOffset=-1;Capture=false;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){dragOffset=-1;Invalidate();}}
    void MoveThumb(int y){int span=Height-Thumb().Height;if(span<=0)return;int v=Math.Clamp((int)Math.Round((y-dragOffset)*(double)maximum/span),0,maximum);position=v;Moved?.Invoke(v);Invalidate();}
}
