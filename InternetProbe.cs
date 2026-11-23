// InternetProbe.cs - test xem script trong game có truy cập internet được không (SHVDN3)
// Cách dùng: bỏ vào thư mục scripts, vào game bấm F9, chờ vài giây xem kết quả trên màn hình.
using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using GTA;
using GTA.UI;

public class InternetProbe : Script
{
    string result = null;
    bool busy = false;

    public InternetProbe()
    {
        Tick += OnTick;
        KeyDown += OnKeyDown;
    }

    void OnKeyDown(object s, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.F9 || busy) return;
        busy = true;
        Screen.ShowSubtitle("Dang thu ket noi internet...", 3000);
        ThreadPool.QueueUserWorkItem(delegate { Probe(); });
    }

    void Probe()
    {
        string r = "";
        string[] urls = { "http://example.com", "https://www.google.com/generate_204" };
        foreach (string u in urls)
        {
            string tag = u.StartsWith("https") ? "HTTPS" : "HTTP";
            int t0 = Environment.TickCount;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(u);
                req.Timeout = 8000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                    r += tag + " OK " + (int)resp.StatusCode + " (" + (Environment.TickCount - t0) + "ms)  ";
            }
            catch (Exception ex)
            {
                r += tag + " LOI: " + ex.GetType().Name + " - " + ex.Message + "  ";
            }
        }
        try { File.AppendAllText(Path.Combine("scripts", "InternetProbe.log"), DateTime.Now + " " + r + "\r\n"); } catch { }
        result = r;
        busy = false;
    }

    void OnTick(object s, EventArgs e)
    {
        if (result != null)
        {
            Screen.ShowSubtitle(result, 10000);
            result = null;
        }
    }
}
