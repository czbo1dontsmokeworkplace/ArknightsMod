using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

// Short client-only bursts. They cannot deal damage, sync, or occupy projectile slots.
public sealed class DuoImpacts : ModSystem
{
    private readonly record struct Burst(Vector2 Position, Color Tint, bool Healing, bool Heavy, ulong Start);
    private static readonly List<Burst> active = new();
    internal static void Emit(Projectile p, Color tint)
    {
        if (Main.dedServ) return;
        bool healing = p.ModProjectile is MephistoMedicine;
        active.Add(new(p.Center, tint, healing, !healing && p.ai[2] > 0, Main.GameUpdateCount));
    }

    public override void OnWorldUnload() => active.Clear();
    public override void PostUpdateEverything() => active.RemoveAll(v => Main.GameUpdateCount - v.Start >= 18);

    public override void PostDrawTiles()
    {
        if (active.Count == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        foreach (Burst v in active)
        {
            float t = (Main.GameUpdateCount - v.Start) / 18f;
            Vector2 at = v.Position - Main.screenPosition;
            float size = (v.Heavy ? 78 : 51) * (.46f + t);
            Color tint = v.Tint * (1 - t);
            DuoVisuals.Stamp(batch, v.Healing ? "star_12" : "star_05", at, tint, size, size, t);
            if (v.Heavy || v.Healing)
                DuoVisuals.Stamp(batch, "ray_15", at, tint, size, size, -t);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * MathHelper.TwoPi / 6 + .27f;
                Vector2 pos = at + angle.ToRotationVector2() * (t * size * .7f);
                DuoVisuals.Stamp(batch, v.Healing ? "star_10" : "trail_08", pos, tint,
                    v.Healing ? 14 : 36, v.Healing ? 14 : 72, angle);
            }
        }
        batch.End();
    }
}
