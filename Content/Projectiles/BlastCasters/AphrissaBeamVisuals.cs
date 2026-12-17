using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

public sealed class AphrissaBeamVisuals : ModSystem
{
    private const string Mask = "ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle";
    private readonly AphrissaBeamPacket[] latest = new AphrissaBeamPacket[Main.maxPlayers];
    private readonly AphrissaBeamPacket[] selected = new AphrissaBeamPacket[Main.maxPlayers];
    private Texture2D mask;

    public override void Unload() => mask = null;

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu) return;
        Array.Clear(latest);
        Array.Clear(selected);
        bool hasBeams = false;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is not AphrissaBeamPacket beam || beam.Corners.Count == 0 || projectile.owner >= latest.Length) continue;
            int owner = projectile.owner;
            if (latest[owner] == null || beam.LaunchTick >= latest[owner].LaunchTick) latest[owner] = selected[owner] = beam;
            hasBeams = true;
        }
        if (!hasBeams) return;

        // Consecutive pulses on the same aim share one visible beam. Keep the filled end
        // reached by the older pulse while the new pulse is still leaving the muzzle.
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is not AphrissaBeamPacket beam || beam.Corners.Count == 0 || projectile.owner >= latest.Length) continue;
            int owner = projectile.owner;
            AphrissaBeamPacket newest = latest[owner];
            if (Vector2.Dot(beam.LaunchAxis, newest.LaunchAxis) >= .9995f
                && Vector2.DistanceSquared(beam.Corners[0], newest.Corners[0]) <= 18 * 18
                && (beam.Distance > selected[owner].Distance || (beam.Distance == selected[owner].Distance && beam.LaunchTick > selected[owner].LaunchTick)))
                selected[owner] = beam;
        }

        mask ??= ModContent.Request<Texture2D>(Mask).Value;
        SpriteBatch batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            float shimmer = .985f + .015f * MathF.Sin((Main.GameUpdateCount % 120) * MathHelper.TwoPi / 24f);
            foreach (AphrissaBeamPacket beam in selected)
                if (beam != null)
                    DrawPath(batch, mask, beam.Corners, beam.Projectile.Center, Main.screenPosition,
                        beam.WidthScale, latest[beam.Projectile.owner].VisualOpacity, shimmer);
        }
        finally { batch.End(); }
    }

    internal static void DrawPath(SpriteBatch batch, Texture2D glow, IReadOnlyList<Vector2> corners,
        Vector2 head, Vector2 screen, float scale, float opacity, float shimmer)
    {
        Rectangle crossSection = new(glow.Width / 2, 0, 1, glow.Height);
        Color halo = new Color(30, 200, 187, 0) * (.37f * opacity);
        Color body = new Color(59, 241, 224, 0) * (.61f * opacity);
        Color core = new Color(203, 255, 248, 0) * (.76f * opacity * shimmer);
        Vector2 from = corners[0] - screen;
        batch.Draw(glow, from, null, halo, 0, glow.Size() * .5f, new Vector2(16, 20) * scale / glow.Size(), SpriteEffects.None, 0);
        for (int i = 1; i <= corners.Count; i++)
        {
            Vector2 to = (i == corners.Count ? head : corners[i]) - screen;
            Vector2 span = to - from;
            float length = span.Length();
            if (length < .01f) continue;

            Vector2 middle = (from + to) * .5f;
            float angle = span.ToRotation();
            Vector2 origin = crossSection.Size() * .5f;
            batch.Draw(glow, middle, crossSection, halo, angle, origin, new Vector2(length, 30f * scale / glow.Height), SpriteEffects.None, 0);
            batch.Draw(glow, middle, crossSection, body, angle, origin, new Vector2(length, 14f * scale / glow.Height), SpriteEffects.None, 0);
            batch.Draw(glow, middle, crossSection, core, angle, origin, new Vector2(length, 6f * scale / glow.Height), SpriteEffects.None, 0);
            Vector2 capOrigin = glow.Size() * .5f;
            batch.Draw(glow, to, null, halo * .85f, 0, capOrigin,
                new Vector2(30f * scale) / glow.Size(), SpriteEffects.None, 0);
            batch.Draw(glow, to, null, core * .6f, 0, capOrigin,
                new Vector2(7f * scale) / glow.Size(), SpriteEffects.None, 0);
            from = to;
        }
    }
}
