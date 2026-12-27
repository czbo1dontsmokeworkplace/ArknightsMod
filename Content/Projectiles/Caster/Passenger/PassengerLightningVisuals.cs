using ArknightsMod.Common.Particle.T;
using System;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

/// <summary>
/// 取自 Fran 的 FranFlatLightningEffects / FranArcParticle / FranFissionArcParticle。
/// 保留空间采样、黄金角扰动、裂纹展开和冷却余弧，改为异客的橙黄配色。
/// </summary>
internal static class PassengerLightningVisuals
{
    internal static readonly Color Body = new(255, 145, 28);
    internal static readonly Color Edge = new(255, 218, 88);
    internal static readonly Color Core = new(255, 247, 210);
    private const float GoldenAngle = 2.39996323f;

    private static bool Visible(Vector2 start, Vector2 end) => !Main.dedServ && !Main.gameMenu
        && Math.Max(start.X, end.X) >= Main.screenPosition.X - 700f
        && Math.Min(start.X, end.X) <= Main.screenPosition.X + Main.screenWidth + 700f
        && Math.Max(start.Y, end.Y) >= Main.screenPosition.Y - 700f
        && Math.Min(start.Y, end.Y) <= Main.screenPosition.Y + Main.screenHeight + 700f;

    internal static void SpawnArc(IEntitySource source, int owner, Vector2 start, Vector2 end, float intensity)
    {
        if (owner == Main.myPlayer)
            Projectile.NewProjectile(source, start, end - start, ModContent.ProjectileType<PassengerArcVisual>(),
                0, 0f, owner, intensity);
    }

    internal static void Fracture(Vector2 start, Vector2 end, float intensity, int seed,
        float growth = 3f, int lifetime = 16, LightningPalette? palette = null)
{ if (Main.dedServ) return; var delta = end - start; int count = Math.Clamp((int)(delta.Length() / 35), 2, 12); for (int i = 1; i < count; i++) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Vector2.Lerp(start, end, i / (float)count), (palette ?? LightningPalette.Passenger).Edge, 1); }

    internal static void Burst(Vector2 center, float intensity, int seed, LightningPalette? palette = null)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(center, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }

    internal static void PrepareImpact(Vector2 center, float intensity, int seed, LightningPalette? palette = null)
{ return; }

    /// <summary>只在真实二跳及后续节点加两条短裂弧，强化弹跳瞬间而不增加伤害弹幕。</summary>
    internal static void JumpAccent(Vector2 start, Vector2 end, float intensity, int seed,
        LightningPalette palette)
{ if (!Main.dedServ) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(end, palette.Edge, 3); }

    internal static void Impact(Vector2 center, float intensity, int seed, bool mainStrike, LightningPalette? palette = null)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, (palette ?? LightningPalette.Passenger).Edge, mainStrike ? 5 : 3);
 if (mainStrike && !Main.dedServ) SoundEngine.PlaySound(SoundID.Item122 with { Volume = .48f, Pitch = -.22f, MaxInstances = 3 }, center); }

    internal static void ElectricImpactDust(Vector2 center, float intensity, bool firstHit, LightningPalette? palette = null)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, (palette ?? LightningPalette.Passenger).Edge, firstHit ? 4 : 2); }

    // FireworksRGB is used by tModLoader's ExampleMod for explicitly colored dust.
    // Do not reuse Electric's atlas frame with a different ModDust type.
    internal static void ColoredDust(Vector2 center, Vector2 velocity, Color color, float scale)
    {
        if (!Visible(center, center)) return;
        Dust dust = Dust.NewDustPerfect(center, DustID.FireworksRGB, velocity, 0, color, scale);
        dust.color = color;
        dust.noGravity = true;
        dust.noLight = true;
    }

    internal static void EmitSpan(Vector2 start, Vector2 end, float intensity, int phase, LightningPalette? palette = null)
{ if (Main.dedServ || phase % 4 != 0) return; var delta = end - start; int count = Math.Clamp((int)(delta.Length() / 45), 2, 9); for (int i = 1; i < count; i++) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(Vector2.Lerp(start, end, i / (float)count), (palette ?? LightningPalette.Passenger).Edge, 1); }
}
