using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Guard.SilverAsh;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.BladeRoutes;

// SilverAsh rework visuals: slim white slash, white star hits, Truesilver Slash crescent, snow and the snow eagle.
internal static class SilverAshVfx
{
    internal const string EagleTexture = "ArknightsMod/Content/Items/Weapons/Guard/SilverAsh/SilverAshEagle";
    internal const int EagleFrames = 4;
    // Four hand-plotted poses. Separate feather rows give the wing a dark trailing edge.
    internal static void DrawEagle(Projectile p, float size)
    {
        Vector2 center=p.Center-Main.screenPosition;
        Vector2 u=p.rotation.ToRotationVector2()*p.spriteDirection*size*1.45f;
        Vector2 v=new Vector2(-MathF.Sin(p.rotation),MathF.Cos(p.rotation))*size*1.45f;
        void Row(int x,int y,int length,Color tint)
        {
            Vector2 at=center+u*(x+length*.5f)+v*y;
            Main.EntitySpriteDraw(Terraria.GameContent.TextureAssets.MagicPixel.Value,at,
                new Rectangle(0,0,1,1),tint*p.Opacity,p.rotation,new Vector2(.5f),
                new Vector2(length*size*1.45f+.25f,size*1.45f+.4f),SpriteEffects.None);
        }
        Color dark=new(42,57,81), grey=new(130,165,193), white=new(238,251,255);
        int slope=p.frame switch {0=>-2,1=>-1,2=>1,_=>0};
        for(int j=6;j>0;j--)
        {
            Row(-j-3,j*slope+1,9-j,dark);
            Row(-j-2,j*slope,8-j,grey);
        }
        Row(-10,2,9,dark); Row(-10,1,8,grey); Row(-8,0,13,dark);
        Row(-5,-1,13,white);Row(-5,0,12,grey);Row(-3,1,9,white);Row(-1,2,5,dark);
        Row(4,-4,4,dark);Row(3,-3,6,white);Row(3,-2,7,white);
        Row(7,-2,1,dark);Row(9,-2,3,new Color(255,180,58));Row(11,-1,1,Color.Gold);
        for(int i=0;i<7;i++)
        {
            int y=i*slope;
            Row(-i-5,y,9-i,dark);
            Row(-i-3,y,7-i,i<4?white:grey);
            Row(-i-4,y-1,7-i,i<5?white:dark);
        }
    }
    internal static readonly Color Silver = new(150, 195, 240);
    internal static readonly Color Ice = new(110, 225, 255);

    internal static bool S1(Player p) { var s = p.GetModPlayer<WeaponPlayer>(); return s.SkillActive && s.Skill == 0; }
    internal static bool S2(Player p) => p.GetModPlayer<yinhui2player>().yinhui2;
    internal static bool S3(Player p) { var s = p.GetModPlayer<WeaponPlayer>(); return s.SkillActive && s.Skill == 2; }

    // The perch the eagle circles around; the attacking eagle launches from here.
    internal static Vector2 EaglePerch(Player player)
    {
        return player.MountedCenter + new Vector2(48*player.direction,-56*player.gravDir);
    }

    internal static void DrawSlash(Vector2[] tips, Vector2 center, float scale, bool strong)
    {
        if (tips[^1] == tips[^2]) return;
        var outer = new Vector2[tips.Length];
        var inner = new Vector2[tips.Length];
        for (int i = 0; i < tips.Length; i++) { outer[i] = center + tips[i] * 1.12f; inner[i] = center + tips[i] * 1.1f; }
        float w = strong ? 1.6f : 1f;
        OperatorReworkVfx.Strip(outer, t => 11f * scale * w * MathF.Pow(1 - t, .6f), t => Silver * (.55f * (1 - t)));
        OperatorReworkVfx.Strip(inner, t => 3.2f * scale * w * (1 - t), t => Color.White * ((strong ? 1f : .9f) * (1 - t * .9f)));
    }

    internal static void Hit(NPC target, Vector2 from, bool strong, bool truesilver)
    {
        if (Main.dedServ) return;
        Vector2 dir = (target.Center - from).SafeNormalize(Vector2.UnitX);
        Vector2 at = target.Center - dir * Math.Min(target.width * .3f, 18);
        float k = strong ? 1.5f : truesilver ? 1.3f : 1f;
        OperatorReworkVfx.Spawn(RfxKind.Star, at, Vector2.Zero, new Vector2(12, 48) * k, Color.White, 10, Main.rand.NextFloat(-.2f, .2f), 1, 1.03f);
        OperatorReworkVfx.Spawn(RfxKind.Bloom, at, Vector2.Zero, new Vector2(38) * k, Silver * .8f, 8);
        int shards = Main.rand.Next(4, 7) + (strong ? 3 : 0);
        for (int i = 0; i < shards; i++)
        {
            Vector2 v = dir.RotatedByRandom(1.2f) * Main.rand.NextFloat(2.5f, 6f);
            float s = Main.rand.NextFloat(3f, 6f);
            OperatorReworkVfx.Spawn(RfxKind.Shard, at, v, new Vector2(s), Color.Lerp(Color.White, Silver, Main.rand.NextFloat(.5f)),
                Main.rand.Next(12, 20), Main.rand.NextFloat(6.28f), .9f, .97f, Main.rand.NextFloat(-.3f, .3f));
        }
        if (strong)
            OperatorReworkVfx.Spawn(RfxKind.Ring, at, Vector2.Zero, new Vector2(30), Color.White * .85f, 12, 0, 1, 1.13f);
        if (truesilver)
        {
            // Big white bloom where the crescent connects.
            OperatorReworkVfx.Spawn(RfxKind.Bloom, at, Vector2.Zero, new Vector2(92), Color.White * .9f, 10, 0, 1, 1.04f);
            OperatorReworkVfx.Spawn(RfxKind.Ring, at, Vector2.Zero, new Vector2(40), Ice * .9f, 14, 0, 1, 1.1f);
        }
    }
    internal static void BirdHit(Vector2 at)
    {
        if (Main.dedServ) return;
        OperatorReworkVfx.Spawn(RfxKind.Star, at, Vector2.Zero, new Vector2(10, 38), new Color(200, 245, 255), 9);
        OperatorReworkVfx.Spawn(RfxKind.Bloom, at, Vector2.Zero, new Vector2(46), Ice * .8f, 8);
        for (int i = 0; i < 6; i++)
            OperatorReworkVfx.Spawn(RfxKind.Flake, at, Main.rand.NextVector2Circular(4, 4), new Vector2(4), Color.White, 18,
                Main.rand.NextFloat(6.28f), .9f, .97f, .1f);
    }
    internal static void TruesilverStart(Player player)
    {
        if (Main.dedServ) return;
        OperatorReworkVfx.ScreenFlash(.6f, 4, Color.White);
        OperatorReworkVfx.Spawn(RfxKind.Ring, player.MountedCenter, Vector2.Zero, new Vector2(60), Color.White, 18, 0, 1, 1.12f);
        OperatorReworkVfx.Spawn(RfxKind.Bloom, player.MountedCenter, Vector2.Zero, new Vector2(140), Ice * .7f, 14);
        for (int i = 0; i < 24; i++)
            OperatorReworkVfx.Spawn(RfxKind.Flake, player.MountedCenter, Main.rand.NextVector2CircularEdge(7, 7) * Main.rand.NextFloat(.4f, 1),
                new Vector2(Main.rand.NextFloat(3, 6)), Color.White, Main.rand.Next(30, 50), Main.rand.NextFloat(6.28f), .93f, 1, .05f, .02f);
    }
    internal static void IceArmor(Player player, bool on)
    {
        if (Main.dedServ) return;
        Vector2 c = player.MountedCenter;
        OperatorReworkVfx.Spawn(RfxKind.Ring, c, Vector2.Zero, new Vector2(44, 64), new Color(170, 220, 255), 16, 0, 1, 1.08f);
        for (int i = 0; i < 16; i++)
        {
            Vector2 v = Main.rand.NextVector2CircularEdge(5, 6) * Main.rand.NextFloat(.5f, 1);
            OperatorReworkVfx.Spawn(on ? RfxKind.Flake : RfxKind.Shard, c + Main.rand.NextVector2Circular(14, 22), v,
                new Vector2(Main.rand.NextFloat(3, 6)), new Color(200, 235, 255), Main.rand.Next(18, 30),
                Main.rand.NextFloat(6.28f), .92f, .98f, Main.rand.NextFloat(-.25f, .25f), on ? 0 : .22f);
        }
    }
    // Truesilver Slash crescent synced to the swing: revealed while the cane sweeps, then fades.
    internal static void Crescent(Player player, float start, float sweep, float radius, int life)
    {
        OperatorReworkVfx.Crescent(player.MountedCenter, radius, start, sweep, 30f, Ice * .62f, Color.White * .95f, life, player.whoAmI);
        OperatorReworkVfx.Crescent(player.MountedCenter, radius * .86f, start, sweep, 14f, new Color(190, 240, 255) * .45f,
            Color.White * .5f, life, player.whoAmI);
    }
}

// Visual-only companion: the snow eagle circling above SilverAsh while the cane is held.
public sealed class SilverAshEagle : ModProjectile
{
    public override string Texture => SilverAshVfx.EagleTexture;
    private bool armorWas;
    public override void SetStaticDefaults() => Main.projFrames[Type] = SilverAshVfx.EagleFrames;
    public override void SetDefaults()
    {
        Projectile.width = 30; Projectile.height = 24; Projectile.friendly = false; Projectile.hostile = false;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.penetrate = -1; Projectile.timeLeft = 30;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.HeldItem.type != ModContent.ItemType<SilverAshWeapon>()) { Projectile.Kill(); return; }
        Projectile.timeLeft = 2;
        Vector2 perch = SilverAshVfx.EaglePerch(player);
        Vector2 old = Projectile.Center;
        Projectile.Center = perch;
        Vector2 motion = Projectile.Center - old;
        Projectile.spriteDirection=player.direction;
        Projectile.rotation = Math.Clamp(motion.Y * .05f * Projectile.spriteDirection, -.4f, .4f);
        if (++Projectile.frameCounter >= 6) { Projectile.frameCounter = 0; Projectile.frame = (Projectile.frame + 1) % SilverAshVfx.EagleFrames; }
        bool diving = player.ownedProjectileCounts[ModContent.ProjectileType<SilverAshMacaw>()] > 0;
        Projectile.Opacity = MathHelper.Lerp(Projectile.Opacity, diving ? 0f : 1f, .2f);
        if (Main.dedServ) return;
        bool armor = SilverAshVfx.S2(player);
        if (armor)
        {
            if (Main.rand.NextBool(5))
            {
                float a = Main.rand.NextFloat(6.28f);
                OperatorReworkVfx.Spawn(RfxKind.Flake, player.Bottom + new Vector2(MathF.Cos(a) * 22, -4 + MathF.Sin(a) * 5),
                    new Vector2(0, -Main.rand.NextFloat(.4f, 1f)), new Vector2(Main.rand.NextFloat(2.5f, 4.5f)), new Color(200, 235, 255) * .9f,
                    Main.rand.Next(26, 40), a, .98f, 1, .05f, fadeIn: true);
            }
        }
        armorWas = armor;
        if (SilverAshVfx.S3(player) && Projectile.owner == Main.myPlayer)
            for (int i = 0; i < 2; i++)
                OperatorReworkVfx.Spawn(RfxKind.Flake, player.Center + new Vector2(Main.rand.NextFloat(-420, 420), Main.rand.NextFloat(-300, -120)),
                    new Vector2(Main.rand.NextFloat(-.6f, .2f), Main.rand.NextFloat(1f, 2.2f)), new Vector2(Main.rand.NextFloat(2.5f, 5f)),
                    Color.White * .85f, Main.rand.Next(110, 160), Main.rand.NextFloat(6.28f), 1, 1, Main.rand.NextFloat(-.05f, .05f), fadeIn: true);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Player player = Main.player[Projectile.owner];
        if (SilverAshVfx.S2(player))
        {
            // Ice armour: pale translucent shell hugging the body.
            float pulse = .8f + .2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f);
            Texture2D glow = OperatorReworkVfx.Tex("ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle");
            Texture2D ring = OperatorReworkVfx.Tex("ArknightsMod/Content/Textures/ShpcEnergy/BloomRing");
            Vector2 c = player.MountedCenter - Main.screenPosition;
            Main.spriteBatch.Draw(glow, c, null, new Color(150, 210, 255, 0) * (.22f * pulse), 0, glow.Size() * .5f,
                new Vector2(44f / glow.Width, 66f / glow.Height), SpriteEffects.None, 0);
            Main.spriteBatch.Draw(ring, c, null, new Color(190, 235, 255, 0) * (.35f * pulse), 0, ring.Size() * .5f,
                new Vector2(42f / ring.Width, 62f / ring.Height), SpriteEffects.None, 0);
        }
        if (Projectile.Opacity < .02f) return false;
        SilverAshVfx.DrawEagle(Projectile,.92f);
        return false;
    }
}
