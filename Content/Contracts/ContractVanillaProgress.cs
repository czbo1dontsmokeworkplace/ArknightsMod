using System;
using MonoMod.Cil;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Events;
using Terraria.ID;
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
            cursor.EmitDelegate<Func<string,string>>(text => drawingContract ? ContractTitle() : text);
    }

    internal static string Clock
    {
        get
        {
            int seconds = Math.Max(0, ContractRun.RemainingSeconds);
            return $"{seconds / 60}:{seconds % 60:00}";
        }
    }

    private static string ContractTitle()
    {
        // Vanilla centers this auto-sized title 120 px from the right edge.
        // Its frame adds the icon width and 12 px. Leave at least 4 px clear.
        int limit = Math.Min(200, 220 - TextureAssets.Extra[ExtrasID.EventIconOldOnesArmy].Value.Width);
        var font = FontAssets.MouseText.Value;
        string detail = ContractRun.BreakTicks > 0
            ? ContractRules.Text("PrepCountdown", ContractRun.RemainingSeconds)
            : $"{Clock} · {ContractRun.Cleared}/{ContractRun.Planned}";
        string title = ContractRules.Text("NativeEventName") + "  " + detail;
        if (font.MeasureString(title).X <= limit) return title;
        title = ContractRules.Text("ShortEventName") + "  " + detail;
        if (font.MeasureString(title).X <= limit) return title;
        return font.MeasureString(detail).X <= limit ? detail : Clock;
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
            bool preparing = ContractRun.BreakTicks > 0;
            int total = preparing ? 1 : ContractRun.Planned;
            int wave = ContractRun.Wave + (preparing ? 1 : 0);
            int shown = preparing ? 0 : ContractRun.Cleared;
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

