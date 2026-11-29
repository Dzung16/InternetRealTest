using System;
using GTA;

// AbvipByDex: engine on -> LED on; engine off -> LED off.
// Keep the siren silent while using the vehicle's emergency-light state.
public class AbvipAutoLed : Script
{
    private readonly int modelHash = Game.GenerateHash("abvipbydex");

    public AbvipAutoLed()
    {
        Interval = 300;
        Tick += OnTick;
    }

    private void OnTick(object sender, EventArgs e)
    {
        Ped player = Game.Player.Character;
        foreach (Vehicle v in World.GetNearbyVehicles(player.Position, 150f))
        {
            if (v == null || !v.Exists() || v.Model.Hash != modelHash) continue;

            bool want = v.IsEngineRunning;
            v.IsSirenSilent = true;
            if (v.IsSirenActive != want) v.IsSirenActive = want;
        }
    }
}
