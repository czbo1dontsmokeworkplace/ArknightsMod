using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

// Like Cataclysm/Catastrophe's DeathAshParticle, seed from the actual opaque pose.
// No detached sprite fragments, bloom, smoke puffs, or moving hitbox effects.
internal sealed class CrazelyseonReaverAsh : ModSystem
{
    private const int Limit = 4096;
    private const int FlecksPerBlade = 27;
    private const int MinLife = 21;
    private const int MaxLife = 35;
    private static readonly List<Fleck> Flecks = new();
    private static readonly List<SourcePixel> Mask = new();

    private record struct SourcePixel(Vector2 Offset, float Light);
    private struct Fleck
    {
        public Vector2 Position, Velocity;
        public float Phase, Size;
        public int Age, Life;
        public Color Color;
    }

    private static void PrepareMask()
    {
        if (Mask.Count > 0) return;
        Texture2D texture = ModContent.Request<Texture2D>(CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonReaver),
            AssetRequestMode.ImmediateLoad).Value;
        Color[] pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        Vector2 pivot = texture.Size() * .5f;
        for (int y = 0; y < texture.Height; y += 2)
        for (int x = 0; x < texture.Width; x += 2)
        {
            Color c = pixels[y * texture.Width + x];
            if (c.A >= 145)
                Mask.Add(new SourcePixel(new Vector2(x + 1f, y + 1f) - pivot,
                    (c.R * .25f + c.G * .48f + c.B * .27f) / 255f));
        }
    }

    internal static void Emit(Vector2 origin, float angle)
    {
        if (Main.dedServ || Flecks.Count >= Limit) return;
        PrepareMask();
        if (Mask.Count == 0) return;
        Vector2 facing = angle.ToRotationVector2();
        for (int blade = 0; blade < CrazelyseonReaverPlayer.BladeCount; blade++)
        {
            Vector2 at = origin + CrazelyseonReaverPlayer.ShieldOffset(angle, blade);
            float rotation = angle + MathHelper.PiOver2 + (blade - 3) * .16f - .72f;
            for (int j = 0; j < FlecksPerBlade && Flecks.Count < Limit; j++)
            {
                // Untethered motes start exactly on the transformed sword silhouette.
                SourcePixel p = Mask[Main.rand.Next(Mask.Count)];
                byte grey = (byte)MathHelper.Clamp(67f + p.Light * 135f + Main.rand.NextFloat(-19f, 19f), 49f, 157f);
                Flecks.Add(new Fleck {
                    Position = at + (p.Offset * .72f).RotatedBy(rotation),
                    Velocity = facing * Main.rand.NextFloat(.17f, 1.05f) + Main.rand.NextVector2Circular(.56f, .37f)
                        - Vector2.UnitY * Main.rand.NextFloat(.28f, .9f),
                    Phase = Main.rand.NextFloat(MathHelper.TwoPi),
                    Size = Main.rand.NextFloat(.65f, 1.55f),
                    Color = new Color(grey, grey, (byte)(grey + 4)),
                    Life = Main.rand.Next(MinLife, MaxLife + 1)
                });
            }
        }
    }

    public override void PostUpdateEverything()
    {
        for (int i = Flecks.Count - 1; i >= 0; i--)
        {
            Fleck p = Flecks[i];
            if (++p.Age >= p.Life)
            {
                Flecks[i] = Flecks[^1];
                Flecks.RemoveAt(Flecks.Count - 1);
                continue;
            }
            float wind = Main.windSpeedCurrent * .95f + MathF.Sin(p.Phase + p.Age * .16f) * .32f;
            p.Velocity = Vector2.Lerp(p.Velocity, new Vector2(wind, -.61f), .072f);
            p.Position += p.Velocity;
            Flecks[i] = p;
        }
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Flecks.Count == 0) return;
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        foreach (Fleck p in Flecks)
        {
            float opacity = MathF.Pow(1f - p.Age / (float)p.Life, .8f);
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, p.Position - Main.screenPosition,
                new Rectangle(0, 0, 1, 1), p.Color * opacity, 0f, new Vector2(.5f),
                p.Size * (.55f + opacity * .45f), SpriteEffects.None, 0f);
        }
        Main.spriteBatch.End();
    }

    public override void OnWorldUnload() => Flecks.Clear();
    public override void Unload() { Flecks.Clear(); Mask.Clear(); }
}
