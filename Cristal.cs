using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Boton
{
    public RectangleF R;
    public string Texto, Sub = null;
    public bool Elegido = false, Principal, Lista = false;
    public float Brillo;          // animación al pasar el ratón
    public Action Click;
}

// Ventana "liquid glass" que comparten el programa y el instalador
class Cristal : Form
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, int w, int l);

    protected List<Boton> botones = new List<Boton>();
    protected float k = 1, t;
    Timer anim = new Timer();
    Point raton;
    protected string noticia = "";
    Bitmap fondo;                        // fondo pequeño: se dibuja mucho más rápido
    protected RectangleF vista;          // zona que se desliza
    protected float desliz, destino, maximo;
    float inicioY, inicioDestino;
    bool pulsado, arrastrando;

    RectangleF Zona(Boton b)
    {
        RectangleF r = b.R;
        if (b.Lista) r.Y -= desliz;
        return r;
    }

    bool Encima(Boton b, PointF p)
    {
        return Zona(b).Contains(p) && (!b.Lista || vista.Contains(p));
    }

    void Mover(float y) { destino = Math.Max(0, Math.Min(maximo, y)); }

    public static void Preparar()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
    }

    protected void Montar(string titulo, int ancho, int alto)
    {
        Text = titulo;
        using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size((int)(ancho * k), (int)(alto * k));
        using (GraphicsPath p = Redondo(new RectangleF(0, 0, Width, Height), 28 * k)) Region = new Region(p);
        DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        Nuevo(ancho - 76, 14, 28, 28, "–").Click = delegate { WindowState = FormWindowState.Minimized; };
        Nuevo(ancho - 42, 14, 28, 28, "×").Click = delegate { Close(); };

        Opacity = 0;
        anim.Interval = 15;
        anim.Tick += delegate
        {
            if (WindowState == FormWindowState.Minimized) return;
            t += 0.016f;
            if (Opacity < 1) Opacity += 0.08;
            desliz += (destino - desliz) * 0.3f;
            foreach (Boton b in botones)
                b.Brillo += ((Encima(b, raton) ? 1f : 0f) - b.Brillo) * 0.25f;
            Invalidate();
        };
        anim.Start();
    }

    protected Boton Nuevo(float x, float y, float w, float h, string texto)
    {
        Boton b = new Boton();
        b.R = new RectangleF(x, y, w, h);
        b.Texto = texto;
        botones.Add(b);
        return b;
    }

    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.Style |= 0x20000; return c; }
    }

    protected static GraphicsPath Redondo(RectangleF r, float radio)
    {
        float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected void Vidrio(Graphics g, RectangleF r, float radio, int alfa)
    {
        using (GraphicsPath p = Redondo(r, radio))
        using (LinearGradientBrush f = new LinearGradientBrush(r, Color.FromArgb(alfa + 25, 255, 255, 255), Color.FromArgb(alfa / 2, 255, 255, 255), 70f))
        using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(170, 255, 255, 255), Color.FromArgb(25, 255, 255, 255), 55f))
        using (Pen borde = new Pen(b, 1.3f))
        {
            g.FillPath(f, p);
            g.DrawPath(borde, p);
        }
    }

    protected void Texto(Graphics g, string s, float px, bool negrita, RectangleF r, int alfa)
    {
        using (Font f = new Font("Segoe UI", px, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(Color.FromArgb(alfa, 255, 255, 255)))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = sf.LineAlignment = StringAlignment.Center;
            g.DrawString(s, f, b, r, sf);
        }
    }

    void Burbuja(Graphics g, float x, float y, float radio, Color c)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(x - radio, y - radio, radio * 2, radio * 2);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = c;
                b.SurroundColors = new Color[] { Color.FromArgb(0, c) };
                g.FillPath(b, p);
            }
        }
    }

    protected virtual void Dibujar(Graphics g, float w, float h) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(k, k);
        float w = ClientSize.Width / k, h = ClientSize.Height / k;
        if (fondo == null) fondo = new Bitmap((int)w / 4, (int)h / 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (Graphics f = Graphics.FromImage(fondo))
        {
            f.ScaleTransform(.25f, .25f);
            f.Clear(Color.FromArgb(14, 12, 34));
        Burbuja(f, w * .2f + (float)Math.Sin(t * .7) * 60, h * .22f + (float)Math.Cos(t * .9) * 40, 220, Color.FromArgb(230, 124, 40, 255));
        Burbuja(f, w * .85f + (float)Math.Cos(t * .5) * 50, h * .55f + (float)Math.Sin(t * .8) * 70, 230, Color.FromArgb(220, 20, 170, 235));
        Burbuja(f, w * .3f + (float)Math.Sin(t * .6 + 2) * 90, h * .9f, 200, Color.FromArgb(190, 255, 70, 160));
        }
        g.InterpolationMode = InterpolationMode.Bilinear;
        g.DrawImage(fondo, 0, 0, w, h);
        Vidrio(g, new RectangleF(1, 1, w - 3, h - 3), 27, 8);
        Dibujar(g, w, h);
        Texto(g, noticia, 11, true, new RectangleF(20, 16, w - 110, 24), 230);
        foreach (Boton b in botones)
        {
            RectangleF r = Zona(b);
            g.ResetClip();
            if (b.Lista) g.SetClip(vista);
            r.Inflate(b.Brillo * 2, b.Brillo * 2);
            Vidrio(g, r, b.Principal ? r.Height / 2 : 14, (b.Elegido ? 110 : b.Principal ? 70 : 25) + (int)(b.Brillo * 40));
            if (b.Sub == null) Texto(g, b.Texto, b.Principal ? 17 : 15, true, r, 255);
            else
            {
                Texto(g, b.Texto, 14, true, new RectangleF(r.X, r.Y + 6, r.Width, 22), 255);
                Texto(g, b.Sub, 11, false, new RectangleF(r.X, r.Y + 28, r.Width, 18), 190);
            }
        }
        g.ResetClip();
        if (maximo > 0)
        {
            float alto = vista.Height * vista.Height / (vista.Height + maximo);
            Vidrio(g, new RectangleF(vista.Right + 8, vista.Y + (vista.Height - alto) * desliz / maximo, 5, alto), 3, 150);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        raton = new Point((int)(e.X / k), (int)(e.Y / k));
        if (pulsado)
        {
            if (Math.Abs(e.Y / k - inicioY) > 6) arrastrando = true;
            if (arrastrando) Mover(inicioDestino + inicioY - e.Y / k);
        }
        Cursor = botones.Exists(delegate(Boton b) { return Encima(b, raton); }) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { raton = new Point(-99, -99); }

    protected override void OnMouseWheel(MouseEventArgs e) { Mover(destino - e.Delta / 120f * 66); }

    Boton En(PointF m) { return botones.Find(delegate(Boton x) { return Encima(x, m); }); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        PointF m = new PointF(e.X / k, e.Y / k);
        if (vista.Contains(m)) { pulsado = true; arrastrando = false; inicioY = m.Y; inicioDestino = destino; return; }
        Boton b = En(m);
        if (b != null) { if (b.Click != null) b.Click(); }
        else { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }   // arrastrar
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!pulsado) return;
        pulsado = false;
        if (arrastrando) return;
        Boton b = En(new PointF(e.X / k, e.Y / k));
        if (b != null && b.Click != null) b.Click();
    }
}
