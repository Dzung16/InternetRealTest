using System;
using GTA;
using GTA.Native;

// Independent, display-only add-on. Does not change Beta's RP state.
public sealed class GTAVNBetaHUD : Script
{
    private float x = .50f, y = .82f;
    private int nextSample;
    private int speed, body, engine;
    private bool hasVehicle, failed;

    public GTAVNBetaHUD()
    {
        Interval = 0;
        try
        {
            var settings = ScriptSettings.Load("scripts\\GTAVNBetaHUD.ini");
            x = Math.Max(.15f, Math.Min(.85f, settings.GetValue("HUD", "X", .50f)));
            y = Math.Max(.08f, Math.Min(.92f, settings.GetValue("HUD", "Y", .82f)));
        }
        catch { /* Defaults are sufficient. */ }
        Tick += OnTick;
    }
    private static int Percent(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return 0;
        return Math.Max(0, Math.Min(100, (int)Math.Round(v / 10f)));
    }
    private void Sample()
    {
        hasVehicle = false;
        var ped = Game.Player.Character;
        if (ped == null || !ped.Exists()) return;
        int vehicle = Function.Call<int>(Hash.GET_VEHICLE_PED_IS_IN, ped.Handle, false);
        if (vehicle == 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, vehicle)) return;
        if (Function.Call<int>(Hash.GET_PED_IN_VEHICLE_SEAT, vehicle, -1, false) != ped.Handle) return;
        float ms = Function.Call<float>(Hash.GET_ENTITY_SPEED, vehicle);
        if (float.IsNaN(ms) || float.IsInfinity(ms)) return;
        speed = Math.Max(0, Math.Min(999, (int)Math.Round(ms * 3.6f)));
        body = Percent(Function.Call<float>(Hash.GET_VEHICLE_BODY_HEALTH, vehicle));
        engine = Percent(Function.Call<float>(Hash.GET_VEHICLE_ENGINE_HEALTH, vehicle));
        hasVehicle = true;
    }
    private void Rect(float cx, float cy, float w, float h, int r, int g, int b, int a)
    {
        Function.Call(Hash.DRAW_RECT, cx, cy, w, h, r, g, b, a, false);
    }
    private void Text(float cx, float cy, string value, float scale, int r, int g, int b)
    {
        Function.Call(Hash.SET_TEXT_FONT, 0);
        Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
        Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, 255);
        Function.Call(Hash.SET_TEXT_CENTRE, true);
        Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
        Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
        Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, cx, cy, 0);
    }
    private void Bar(float cx, int pct, int r, int g, int b)
    {
        const float w = .082f;
        Rect(cx, y + .021f, w, .007f, 58, 65, 75, 210);
        float fill = w * pct / 100f;
        if (fill > 0) Rect(cx - (w - fill) / 2, y + .021f, fill, .007f, r, g, b, 255);
    }
    private void OnTick(object sender, EventArgs args)
    {
        if (failed) return;
        try
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || !Function.Call<bool>(Hash.IS_SCREEN_FADED_IN))
            {
                hasVehicle = false;
                nextSample = 0;
                return;
            }
            int now = Game.GameTime;
            if (nextSample == 0 || unchecked(now - nextSample) >= 0)
            {
                nextSample = unchecked(now + 250);
                Sample();
            }
            if (!hasVehicle) return;
            Rect(x, y, .29f, .066f, 14, 19, 26, 195);
            Text(x - .095f, y - .027f, speed.ToString() + " km/h", .34f, 255, 220, 118);
            Text(x, y - .023f, "THAN XE " + body + "%", .27f, 233, 239, 248);
            Text(x + .095f, y - .023f, "DONG CO " + engine + "%", .27f, 233, 239, 248);
            Bar(x, body, 77, 191, 230);
            Bar(x + .095f, engine, 89, 221, 154);
        }
        catch (Exception ex)
        {
            failed = true;
            System.Diagnostics.Debug.WriteLine("[GTAVN Beta HUD] " + ex.GetType().Name);
        }
    }
}
