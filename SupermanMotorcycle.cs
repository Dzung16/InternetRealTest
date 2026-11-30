// Superman Motorcycle - adapted to use the motorcycle stunt animation set
// already referenced by Dzung16/Bikelife. The exact Superman-looking clip
// must still be visually identified in-game; F8 cycles through the five clips.
using System;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

public sealed class SupermanMotorcycle : Script
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    private bool f7WasDown;
    private bool f8WasDown;
    private const Hash IsPedOnAnyBike = (Hash)0x94495889E22C6479;
    private const Hash RequestAnimDict = (Hash)0xD3BD40951412FEF6;
    private const Hash HasAnimDictLoaded = (Hash)0xD031A9162D01088C;
    private const Hash IsEntityPlayingAnim = (Hash)0x1F0B79228E461EC9;
    private const Hash TaskPlayAnim = (Hash)0xEA47FE3719165B94;
    private const Hash StopAnimTask = (Hash)0x97FF36A1D40EA00A;
    private const Hash SetEntityAnimSpeed = (Hash)0x28D1A16553C51776;
    private const Hash GetEntityAnimCurrentTime = (Hash)0x346D81500D088F42;

    private const string TrickDictionary = "rcmextreme2atv";
    private const string ManchezDictionary = "anim@veh@bike@manchez2@idles@idle_a";

    private readonly string[] trickClips = { "idle_d", "idle_b", "idle_c", "idle_e" };
    private int selectedClip = 0;
    private bool enabled;
    private bool dictionaryRequested;
    private bool animationStarted;

    public SupermanMotorcycle()
    {
        Interval = 0;
        Tick += OnTick;
        Aborted += OnAborted;
        GTA.UI.Notification.Show("Superman Motorcycle loaded | F7 play/stop, F8 next pose");
    }

    private string CurrentDictionary
    {
        get { return selectedClip == 4 ? ManchezDictionary : TrickDictionary; }
    }

    private string CurrentClip
    {
        get { return selectedClip == 4 ? "idle_a" : trickClips[selectedClip]; }
    }

    private int CurrentFlags
    {
        get { return selectedClip == 4 ? 0x2A : 0x20; }
    }

    private void HandleF8()
    {
        StopCurrent();
        selectedClip = (selectedClip + 1) % 5;
        GTA.UI.Notification.Show("Bike pose " + (selectedClip + 1) + "/5: " + CurrentClip);
        dictionaryRequested = false;
        animationStarted = false;
    }

    private void HandleF7()
    {
        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || !Function.Call<bool>(IsPedOnAnyBike, ped.Handle))
        {
            GTA.UI.Notification.Show("Get on a motorcycle first.");
            return;
        }

        enabled = !enabled;
        if (!enabled)
        {
            StopCurrent();
            GTA.UI.Notification.Show("Motorcycle pose OFF");
        }
        else
        {
            dictionaryRequested = false;
            animationStarted = false;
            GTA.UI.Notification.Show("Motorcycle pose ON: " + CurrentClip);
        }
    }

    private void OnTick(object sender, EventArgs e)
    {
        bool f7Down = (GetAsyncKeyState(0x76) & 0x8000) != 0;
        bool f8Down = (GetAsyncKeyState(0x77) & 0x8000) != 0;
        if (f7Down && !f7WasDown) HandleF7();
        if (f8Down && !f8WasDown) HandleF8();
        f7WasDown = f7Down;
        f8WasDown = f8Down;

        if (!enabled) return;

        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || !Function.Call<bool>(IsPedOnAnyBike, ped.Handle))
        {
            StopCurrent();
            enabled = false;
            return;
        }

        string dict = CurrentDictionary;
        string clip = CurrentClip;

        if (!dictionaryRequested)
        {
            Function.Call(RequestAnimDict, dict);
            dictionaryRequested = true;
            return;
        }

        if (!Function.Call<bool>(HasAnimDictLoaded, dict)) return;

        bool playing = Function.Call<bool>(IsEntityPlayingAnim, ped.Handle, dict, clip, 3);
        if (!playing && !animationStarted)
        {
            Function.Call(TaskPlayAnim, ped.Handle, dict, clip, 4.0f, 4.0f, -1, CurrentFlags, 0.0f, false, false, false);
            animationStarted = true;
        }
    }

    private void StopCurrent()
    {
        try
        {
            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                Function.Call(StopAnimTask, ped.Handle, CurrentDictionary, CurrentClip, 1.0f);
        }
        catch { }
        dictionaryRequested = false;
        animationStarted = false;
    }

    private void OnAborted(object sender, EventArgs e)
    {
        StopCurrent();
    }
}
