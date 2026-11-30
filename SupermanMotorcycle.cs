using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.UI;

public sealed class SupermanMotorcycle : Script
{
    private string animationDictionary = "veh@bike@sport@front@base_3";
    private string animationName = "sit_low";
    private Keys toggleKey = Keys.F7;

    private bool enabled;
    private bool dictionaryRequested;
    private DateTime lastReplay = DateTime.MinValue;

    public SupermanMotorcycle()
    {
        Interval = 100;
        LoadConfig();
        Tick += OnTick;
        KeyDown += OnKeyDown;
        Aborted += OnAborted;
        Notification.Show("Superman Motorcycle loaded. Press F7 to toggle.");
    }

    private void LoadConfig()
    {
        string path = Path.Combine("scripts", "SupermanMotorcycle.ini");
        if (!File.Exists(path)) return;

        string section = "";
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                section = line.Substring(1, line.Length - 2).Trim();
                continue;
            }

            int split = line.IndexOf('=');
            if (split <= 0) continue;

            string key = line.Substring(0, split).Trim();
            string value = line.Substring(split + 1).Trim();

            if (section.Equals("Animation", StringComparison.OrdinalIgnoreCase))
            {
                if (key.Equals("Dictionary", StringComparison.OrdinalIgnoreCase) && value.Length > 0)
                    animationDictionary = value;
                else if (key.Equals("Clip", StringComparison.OrdinalIgnoreCase) && value.Length > 0)
                    animationName = value;
            }
            else if (section.Equals("Controls", StringComparison.OrdinalIgnoreCase) &&
                     key.Equals("ToggleKey", StringComparison.OrdinalIgnoreCase))
            {
                Keys parsed;
                if (Enum.TryParse(value, true, out parsed)) toggleKey = parsed;
            }
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != toggleKey) return;

        Ped player = Game.Player.Character;
        if (player == null || !player.Exists() || !Function.Call<bool>(Hash.IS_PED_ON_ANY_BIKE, player.Handle))
        {
            Notification.Show("Hay len xe may truoc khi bat Superman pose.");
            return;
        }

        enabled = !enabled;
        dictionaryRequested = false;
        lastReplay = DateTime.MinValue;

        if (enabled)
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, animationDictionary);
            dictionaryRequested = true;
            Notification.Show("Superman pose: ON");
        }
        else
        {
            StopPose(player);
            Notification.Show("Superman pose: OFF");
        }
    }

    private void OnTick(object sender, EventArgs e)
    {
        if (!enabled) return;

        Ped player = Game.Player.Character;
        if (player == null || !player.Exists() || !Function.Call<bool>(Hash.IS_PED_ON_ANY_BIKE, player.Handle))
        {
            enabled = false;
            dictionaryRequested = false;
            return;
        }

        if (!dictionaryRequested)
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, animationDictionary);
            dictionaryRequested = true;
            return;
        }

        if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, animationDictionary)) return;

        bool playing = Function.Call<bool>(
            Hash.IS_ENTITY_PLAYING_ANIM,
            player.Handle,
            animationDictionary,
            animationName,
            3);

        if (!playing && (DateTime.UtcNow - lastReplay).TotalMilliseconds >= 800)
        {
            // Loop the selected full-body bike pose while the player remains on a motorcycle.
            Function.Call(
                Hash.TASK_PLAY_ANIM,
                player.Handle,
                animationDictionary,
                animationName,
                8.0f,
                -8.0f,
                -1,
                1,
                0.0f,
                false,
                false,
                false);

            lastReplay = DateTime.UtcNow;
        }
    }

    private void StopPose(Ped player)
    {
        if (player != null && player.Exists())
        {
            Function.Call(
                Hash.STOP_ANIM_TASK,
                player.Handle,
                animationDictionary,
                animationName,
                -4.0f);
        }

        Function.Call(Hash.REMOVE_ANIM_DICT, animationDictionary);
        dictionaryRequested = false;
    }

    private void OnAborted(object sender, EventArgs e)
    {
        Ped player = Game.Player.Character;
        StopPose(player);
    }
}
