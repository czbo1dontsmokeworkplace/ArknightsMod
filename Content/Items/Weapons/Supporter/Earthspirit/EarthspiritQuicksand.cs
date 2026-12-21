using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Projectiles;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Earthspirit;

public sealed class EarthspiritQuicksand : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetDefaults()
    {
        Projectile.width = 640;
        Projectile.height = 480;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 3;
    }

    public override bool? CanDamage() => false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        WeaponPlayer w = owner.GetModPlayer<WeaponPlayer>();
        if (!owner.active || owner.dead || owner.HeldItem.ModItem is not EarthspiritWand
            || (Projectile.owner == Main.myPlayer && (!w.SkillActive || w.Skill != 1)))
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = owner.Center;
        Projectile.timeLeft = 3;
        if ((int)Projectile.localAI[0]++ % 84 != 0) return;
        NPC nearest = null;
        float best = float.MaxValue;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy() || !npc.Hitbox.Intersects(Projectile.Hitbox)) continue;
            if (Main.netMode != NetmodeID.MultiplayerClient && !npc.boss && npc.realLife < 0)
                npc.AddBuff(ModContent.BuffType<PassengerCurrentSlow>(), 30);
            float distance = npc.DistanceSQ(Projectile.Center);
            if (distance < best) { nearest = npc; best = distance; }
        }
        if (nearest != null && Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), owner.Center,
                (nearest.Center - owner.Center).SafeNormalize(Vector2.UnitX) * 12f,
                ModContent.ProjectileType<EarthspiritBolt>(), Projectile.damage, 1f, Projectile.owner, 1f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float t = Projectile.localAI[0];
        float wave = t % 84 / 84f;
        OperatorStroke.Ring(Projectile.Center, 320 * wave, Color.IndianRed, .46f * (1 - wave), .75f);
        for (int i = 0; i < 88; i++)
        {
            float x = (i * 137 + t * (1 + i % 4 * .4f)) % 640;
            float y = (i * 31) % 440 + 20;
            Vector2 a = Projectile.position + new Vector2(x, y + 16 * MathF.Sin(i + t * .04f));
            float fade = MathF.Sin(x * MathHelper.Pi / 640);
            EarthspiritBolt.Streak(a, .1f * MathF.Cos(i + t * .04f), 34, 8, new Color(70, 60, 66) * (.29f * fade));
            OperatorStroke.Line(a, a + Vector2.UnitX * 15, Color.IndianRed, 1.4f, .6f * fade);
        }
        return false;
    }
}

public sealed class EarthspiritBolt : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.timeLeft = 100;
        Projectile.ignoreWater = true;
    }
    public override void AI()
    {
        Projectile.tileCollide = Projectile.ai[0] == 0;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, -Projectile.velocity * .1f, 70, Color.Black, .8f).noGravity = true;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        OperatorStroke.Flash(Projectile.Center, Color.IndianRed, 18);
        if (!Main.dedServ)
            for (int i = 0; i < 12; i++)
                Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Main.rand.NextVector2Circular(2, 2), 20,
                    Color.Black, 1.2f).noGravity = true;
    }
    internal static void Streak(Vector2 p, float angle, float length, float width, Color color)
        => Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, p - Main.screenPosition, new Rectangle(0,0,1,1),
            color, angle, new Vector2(1f,.5f), new Vector2(length,width), SpriteEffects.None);
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 c = Projectile.Center;
        Streak(c, Projectile.rotation, 40, 9, new Color(29, 26, 34));
        Streak(c, Projectile.rotation, 53, 3, new Color(91, 84, 92));
        OperatorStroke.Prism(c - Projectile.velocity * 3f, c, Projectile.ai[0] == 1 ? Color.IndianRed : Color.Silver, 5f, .72f);
        return false;
    }
}
