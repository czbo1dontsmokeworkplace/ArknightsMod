using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed partial class FinaleArt
{
    private Vector2 cameraKick, impulse, pending;
    private int age;

    private static bool CanMoveCamera => !Main.gameMenu && !Main.mapFullscreen && !Main.gamePaused &&
        Main.LocalPlayer is { active: true, dead: false, ghost: false };

    // Multiple lanes can light at once. Only the strongest nearby beat gets
    // through, measured at the closest point on the actual stroke.
    internal static void Accent(Vector2 at, Vector2 axis, float power)
    {
        if (Main.dedServ || !CanMoveCamera) return;
        float distance = Main.LocalPlayer.Distance(at);
        power *= MathHelper.SmoothStep(1, 0, (distance - 230f) / 1160);
        var art = ModContent.GetInstance<FinaleArt>();
        if (power > .35f && power * power > art.pending.LengthSquared())
            art.pending = axis.SafeNormalize(Vector2.UnitY) * power;
    }

    internal void Advance(FurnaceAmiya boss)
    {
        if (boss == null) { ResetFeedback(); return; }
        boss.ObserveCast();
        if (!CanMoveCamera) { ResetFeedback(); return; }
        if (pending != Vector2.Zero && (age >= 10 || pending.LengthSquared() > impulse.LengthSquared()))
        {
            impulse = pending;
            age = 0;
        }
        pending = Vector2.Zero;
        if (impulse == Vector2.Zero) return;
        float tail = 1 - age / 14f;
        cameraKick = impulse * (tail * tail * MathF.Cos(age * (.99f - age * .029f)));
        if (++age >= 14) ResetFeedback();
    }

    public override void ModifyScreenPosition()
    {
        if (cameraKick != Vector2.Zero && CanMoveCamera)
            Main.screenPosition += cameraKick / Math.Max(1f, Main.GameViewMatrix.Zoom.X);
    }

    private void ResetFeedback()
    {
        pending = impulse = cameraKick = Vector2.Zero;
        age = 0;
    }

    public override void OnWorldUnload() => ResetFeedback();
}
