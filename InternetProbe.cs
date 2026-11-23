// InternetProbe.cs - test internet + test mo Safari tu trong game (SHVDN3)
// ~10s sau khi vao game: test HTTP/HTTPS. ~25s: bao truoc 5s roi thu mo Safari toi YouTube.
// Chay lai test internet bang nut Phone (mui ten len / D-pad len).
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using GTA;
using GTA.Native;

public class InternetProbe : Script
{
    string result = null;
    string result2 = null;
    bool busy = false;
    bool autoDone = false, safariWarned = false, safariDone = false;
    int autoRunAt, safariAt;

    public InternetProbe()
    {
        autoRunAt = Environment.TickCount + 10000;
        safariAt = Environment.TickCount + 25000;
        Tick += OnTick;
    }

    void Log(string s)
    {
        try { File.AppendAllText(Path.Combine("scripts", "InternetProbe.log"), DateTime.Now + " " + s + "\r\n"); } catch { }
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
        Log(r);
        result = r;
        busy = false;
    }

    void OpenSafari()
    {
        string r;
        try
        {
            Process.Start("https://m.youtube.com");
            r = "SAFARI: lenh mo link KHONG bao loi - xem Safari da bat chua";
        }
        catch (Exception ex)
        {
            r = "SAFARI LOI: " + ex.GetType().Name + " - " + ex.Message;
        }
        Log(r);
        result2 = r;
    }

    void OnTick(object s, EventArgs e)
    {
        int now = Environment.TickCount;
        if (!autoDone && now - autoRunAt >= 0) { autoDone = true; Start(); }
        // 27 = INPUT_PHONE
        if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 27)) Start();

        if (!safariWarned && now - (safariAt - 5000) >= 0)
        {
            safariWarned = true;
            GTA.UI.Screen.ShowSubtitle("Se thu mo Safari sau 5 giay...", 5000);
        }
        if (!safariDone && now - safariAt >= 0)
        {
            safariDone = true;
            ThreadPool.QueueUserWorkItem(delegate { OpenSafari(); });
        }

        if (result != null) { GTA.UI.Screen.ShowSubtitle(result, 10000); result = null; }
        if (result2 != null) { GTA.UI.Screen.ShowSubtitle(result2, 10000); result2 = null; }
    }
}
