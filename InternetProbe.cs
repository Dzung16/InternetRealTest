// InternetProbe.cs - test xem script trong game có truy cập internet được không (SHVDN3)
// Tự chạy 1 lần sau ~10 giây khi vào game. Chạy lại bằng nút Phone (phím mũi tên lên / D-pad lên).
using System;
using System.IO;
using System.Net;
using System.Threading;
using GTA;
using GTA.Native;

public class InternetProbe : Script
{
    string result = null;
    bool busy = false;
    bool autoDone = false;
    int autoRunAt;

    public InternetProbe()
    {
        autoRunAt = Environment.TickCount + 10000;
        Tick += OnTick;
    }

    void Start()
    {
        if (busy) return;
        busy = true;
        GTA.UI.Screen.ShowSubtitle("Dang thu ket noi internet...", 3000);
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
        if (!autoDone && Environment.TickCount - autoRunAt >= 0)
        {
            autoDone = true;
            Start();
        }
        // 27 = INPUT_PHONE
        if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 27)) Start();

        if (result != null)
        {
            GTA.UI.Screen.ShowSubtitle(result, 10000);
            result = null;
        }
    }
}
