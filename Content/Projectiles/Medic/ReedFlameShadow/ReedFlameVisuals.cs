using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Content.Items.Weapons.Medic.ReedFlameShadow;
using ArknightsMod.Content.Projectiles.Medic.Arts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.ReedFlameShadow;

internal static class ReedFlameVisuals
{
    // Original _MainTex PNGs, named after the materials in the default reed2 bundle.
    internal const string Folder = "ArknightsMod/Content/Textures/MedicVfx/Original/Reed/";
    internal static readonly Color Flame = new(255, 122, 21);
    internal static readonly Color Core = new(255, 244, 193);
    private static readonly Color Peach = new(246, 177, 146);
    private static readonly Color Ember = new(96, 45, 18);
    private static readonly Color Copper = new(137, 55, 22);

    // Homing orbs have the same ai[0] as an S3 projectile.
    internal static bool IsSkill3(Projectile q) => q.ModProjectile is ReedFlameShadowFlame
        && q.ai[0] == ReedFlameShadowStaff.Skill3ShotFlag;

    internal static Texture2D Original(string material) => MedicArtsVfx.Texture(Folder + material);

    internal static void Sprite(string material, Vector2 at, Vector2 size, Color tint, float opacity,
        float angle = 0f, int grid = 1, int frame = 0, bool additive = true)
    {
        if (opacity <= 0) return;
        var texture = Original(material);
        int width = texture.Width / grid, height = texture.Height / grid;
        Rectangle source = new(frame % grid * width, frame / grid % grid * height, width, height);
        Main.EntitySpriteDraw(texture, at - Main.screenPosition, source,
            additive ? MedicArtsVfx.Light(tint, opacity) : tint * opacity,
            angle, source.Size() * .5f, size / source.Size(), SpriteEffects.None);
    }

    internal static void Draw(Projectile q, Vector2[] history, float age, float fade)
    {
        if (fade <= 0) return;
        if (q.ModProjectile is ReedFlameShadowOrb)
        {
            // fireball_01 / _02 have a persistent head and fire, but no ribbon renderer.
            float phase = age * .17f + q.ai[1] * MathHelper.TwoPi / 3f;
            float pulse = 1f + .09f * MathF.Sin(phase);
            Sprite("star_02_add_ZT", q.Center, new Vector2(50) * pulse, Flame, fade * .7f);
            Sprite("hit_head", q.Center, new Vector2(37) * pulse, Color.White, fade, phase * .27f, additive: false);
            Sprite("fire_01", q.Center, new Vector2(46), Color.White, fade, 0f, 4, (int)(age * .5f));
        }
        else
        {
            bool skill3 = IsSkill3(q);
            DrawTrails(q, history, age, fade, skill3);
            Sprite("fire_01", q.Center, new Vector2(skill3 ? 51 : 42), Color.White,
                fade, q.rotation + MathHelper.PiOver2, 4, (int)(age * .5f));
        }

        // spark_02 is a 2x2 sheet, fire_01 a 4x4 sheet. Only the source rectangle changes.
        for (int i = 0; i < 3; i++)
        {
            float t = (age / 16f + i / 3f) % 1f;
            float angle = q.rotation + MathF.Sin(i * 7f + age * .11f) * .8f;
            Vector2 offset = angle.ToRotationVector2() * (-34f * t);
            Sprite("spark_02", q.Center + offset, new Vector2(12, 10), Color.White,
                fade * (1f - t), angle, 2, i + (int)(age / 16));
        }
    }

    // Map one horizontal slice of each source texture to each tick of the actual curved path.
    // All three original attack_trail layers last .30 s. S3 has two animated banks of four.
    private static void DrawTrails(Projectile q, Vector2[] history, float age, float fade, bool skill3)
    {
        int count = 0;
        Vector2 previous = q.Center;
        while (count < Math.Min(history.Length, 18) && history[count] != Vector2.Zero)
        {
            Vector2 next = history[count] + q.Size * .5f;
            if (!(Vector2.DistanceSquared(next, previous) <= 10000f)) break;
            previous = next;
            count++;
        }
        if (count == 0) return;
        void Layer(string material, Color tint, float width, float strength, int sign, int window = 18)
        {
            var tex = Original(material);
            int steps = Math.Min(count, window);
            Vector2 last = q.Center;
            for (int i = 0; i < steps; i++)
            {
                Vector2 end = history[i] + q.Size * .5f;
                if (sign != 0)
                {
                    Vector2 axis = i == 0 ? q.Center - end : history[i - 1] - history[i];
                    Vector2 side = new Vector2(-axis.Y, axis.X).SafeNormalize(Vector2.UnitY);
                    end += side * (sign * 10f * MathF.Cos((age - i) * .25f) * Math.Min(1f, (i + 1) / 3f));
                }
                Vector2 delta = end - last;
                float length = delta.Length();
                if (length > .01f)
                {
                    int x = i * tex.Width / steps;
                    Rectangle slice = new(x, 0, (i + 1) * tex.Width / steps - x, tex.Height);
                    float weight = 1f - i / (float)steps;
                    Vector2 size = new(length + 1f, width * (.3f + .7f * weight));
                    Main.EntitySpriteDraw(tex, (last + end) * .5f - Main.screenPosition, slice,
                        MedicArtsVfx.Light(tint, fade * strength * weight), delta.ToRotation(),
                        slice.Size() * .5f, size / slice.Size(), SpriteEffects.None);
                }
                last = end;
            }
        }
        if (!skill3)
        {
            Layer("trail_03", Ember, 31, .82f, 0);
            Layer("trail_02", Flame, 26, .92f, 0);
            Layer("trail_01", Peach, 31, .95f, 0);
            return;
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            // In the prefab, the renderer named trail_03 uses material 04 and vice versa.
            Layer("trail_03", Ember, 45, .8f, sign);
            Layer("trail_04", Copper, 34, .65f, sign, 15);
            Layer("trail_02", Flame, 23, .83f, sign);
            Layer("trail_01", Peach, 36, .78f, sign);
        }
    }
}

// The deployed rig has its own ReedAura. Handheld S3 needs a cue between attacks too.
public sealed class ReedFlameAuraLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Wings);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        if (drawInfo.shadow != 0 || player.invis || player.HeldItem.ModItem is not ReedFlameShadowStaff
            || !player.GetModPlayer<ReedFlameShadowStaffPlayer>().S3IsActive()) return;
        Vector2 anchor = drawInfo.Position + player.MountedCenter - player.position - Main.screenPosition;
        float clock = Main.GlobalTimeWrappedHourly * 2f;
        var cache = drawInfo.DrawDataCache;
        void Paint(string material, Vector2 offset, Vector2 size, float opacity, float angle, SpriteEffects flip)
        {
            var tex = ReedFlameVisuals.Original(material);
            cache.Add(new DrawData(tex, anchor + offset, null, Color.White * opacity,
                angle, tex.Size() * .5f, size / tex.Size(), flip));
        }
        var gravity = player.gravDir < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Paint("circle_01", Vector2.UnitY * (player.gravDir * 15), new Vector2(70, 32), .67f, 0f, gravity);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float rise = MathF.Sin(clock + sign) * 4f;
            Vector2 side = new(sign * 18, (rise - 2) * player.gravDir);
            var flip = sign < 0 ? gravity : gravity | SpriteEffects.FlipHorizontally;
            Paint("wine_01", side, new Vector2(42, 48 + rise), .81f, sign * .15f, flip);
            Paint("buff_01", side - Vector2.UnitY * (14 * player.gravDir), new Vector2(18), .9f, 0f, flip);
        }
    }
}

// A local, short-lived flash survives the projectile's final hit. It never deals damage.
internal sealed class ReedFlameFlash : Particle
{
    public override string TexturePath => ReedFlameVisuals.Folder + "hit_head";
    public override SamplerState DrawSamplerState => SamplerState.LinearClamp;
    private bool release, skill3, orb;
    private Vector2 contact;

    internal static void Emit(Projectile q, Vector2 at, bool release = false)
    {
        if (Main.dedServ || ParticleManager.activeParticles.Count >= 1200) return;
        new ReedFlameFlash {
            Position = at, contact = q.Center, Rotation = q.rotation, Lifetime = release ? 12 : 20,
            release = release, skill3 = ReedFlameVisuals.IsSkill3(q), orb = q.ModProjectile is ReedFlameShadowOrb
        }.Spawn();
    }

    public override void Draw()
    {
        float t = MathHelper.Clamp(LifetimeRatio, 0, 1);
        float fade = (1f - t) * (1f - t);
        Color hot = ReedFlameVisuals.Core, orange = ReedFlameVisuals.Flame;
        ReedFlameVisuals.Sprite("star_02_add_ZT", Position, new Vector2(45 + 32 * t), hot, fade * .82f);
        ReedFlameVisuals.Sprite("hit_head", Position, new Vector2(39 + 28 * t), Color.White,
            fade, Rotation + t, additive: false);
        if (release)
        {
            if (!skill3) return;
            for (int sign = -1; sign <= 1; sign += 2)
                ReedFlameVisuals.Sprite(sign < 0 ? "trail_01" : "trail_02", Position,
                    new Vector2(70, 39) * (1f + t), orange, fade * .78f, Rotation + sign * (1.1f + 2 * t));
        }
        else
        {
            float diameter = (skill3 ? 94 : 67) * (1f - fade);
            ReedFlameVisuals.Sprite("circle_05", Position, new Vector2(diameter), orange, fade, Rotation + t);
            ReedFlameVisuals.Sprite("circle_06", Position, new Vector2(diameter * .88f), hot, fade, Rotation - t);
            ReedFlameVisuals.Sprite("smoke_03_ab_ZT", Position - Vector2.UnitY * (t * 16),
                new Vector2(36 + t * 48), new Color(118, 68, 48), fade * .69f, Rotation, additive: false);
        }
        if (orb)
        {
            // _hitEffectOnProjectilePos is separate from the target's _effectsWhenHit.
            ReedFlameVisuals.Sprite("circle_07", contact, new Vector2(51 * (1f - fade)), hot, fade, Rotation);
            ReedFlameVisuals.Sprite("line_02", contact, new Vector2(78, 24), hot, fade, Rotation);
        }
        else if (skill3)
            ReedFlameVisuals.Sprite("line_01", Position, new Vector2(116, 39), hot, fade, Rotation, 2, Time / 4);
    }
}
