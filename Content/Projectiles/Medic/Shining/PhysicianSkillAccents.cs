using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Medic.Shining;
using ArknightsMod.Content.Items.Weapons.Medic.Sussurro;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic;

// The synchronized controller owns activation, slot changes and cancellation.
// All sprites below are original _MainTex images from the matching skill prefabs.
public sealed class PhysicianSkillAccents : GlobalProjectile
{
    internal const string Root = "ArknightsMod/Content/Textures/MedicVfx/Original/Skills/";
    private static readonly Dictionary<string, Texture2D> Textures = [];
    private static readonly string[] Stones = ["stone_02", "stone_03", "stone_05", "stone_04"];

    public override void Unload() => Textures.Clear();

    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
        => entity.ModProjectile is ManagedSkillBodyController;

    public override void PostDraw(Projectile projectile, Color lightColor)
    {
        if (Main.dedServ || !Main.player.IndexInRange(projectile.owner)) return;
        Player owner = Main.player[projectile.owner];
        if (!owner.active || owner.dead || owner.HeldItem.type != (int)projectile.ai[0]) return;
        int slot = (int)projectile.ai[1];
        float time = Main.GlobalTimeWrappedHourly;
        Vector2 up = -Vector2.UnitY * owner.gravDir;
        if (owner.HeldItem.ModItem is SussurroStaff && slot is 0 or 1)
            DrawTreatment(projectile.Center, up, time, slot == 1);
        else if (owner.HeldItem.ModItem is ShiningStaff && slot is 0 or 2)
            DrawCreed(projectile.Center, up, time, slot == 2);
    }

    private static Texture2D Get(string name)
    {
        if (!Textures.TryGetValue(name, out Texture2D texture))
            Textures[name] = texture = Arts.MedicArtsVfx.Texture(Root + name);
        return texture;
    }

    private static void Sprite(string name, Vector2 center, Vector2 size, Color tint, float opacity,
        float angle = 0f, bool solid = false, Rectangle? source = null)
    {
        Texture2D texture = Get(name);
        Rectangle frame = source ?? texture.Bounds;
        if (!solid) tint.A = 0;
        Main.EntitySpriteDraw(texture, center - Main.screenPosition, frame, tint * opacity, angle,
            frame.Size() * .5f, size / frame.Size(), SpriteEffects.None);
    }

    private static void DrawTreatment(Vector2 center, Vector2 up, float time, bool deep)
    {
        Color emerald = new(36, 255, 155);
        Sprite("star_02", center, new Vector2(46, 64), emerald, .25f);
        if (!deep)
        {
            // common_ignite_support: huoyan uses a 4 by 4 sheet over 0.75 seconds.
            int frame = (int)(time / .75f * 16) % 16;
            Sprite("fire_01", center - up * 9f, new Vector2(45f), new Color(0, 255, 12), .33f,
                source: new Rectangle(frame % 4 * 64, frame / 4 * 64, 64, 64));
            Sprite("trail_01", center, new Vector2(52f, 31f), emerald, .28f, time * 2f);
            Sprite("trail_02", center, new Vector2(48f, 36f), Color.Honeydew, .54f, time * 2f + MathF.PI);
        }
        // susuro_skill_02_buff: 7.5 trails/s with 0.8 s lifetime.
        int count = deep ? 6 : 3;
        for (int i = 0; i < count; i++)
        {
            float phase = (time * (deep ? 1.25f : .75f) + i / (float)count) % 1f;
            float fade = MathF.Sin(phase * MathF.PI);
            float angle = phase * 3f + i * 2.4f;
            Vector2 point = center + Vector2.UnitX * (MathF.Cos(angle) * 20f) + up * (phase * 51f - 24f);
            Sprite(deep ? "star_10" : "star_01", point, new Vector2(deep ? 10 : 7), Color.Honeydew, fade * .78f, angle);
            if (!deep) continue;
            Vector2 tangent = (up * 51f - Vector2.UnitX * (60f * MathF.Sin(angle))).SafeNormalize(up);
            Sprite("trail_08", point - tangent * 11f, new Vector2(25f, 15f), emerald, fade * .88f, tangent.ToRotation());
            Sprite("star_12", point, new Vector2(12f), emerald, fade * .65f);
        }
    }

    private static void DrawCreed(Vector2 center, Vector2 up, float time, bool field)
    {
        Color gold = new(255, 174, 78);
        Vector2 feet = center - up * 19f;
        if (field)
        {
            // This adaptation grants protection to the wearer alone.
            Sprite("ray_06", feet, new Vector2(86f, 22f), gold, .65f);
            Sprite("trail_41", center, new Vector2(56f), Color.White, .53f, time * 2f);
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                float drift = MathF.Sin(time * 2.8f + i * 1.6f);
                Vector2 stone = center + new Vector2(side * (20f + drift * 2f), 0)
                    + up * ((i < 2 ? -10f : 9f) + drift * 3f);
                Sprite(Stones[i], stone, new Vector2(15f, 19f), Color.White, .92f, drift * .2f, solid: true);
                Sprite("star_36", stone, new Vector2(14f), Color.White, .55f + .25f * drift);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            float phase = (time + i * .2f) % 1f;
            float fade = MathF.Sin(phase * MathF.PI);
            Vector2 ray = feet + Vector2.UnitX * ((i - 2) * (field ? 15f : 8f)) + up * (phase * 32f);
            Sprite("trail_15", ray, new Vector2(30f, 6f), gold, fade * .6f, up.ToRotation());
            Sprite(field ? "star_01" : "star_36", ray, new Vector2(11f), Color.Wheat, fade * .85f);
            if (!field) Sprite("trail_08", ray, new Vector2(26f, 13f), gold, fade * .8f, up.ToRotation());
        }
    }

    internal static void DrawBarrier(Vector2 center, float charge, float flash, float rotation, float diameter)
    {
        charge = MathHelper.Clamp(charge, 0, 1);
        flash = MathHelper.Clamp(flash, 0, 1);
        // Crop the two opaque-edged source maps to the shield disc. Each strip
        // samples its own original UVs. ray_34 supplies the actual rim sprite.
        Texture2D facets = Get("flow_184_1"), lights = Get("flow_27");
        Color honey = new Color(255, 240, 122, 0) * (.14f + charge * .14f + flash * .4f);
        Color glints = new Color(246, 130, 110, 0) * (.25f + charge * .4f);
        float scale = diameter * .89f / facets.Width;
        for (int y = 0; y < facets.Height; y += 4)
        {
            float v = (y + 2f) / facets.Height * 2f - 1f;
            int pad = (int)(facets.Width * .5f * (1f - MathF.Sqrt(1f - v * v)));
            Rectangle crop = new(pad, y, facets.Width - pad * 2, 4);
            Vector2 origin = facets.Size() * .5f - crop.TopLeft();
            Main.EntitySpriteDraw(facets, center - Main.screenPosition, crop, honey, rotation * .35f, origin, scale, SpriteEffects.None);
            Main.EntitySpriteDraw(lights, center - Main.screenPosition, crop, glints, -rotation, origin, scale, SpriteEffects.None);
        }
        Sprite("ray_34", center, new Vector2(diameter * 1.04f), new Color(90, 131, 255), .8f + charge);
        Sprite("ray_34", center, new Vector2(diameter), Color.Lerp(new Color(255, 139, 49), Color.White, flash), 1f + charge);
        if (flash > .01f)
            Sprite("ray_34", center, new Vector2(diameter * (1f - flash * .45f)), Color.White, flash * 2f);
    }
}
