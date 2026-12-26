using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

class Instalador : Cristal
{
    const string CLAVE = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SensiDPI";
    static string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SensiDPI");
    bool quitar, listo;
    float barra, meta;
    string estado;
    Boton principal;

    static string Acceso(Environment.SpecialFolder f)
    {
        return Path.Combine(Environment.GetFolderPath(f), "SensiDPI.lnk");
    }

    Instalador(bool desinstalar)
    {
        quitar = desinstalar;
        estado = quitar ? "Se quitará SensiDPI de tu PC." : "Se instalará solo para tu usuario.";
        Montar("SensiDPI", 420, 360);
        principal = Nuevo(60, 270, 300, 54, quitar ? "DESINSTALAR" : "INSTALAR");
        principal.Principal = true;
        principal.Click = Accion;
    }

    void Accion()
    {
        if (listo)
        {
            if (!quitar) Process.Start(Path.Combine(carpeta, "SensiDPI.exe"));
            Close();
            return;
        }
        try
        {
            if (quitar) Quitar(); else Instalar();
            listo = true;
            meta = 1;
            estado = quitar ? "Desinstalado." : "¡Instalado!";
            principal.Texto = quitar ? "CERRAR" : "ABRIR";
        }
        catch (Exception ex) { estado = "Cierra SensiDPI e inténtalo otra vez. " + ex.Message; }
    }

    void Instalar()
    {
        Directory.CreateDirectory(carpeta);
        string exe = Path.Combine(carpeta, "SensiDPI.exe");
        using (Stream origen = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
        using (FileStream destino = File.Create(exe)) origen.CopyTo(destino);
        string un = Path.Combine(carpeta, "Desinstalar.exe");
        File.Copy(Application.ExecutablePath, un, true);

        Type tipo = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(tipo);
        foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs })
        {
            object lnk = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { Acceso(f) });
            lnk.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { exe });
            lnk.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
        }
        using (RegistryKey r = Registry.CurrentUser.CreateSubKey(CLAVE))
        {
            r.SetValue("DisplayName", "SensiDPI");
            r.SetValue("DisplayIcon", exe);
            r.SetValue("UninstallString", "\"" + un + "\" /quitar");
        }
    }

    void Quitar()
    {
        File.Delete(Path.Combine(carpeta, "SensiDPI.exe"));
        File.Delete(Path.Combine(carpeta, "SensiDPI.exe.old"));
        File.Delete(Acceso(Environment.SpecialFolder.DesktopDirectory));
        File.Delete(Acceso(Environment.SpecialFolder.Programs));
        Registry.CurrentUser.DeleteSubKey(CLAVE, false);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (!quitar || !listo) return;
        // el desinstalador se borra a sí mismo al cerrarse
        ProcessStartInfo p = new ProcessStartInfo("cmd.exe",
            "/c ping 127.0.0.1 -n 3 >nul & del \"" + Path.Combine(carpeta, "Desinstalar.exe") + "\" & rmdir \"" + carpeta + "\"");
        p.CreateNoWindow = true;
        p.UseShellExecute = false;
        p.WorkingDirectory = Path.GetTempPath();
        Process.Start(p);
    }

    protected override void Dibujar(Graphics g, float w, float h)
    {
        float flota = (float)Math.Sin(t * 2) * 4;
        Vidrio(g, new RectangleF(w / 2 - 45, 55 + flota, 90, 90), 24, 40);
        if (Icon != null) g.DrawIcon(Icon, new Rectangle((int)w / 2 - 32, (int)(68 + flota), 64, 64));
        Texto(g, "SensiDPI", 28, true, new RectangleF(0, 156, w, 40), 255);
        Texto(g, estado, 12, false, new RectangleF(30, 196, w - 60, 36), 200);
        barra += (meta - barra) * 0.08f;
        Vidrio(g, new RectangleF(60, 242, 300, 10), 5, 30);
        if (barra > 0.04f) Vidrio(g, new RectangleF(60, 242, 300 * barra, 10), 5, 200);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Preparar();
        Application.Run(new Instalador(args.Length > 0 && args[0] == "/quitar"));
    }
}
