using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Busca la última release en GitHub y reemplaza el programa si es más nueva
static class Actualizador
{
    public static void Buscar(string repo, string archivo, string actual, Action<string> avisar)
    {
        string exe = Application.ExecutablePath;
        try { File.Delete(exe + ".old"); } catch { }
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
                using (WebClient w = new WebClient())
                {
                    w.Headers.Add("User-Agent", "actualizador");
                    string json = w.DownloadString("https://api.github.com/repos/" + repo + "/releases/latest");
                    Match v = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                    if (!v.Success || new Version(v.Groups[1].Value) <= new Version(actual)) return;
                    string medio = "(?:(?!browser_download_url).)*?";
                    Match a = Regex.Match(json, "\"name\"\\s*:\\s*\"" + Regex.Escape(archivo) + "\"" + medio +
                        "\"digest\"\\s*:\\s*\"sha256:([0-9a-f]{64})\"" + medio +
                        "\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+)\"", RegexOptions.Singleline);
                    if (!a.Success) return;
                    w.Headers.Add("User-Agent", "actualizador");
                    byte[] datos = w.DownloadData(a.Groups[2].Value);
                    // solo se instala si la descarga coincide con la huella publicada
                    using (SHA256 s = SHA256.Create())
                        if (BitConverter.ToString(s.ComputeHash(datos)).Replace("-", "").ToLower() != a.Groups[1].Value) return;
                    File.WriteAllBytes(exe + ".new", datos);
                    File.Move(exe, exe + ".old");
                    try { File.Move(exe + ".new", exe); }
                    catch { File.Move(exe + ".old", exe); throw; }
                    avisar("Actualizado a v" + v.Groups[1].Value + ": reinicia");
                }
            }
            catch { }   // sin internet o sin release: se sigue con la versión actual
        });
    }
}
