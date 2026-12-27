using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using MoteMaterial = ArknightsMod.Common.Particle.T.T_Crossbow_Mote_Particle.Material;

namespace ArknightsMod.Content.Projectiles.Sniper.Crossbows;

// The shaft and its historical silhouettes carry the flight. Free particles describe the
// material shed by each weapon, rather than rebuilding a rigid ornament around every arrow.
internal static class CrossbowSignatureVfx
{
    private readonly record struct FlightStyle(Color Body, Color Edge, float Reach, float Width, int Echoes);
    private static FlightStyle Style(CrossbowKind kind) => kind switch {
        CrossbowKind.Kroos => new(new(190, 115, 43), new(255, 218, 153), 52f, 2.2f, 3),
        CrossbowKind.KroosAlter => new(new(61, 160, 156), new(193, 255, 235), 80f, 3f, 4),
        CrossbowKind.Melanite => new(new(115, 48, 205), new(226, 182, 255), 130f, 4.6f, 6),
        CrossbowKind.Provence => new(new(142, 47, 245), new(234, 174, 255), 110f, 5.2f, 5),
        CrossbowKind.Schwarz => new(new(221, 14, 32), new(255, 87, 64), 165f, 5.7f, 7),
        CrossbowKind.GreyThroat => new(new(111, 162, 197), new(229, 249, 255), 74f, 2.4f, 4),
        CrossbowKind.BluePoison => new(new(39, 149, 112), new(156, 248, 199), 78f, 3.1f, 4),
        _ => new(new(180, 64, 117), new(255, 204, 227), 110f, 3.8f, 5) };
    internal static bool Handles(CrossbowKind kind) => (uint)kind <= (uint)CrossbowKind.BluePoison;
    internal static bool Heavy(CrossbowKind kind) => kind is CrossbowKind.Melanite or CrossbowKind.Provence or CrossbowKind.Schwarz;
    internal static Color Tint(CrossbowKind kind) => Style(kind).Body;
    private static Texture2D NativeArrow(CrossbowKind kind)
    {
        if (kind == CrossbowKind.Schwarz)
            return ModContent.Request<Texture2D>("ArknightsMod/Content/Projectiles/Sniper/Schwarz/SchwarzArrow",
                AssetRequestMode.ImmediateLoad).Value;
        if (kind == CrossbowKind.Pozemka)
            return ModContent.Request<Texture2D>("ArknightsMod/Content/Projectiles/Sniper/Pozemka/PozemkaCrossbow_Projectile",
                AssetRequestMode.ImmediateLoad).Value;
        Main.instance.LoadProjectile(ProjectileID.WoodenArrowFriendly);
        return TextureAssets.Projectile[ProjectileID.WoodenArrowFriendly].Value;
    }
    private static Vector2 CoreSize(Texture2D texture, CrossbowKind kind) => kind switch {
        CrossbowKind.Schwarz => new(8f, 54f), CrossbowKind.Pozemka => new(27f, 27f),
        CrossbowKind.Melanite => texture.Size() * new Vector2(1.12f, 1.15f),
        CrossbowKind.Provence => texture.Size() * new Vector2(1.22f, 1.16f), _ => texture.Size() };
    private static float Rotation(float angle, CrossbowKind kind)
        => angle + (kind is CrossbowKind.Pozemka or CrossbowKind.Schwarz ? -MathHelper.PiOver2 : MathHelper.PiOver2);
    private static void Sprite(Texture2D texture, Vector2 center, Vector2 size, Color tint, float rotation)
        => Main.EntitySpriteDraw(texture, center - Main.screenPosition, null, tint, rotation,
            texture.Size() * .5f, size / texture.Size(), SpriteEffects.None);

    private static void DrawCore(Projectile p, CrossbowKind kind, float opacity)
{ if (Main.dedServ) return; var tex = NativeArrow(kind); Sprite(tex, p.Center, CoreSize(tex, kind), Color.White * (opacity * p.Opacity), Rotation(p.velocity.ToRotation(), kind)); }
    internal static void DrawNativeCore(Projectile p, CrossbowKind kind) { DrawCore(p, kind, 1f); }
    internal static void DrawWoodenArrow(Projectile p, float opacity = 1f)
    {
        if (!Main.dedServ) DrawCore(p, CrossbowKind.Kroos, opacity);
    }
    internal static void Draw(Projectile p, CrossbowKind kind, Vector2[] history, bool drawArrow)
{ if (drawArrow) DrawCore(p, kind, 1f); }
    internal static void DrawRoseSatellite(Projectile p, ReadOnlySpan<Vector2> history, float opacity)
{ DrawCore(p, CrossbowKind.Pozemka, opacity); }
    internal static void Wake(Projectile p, CrossbowKind kind)
{ if (p.timeLeft % 6 == 0) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, Tint(kind), 1); }
    internal static void DrawMuzzle(Vector2 center, Vector2 aim, CrossbowKind kind, float strength)
{ return; }
    internal static void Pulse(Projectile p, CrossbowKind kind, bool muzzle)
{ return; }
    internal static void Hit(Projectile p, CrossbowKind kind, float strength = 1f)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(p.Center, Tint(kind), 4); }
}

internal sealed class CrossbowFlightEmitter
{
    private Vector2 previous;
    private bool initialized;
    private int frame;
    private ulong lastTick = ulong.MaxValue;
    internal int Frame => frame;
    internal void Tick(Projectile p, CrossbowKind kind)
    {
        if (Main.dedServ || p.numUpdates != 0 || lastTick == Main.GameUpdateCount) return;
        lastTick = Main.GameUpdateCount;
        Vector2 center = p.Center;
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y)) return;
        Vector2 aim = p.velocity.SafeNormalize(Vector2.UnitX);
        if (!initialized || Vector2.DistanceSquared(previous, center) > 180f * 180f)
        { previous = center; initialized = true; frame = 0; }
        CrossbowParticleCompositions.Flight(p, kind, previous, frame);
        if (kind == CrossbowKind.Melanite)
            MelaniteFluxVfx.Emit(p, previous, aim, frame);
        else
        {
            // Material-specific fine debris complements the larger energy grains.
            // Subupdates never multiply the emission count.
            int samples = CrossbowSignatureVfx.Heavy(kind) ? 2 : 1;
            for (int i = 0; i < samples; i++)
            {
                Vector2 at = Vector2.Lerp(previous, center, (i + .5f) / samples) - aim * 6f;
                Vector2 drift = -aim * Main.rand.NextFloat(.35f, 1.4f) + Main.rand.NextVector2Circular(.7f, .7f);
                Color tint = CrossbowSignatureVfx.Tint(kind);
                switch (kind)
                {
                    case CrossbowKind.Kroos:
                        if ((frame + p.identity) % 5 == 0)
                            CrossbowParticles.Mote(at, drift, new(232, 180, 106), 3f, 10, MoteMaterial.Fleck);
                        break;
                    case CrossbowKind.KroosAlter:
                        if ((frame + p.identity) % 3 == 0)
                            CrossbowParticles.Mote(at, drift, new(161, 241, 221), 4f, 13, MoteMaterial.Frost);
                        break;
                    case CrossbowKind.Provence:
                        CrossbowParticles.Spark(at, drift * 1.6f, i == 0 ? tint : new(238, 177, 255),
                            Main.rand.NextFloat(12f, 20f), 3.2f, 12, .05f);
                        if (frame % 5 == 0 && i == 0)
                            CrossbowParticles.Wisp(at, drift * .3f, new(103, 67, 124), 17f, 18, .18f);
                        break;
                    case CrossbowKind.Schwarz:
                        if (i == 0)
                            CrossbowParticles.Loose(CrossbowMaterial.Smear, at + Main.rand.NextVector2Circular(3f, 3f),
                                drift, new(43, 21, 58), new(27f, 7f), 12, aim.ToRotation(),
                                spin: Main.rand.NextFloat(-.035f, .035f), bright: false, opacity: .5f);
                        else if (frame % 2 == 0)
                            CrossbowParticles.Spark(at, drift, new(255, 95, 92), 17f, 2.5f, 9);
                        break;
                    case CrossbowKind.GreyThroat:
                        if ((frame + p.identity) % 3 == 0)
                            CrossbowParticles.Spark(at, drift, new(200, 231, 246), 11f, 2f, 7);
                        break;
                    case CrossbowKind.BluePoison:
                        if ((frame + p.identity) % 2 == 0)
                            CrossbowParticles.Mote(at, drift, frame % 4 == 0 ? new(77, 139, 217) : new(69, 207, 141),
                                Main.rand.NextFloat(3.5f, 5.5f), 15, MoteMaterial.Venom);
                        if ((frame + p.identity) % 7 == 0)
                            CrossbowParticles.Wisp(at, drift * .2f, new(46, 123, 98), 15f, 19, .22f);
                        break;
                    case CrossbowKind.Pozemka:
                        if ((frame + p.identity) % 3 == 0)
                            CrossbowParticles.Mote(at, drift, new(133, 44, 86), 5.5f, 14, MoteMaterial.Ink);
                        if ((frame + p.identity) % 5 == 0)
                            CrossbowParticles.Spark(at, drift, new(250, 183, 212), 12f, 2.5f, 9);
                        break;
                }
            }
        }
        previous = center; frame++;
    }
}
