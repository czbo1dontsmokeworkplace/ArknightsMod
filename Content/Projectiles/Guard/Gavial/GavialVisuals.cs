using System;
using ArknightsMod.Common.Particle.T;
using ArknightsMod.Content.Projectiles.BasePROJ;
using ArknightsMod.Content.Projectiles.Guard.Blaze;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Gavial;

internal static class GavialVisuals
{
    internal static readonly Color Olive = new(92, 111, 54);
    private static readonly Color Steel = new(181, 183, 132);
    internal static SoundStyle MotorSound => BlazeVisuals.ButcherMotorSound;

    internal struct CutMark
    {
        internal Vector2 Position;
        internal float Angle, Scale;
        internal int Time;
    }

    internal static void DrawWeapon(Texture2D texture, Vector2 hand, float angle, float reach, Color light)
    {
        // 原版屠夫电锯暂代；贴图锚点集中在这里，日后换图不影响碰撞长度。
        // 已核对原版 68×26 横向贴图：握点约 (11,15)，锯尖约 (66,13)。
        var profile = new WeaponSpriteProfile(new Vector2(11f / 68f, 15f / 26f), new Vector2(66f / 68f, 13f / 26f),
            0f, reach, 42f);
        Vector2 axis = (profile.TipAnchor - profile.GripAnchor) * texture.Size();
        float scale = reach / Math.Max(1f, axis.Length());
        BaseHeldMeleeSupport.DrawHeld(texture, hand, angle, MathF.Cos(angle) < 0f,
            profile, scale, Color.Lerp(light, light.MultiplyRGBA(new Color(165, 179, 137)), 0.32f));
    }

    internal static void DrawOutline(Texture2D texture, Vector2 hand, float angle, float reach, float spool, int mode)
{ return; }

    internal static void DrawChain(Vector2 hand, Vector2 tip, int age, float spool, int mode)
{ return; }

    internal static void DrawCut(CutMark mark)
{ return; }

    internal static void Chips(Vector2 position, Vector2 direction, int count, bool impact)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = direction.RotatedByRandom(0.9f) * Main.rand.NextFloat(2f, impact ? 7f : 3.5f);
            var dust = Dust.NewDustPerfect(position, DustID.Iron, velocity, 70,
                i % 3 == 0 ? Steel : Olive, Main.rand.NextFloat(0.65f, 1.1f));
            dust.noLight = true;
            dust.noGravity = false;
        }
        if (impact)
        {
            var smoke = Dust.NewDustPerfect(position, DustID.Smoke, direction * 0.8f - Vector2.UnitY,
                150, new Color(69, 75, 55), 0.75f);
            smoke.noLight = true;
        }
    }

    internal static void SawParticles(Vector2 hand, Vector2 tip, int age, float spool, int mode)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(hand, Terraria.ID.DustID.Torch, null, 100, default, 0.85f);
    }

    internal static void SawImpactParticles(Vector2 position, Vector2 direction, int mode)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(position, Terraria.ID.DustID.Torch, null, 100, default, 0.85f);
    }

    internal static void Activate(Player player, int mode)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/SkillActive1") { Volume = 0.6f }, player.Center);
        SoundEngine.PlaySound(MotorSound with { Volume = 0.65f, Pitch = mode == 3 ? 0.35f : -0.28f }, player.Center);
        Chips(player.MountedCenter, new Vector2(player.direction, -0.2f), 14, true);
        Shake(player, 2.8f);
    }

    internal static void GrenadeExplosion(IEntitySource source, Vector2 center)
    {
        if (Main.dedServ) return;
        // 与原版 Grenade.Kill 相同的 22x22 发射区、烟尘/火焰数量、速度和四片烟块。
        Vector2 position = center - new Vector2(11f);
        SoundEngine.PlaySound(SoundID.Item14, center);
        for (int i = 0; i < 20; i++)
        {
            Dust smoke = Dust.NewDustDirect(position, 22, 22, DustID.Smoke, 0f, 0f, 100, default, 1.5f);
            smoke.velocity *= 1.4f;
        }
        for (int i = 0; i < 10; i++)
        {
            Dust fire = Dust.NewDustDirect(position, 22, 22, DustID.Torch, 0f, 0f, 100, default, 2.5f);
            fire.noGravity = true;
            fire.velocity *= 5f;
            Dust ember = Dust.NewDustDirect(position, 22, 22, DustID.Torch, 0f, 0f, 100, default, 1.5f);
            ember.velocity *= 3f;
        }
        for (int i = 0; i < 4; i++)
        {
            Gore smoke = Gore.NewGoreDirect(source, position, Vector2.Zero, Main.rand.Next(61, 64));
            smoke.velocity *= 0.4f;
            smoke.velocity += new Vector2((i & 1) == 0 ? 1f : -1f, i < 2 ? 1f : -1f);
        }
    }

    internal static void Shake(Player player, float strength)
{ return; }
}
