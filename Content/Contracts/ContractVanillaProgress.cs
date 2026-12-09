using System;
using MonoMod.Cil;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractVanillaProgress : ModSystem
{
    private static bool drawingContract;
    private static float fade;

    public override void Load()
    {
        if (Main.dedServ) return;
        On_Main.DrawInvasionProgress += Draw;
        IL_Main.DrawInvasionProgress += Caption;
    }

    public override void Unload()
    {
        if (Main.dedServ) return;
        On_Main.DrawInvasionProgress -= Draw;
        IL_Main.DrawInvasionProgress -= Caption;
        fade = 0f;
        drawingContract = false;
    }

    private static void Caption(ILContext il)
    {
        var cursor = new ILCursor(il);
        if (cursor.TryGotoNext(MoveType.After, i => i.MatchLdstr("DungeonDefenders2.InvasionProgressTitle"),
                i => i.MatchCall(typeof(Language), "GetTextValue")))
            cursor.EmitDelegate<Func<string,string>>(text => drawingContract ? ContractRules.Text("NativeEventName") : text);
    }

    private static void Draw(On_Main.orig_DrawInvasionProgress orig)
    {
        if (Main.gameMenu || !ContractRun.Active || DD2Event.Ongoing || Main.invasionType > 0 ||
            Main.snowMoon || Main.pumpkinMoon)
        {
            fade = 0;
            orig();
            return;
        }

        // Borrow only the vanilla renderer's input for this one draw. Do not modify a world invasion,
        // leak an event icon into the next frame, or overwrite the player's visibility setting.
        var prev = (Main.invasionProgress, Main.invasionProgressMax, Main.invasionProgressIcon,
            Main.invasionProgressWave, Main.invasionProgressDisplayLeft, Main.invasionProgressAlpha);
        try
        {
            drawingContract = true;
            int total = ContractRun.Planned;
            int wave = ContractRun.Wave;
            // During preparation the just-completed wave stays full; before Wave 1 show 0%.
            int shown = total == 0 ? (wave > 0 ? 1 : 0) : ContractRun.Cleared;
            Main.ReportInvasionProgress(shown, Math.Max(1, total), 3, Math.Max(1, wave));
            Main.invasionProgressAlpha = fade;
            orig();
            fade = Main.invasionProgressAlpha;
        }
        finally
        {
            (Main.invasionProgress,Main.invasionProgressMax,Main.invasionProgressIcon,
                Main.invasionProgressWave,Main.invasionProgressDisplayLeft,Main.invasionProgressAlpha) = prev;
            drawingContract = false;
        }
    }
}

