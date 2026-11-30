# Superman Motorcycle (ScriptHookVDotNet 3)

A toggleable motorcycle animation controller for GTA V Legacy using ScriptHookVDotNet 3 and .NET Framework 4.8.

## Current behavior
- Press F7 while riding a motorcycle to toggle the configured animation.
- The animation dictionary/clip and toggle key can be changed in `scripts/SupermanMotorcycle.ini`.
- The script stops its selected animation when toggled off and releases the requested animation dictionary.

## Important animation limitation
The default pair `veh@bike@sport@front@base_3 / sit_low` is a built-in low sport-bike tuck approximation. It is **not verified to produce the exact Superman pose with both legs fully extended behind the rider**. That exact pose needs a compatible custom `.ycd` animation dictionary/clip authored or supplied separately, then configured in the INI. The script does not create a new skeletal animation by itself.

## Install
1. Build or download `SupermanMotorcycle.dll`.
2. Put the DLL in GTA V's `scripts` folder.
3. Put `SupermanMotorcycle.ini` beside it in the same `scripts` folder.
4. Ensure ScriptHookV and ScriptHookVDotNet 3 are installed.
5. Ride a motorcycle and press F7.

## Build
GitHub Actions workflow: **Build Superman Motorcycle**. The build requires the repository's `ScriptHookVDotNet3.dll`.

## Testing status
Compilation and in-game behavior must be checked separately. The GitHub Actions build does not prove that the selected animation visually matches the requested pose on every motorcycle.
