using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class App : Cristal
{
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfo")] static extern bool Leer(int a, int b, ref int v, int f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfo")] static extern bool Poner(int a, int b, IntPtr v, int f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfo")] static extern bool Raton(int a, int b, int[] v, int f);

    // multiplicador real de cada uno de los 20 niveles de Windows
    static readonly double[] MULT = { .03125, .0625, .125, .25, .375, .5, .625, .75, .875, 1, 1.25, 1.5, 1.75, 2, 2.25, 2.5, 2.75, 3, 3.25, 3.5 };

    int nivel = 10, nivelInicial = 10, baseDpi = 800;
    int[] ratonInicial = new int[3];
    bool precision, moviendo;
    Boton bPrec, campo;
    string aviso = "Escribe el DPI que quieres y pulsa USAR.";
    float suave;                                     // posición animada del deslizador
    System.Windows.Forms.Timer guardar = new System.Windows.Forms.Timer();

    App()
    {
        Montar("SensiDPI", 420, 564);
        Actualizador.Buscar("matex4082-cpu/SensiDPI", "SensiDPI_Portable.exe", "1.3", delegate(string s) { noticia = s; });
        Leer(0x70, 0, ref nivel, 0);            // velocidad actual
        Raton(0x3, 0, ratonInicial, 0);         // precisión del puntero
        nivelInicial = nivel;
        suave = nivel;
        guardar.Interval = 400;
        guardar.Tick += delegate
        {
            if (moviendo) return;
            guardar.Stop();
            int n = nivel;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate { Poner(0x71, 0, (IntPtr)n, 3); });
        };
        FormClosed += delegate { Poner(0x71, 0, (IntPtr)nivel, 1); };
        precision = ratonInicial[2] != 0;

        Nuevo(30, 270, 110, 42, "–").Click = delegate { Aplicar(nivel - 1); };
        Nuevo(280, 270, 110, 42, "+").Click = delegate { Aplicar(nivel + 1); };
        Nuevo(155, 270, 110, 42, "Normal").Click = delegate { Aplicar(10); };

        int[] bases = { 800, 1000, 1200 };
        for (int i = 0; i < 3; i++)
        {
            int d = bases[i];
            Boton b = Nuevo(30 + i * 125, 346, 110, 36, d + " DPI");
            b.Elegido = d == baseDpi;
            b.Click = delegate
            {
                baseDpi = d;
                foreach (Boton o in botones) if (o.Texto.EndsWith(" DPI")) o.Elegido = o == b;
            };
        }

        bPrec = Nuevo(30, 394, 360, 40, "");
        bPrec.Click = delegate { precision = !precision; PonerPrecision(precision ? new int[] { 6, 10, 1 } : new int[] { 0, 0, 0 }); Rotular(); };
        Rotular();

        campo = Nuevo(30, 444, 240, 40, "DPI custom");
        campo.Click = delegate { campo.Elegido = true; campo.Texto = ""; };
        Nuevo(280, 444, 110, 40, "USAR").Click = Personalizado;

        Boton r = Nuevo(60, 510, 300, 40, "RESTAURAR");
        r.Principal = true;
        r.Click = delegate
        {
            Aplicar(nivelInicial);
            precision = ratonInicial[2] != 0;
            PonerPrecision(ratonInicial);
            Rotular();
        };
    }

    // Windows solo tiene 20 niveles: se elige el más cercano al DPI pedido
    void Personalizado()
    {
        int quiero;
        if (!int.TryParse(campo.Texto, out quiero) || quiero < 1) { aviso = "Escribe un número primero."; return; }
        int mejor = 1;
        for (int n = 2; n <= 20; n++)
            if (Math.Abs(baseDpi * MULT[n - 1] - quiero) < Math.Abs(baseDpi * MULT[mejor - 1] - quiero)) mejor = n;
        Aplicar(mejor);
        campo.Elegido = false;
        aviso = "Pediste " + quiero + ". Lo más cercano: " + Math.Round(baseDpi * MULT[mejor - 1]) + " DPI.";
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (!campo.Elegido) return;
        if (e.KeyChar == (char)13) { Personalizado(); return; }
        if (char.IsDigit(e.KeyChar) && campo.Texto.Length < 5) campo.Texto += e.KeyChar;
        else if (e.KeyChar == (char)8 && campo.Texto.Length > 0) campo.Texto = campo.Texto.Substring(0, campo.Texto.Length - 1);
    }

    void Rotular()
    {
        bPrec.Texto = "Aceleración del mouse: " + (precision ? "SÍ" : "NO");
        bPrec.Elegido = precision;
    }

    void PonerPrecision(int[] v) { Raton(0x4, 0, v, 3); }

    void Aplicar(int n)
    {
        n = Math.Max(1, Math.Min(20, n));
        if (n == nivel) return;
        nivel = n;
        Poner(0x71, 0, (IntPtr)n, 0);           // aplica al instante, sin guardar
        guardar.Stop();
        guardar.Start();                        // guarda cuando dejas de moverlo
    }

    void Deslizar(MouseEventArgs e) { Aplicar(1 + (int)Math.Round((e.X / k - 40) / 340 * 19)); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        float y = e.Y / k;
        if (e.Button == MouseButtons.Left && y > 225 && y < 260) { moviendo = true; Deslizar(e); }
        else base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (moviendo) Deslizar(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { moviendo = false; base.OnMouseUp(e); }

    protected override void Dibujar(Graphics g, float w, float h)
    {
        Texto(g, "SensiDPI", 30, true, new RectangleF(0, 44, w, 42), 255);
        Vidrio(g, new RectangleF(30, 96, w - 60, 120), 22, 20);
        suave += (nivel - suave) * 0.18f;
        int i = Math.Max(0, Math.Min(18, (int)suave - 1));
        double mult = MULT[i] + (MULT[i + 1] - MULT[i]) * (suave - 1 - i);
        Texto(g, "≈ " + Math.Round(baseDpi * mult), 52, true, new RectangleF(0, 104, w, 70), 255);
        Texto(g, "DPI equivalente  ·  nivel " + nivel + " de 20", 13, false, new RectangleF(0, 178, w, 22), 190);
        float x = 40 + 340 * (suave - 1) / 19f;
        Vidrio(g, new RectangleF(40, 238, 340, 10), 5, 30);
        Vidrio(g, new RectangleF(40, 238, Math.Max(10, x - 40), 10), 5, 180);
        Vidrio(g, new RectangleF(x - 13, 230, 26, 26), 13, 190);
        Texto(g, "¿Cuánto DPI tiene tu mouse? Si no sabes, deja 800.", 11, false, new RectangleF(0, 320, w, 22), 180);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Texto(e.Graphics, aviso, 11, false, new RectangleF(0, 486, 420, 20), 180);
    }

    [STAThread]
    static void Main()
    {
        Preparar();
        Application.Run(new App());
    }
}
