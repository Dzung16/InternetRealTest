// Superman Motorcycle - experimental controller for a Superman flight pose.
// Uses the custom animation dictionary shipped in the user-provided Superman V2.1 pack.
// The exact dictionary/clip pairing must still be verified in-game.
using System;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;

public sealed class SupermanMotorcycle : Script
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    private bool nWasDown;
    private bool enabled;
    private bool dictionaryRequested;
    private bool animationStarted;

    private const Hash IsPedOnAnyBike = (Hash)0x94495889E22C6479;
    private const Hash RequestAnimDict = (Hash)0xD3BD40951412FEF6;
    private const Hash HasAnimDictLoaded = (Hash)0xD031A9162D01088C;
    private const Hash IsEntityPlayingAnim = (Hash)0x1F0B79228E461EC9;
    private const Hash TaskPlayAnim = (Hash)0xEA47FE3719165B94;
    private const Hash StopAnimTask = (Hash)0x97FF36A1D40EA00A;

    // Candidate from Superman V2.1's animation pack:
    // export@nib@super@basicflight_fast_superpose1.ycd
    private const string AnimationDictionary = "export@nib@super@basicflight_fast_superpose1";
    private const string AnimationClip = "basicflight_fast_superpose1";
    private const int AnimationFlags = 1; // loop

    public SupermanMotorcycle()
    {
        Interval = 0;
        Tick += OnTick;
        Aborted += OnAborted;
        GTA.UI.Notification.Show("Superman Motorcycle loaded | N: toggle Superman pose");
    }

    private void TogglePose()
    {
        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || !Function.Call<bool>(IsPedOnAnyBike, ped.Handle))
        {
            GTA.UI.Notification.Show("Hay len xe may truoc.");
            return;
        }

        enabled = !enabled;
        if (!enabled)
        {
            StopCurrent();
            GTA.UI.Notification.Show("Superman pose OFF");
        }
        else
        {
            dictionaryRequested = false;
            animationStarted = false;
            GTA.UI.Notification.Show("Superman pose ON");
        }
    }

    private void OnTick(object sender, EventArgs e)
    {
        bool nDown = (GetAsyncKeyState(0x4E) & 0x8000) != 0;
        if (nDown && !nWasDown) TogglePose();
        nWasDown = nDown;

        if (!enabled) return;

        Ped ped = Game.Player.Character;
        if (ped == null || !ped.Exists() || !Function.Call<bool>(IsPedOnAnyBike, ped.Handle))
        {
            StopCurrent();
            enabled = false;
            return;
        }

        if (!dictionaryRequested)
        {
            Function.Call(RequestAnimDict, AnimationDictionary);
            dictionaryRequested = true;
            return;
        }

        if (!Function.Call<bool>(HasAnimDictLoaded, AnimationDictionary)) return;

        bool playing = Function.Call<bool>(IsEntityPlayingAnim,
            ped.Handle, AnimationDictionary, AnimationClip, 3);

        if (!playing && !animationStarted)
        {
            Function.Call(TaskPlayAnim, ped.Handle, AnimationDictionary, AnimationClip,
                4.0f, -4.0f, -1, AnimationFlags, 0.0f, false, false, false);
            animationStarted = true;
        }
    }

    private void StopCurrent()
    {
        try
        {
            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                Function.Call(StopAnimTask, ped.Handle, AnimationDictionary, AnimationClip, 1.0f);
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
