using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class TideGreatswordArc : ModProjectile
{
    private bool wakeReleased;
    public override string Texture => "ArknightsMod/Assets/null";
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.timeLeft = 150;
        Projectile.netImportant = true;
    }

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.HeldItem.type != ModContent.ItemType<AbyssalSpine>() ||
            Projectile.ai[0] == 0 || Projectile.ai[1] < 1f)
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = owner.MountedCenter + new Vector2(0, owner.gfxOffY);
        Projectile.localAI[0]++;
        if (!Main.dedServ && !wakeReleased && Projectile.localAI[0] >= Projectile.ai[1] * .78f)
        {
            wakeReleased = true;
            TideBladeLight.LeaveWake(Projectile.Center, Bearing(owner), Radius(owner), Projectile.ai[0] * owner.gravDir);
        }
        if (Projectile.localAI[0] >= Projectile.ai[1]) Projectile.Kill();
    }

    // The native swing sheet has its hilt at the lower left. Move with its actual rotation,
    // including the reflected sprite when facing left and when gravity is reversed.
    private float Bearing(Player owner) => owner.itemRotation + (Projectile.ai[0] < 0 ? MathHelper.Pi : 0)
        - MathHelper.PiOver4 * Projectile.ai[0] * owner.gravDir;

    private static float Radius(Player owner) => 132f * owner.GetAdjustedItemScale(owner.HeldItem);

    internal static float SlashOpacity(float progress) =>
        IsharmlaRules.Smooth(progress / .30f) * IsharmlaRules.Smooth((1f - progress) / .42f);

    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.ai[1] <= 0) return false;
        Player owner = Main.player[Projectile.owner];
        float progress = MathHelper.Clamp(Projectile.localAI[0] / Projectile.ai[1], 0f, 1f);
        float opacity = SlashOpacity(progress);
        if (opacity > .005f)
            TideBladeLight.Swing(Projectile.Center, Bearing(owner), Projectile.ai[0] * owner.gravDir,
                progress, Radius(owner), opacity);
        return false;
    }
}

public sealed class TideCutterDisk : ModProjectile
{
    public override string Texture => Isharmla.Root + "TideCutterDisk";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 13;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 52;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = true; Projectile.ignoreWater = true; Projectile.penetrate = 5;
        Projectile.timeLeft = 88; Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = 15;
    }

    public override void AI()
    {
        Projectile.rotation += Projectile.velocity.X < 0 ? -.28f : .28f;
        if (Projectile.velocity.LengthSquared() < 24 * 24 && Projectile.timeLeft > 32) Projectile.velocity *= 1.012f;
        if (Projectile.timeLeft < 24) Projectile.velocity *= .98f;
        if (!Main.dedServ && Projectile.timeLeft % 4 == 0)
        {
            TidalParticles.Emit(TideParticle.Droplet, Projectile.Center, -Projectile.velocity * .095f,
                new Vector2(6, 3), IsharmlaVisuals.Cyan, 22, Projectile.rotation);
            Lighting.AddLight(Projectile.Center, .06f, .25f, .33f);
        }
    }

    // Only the solid hub collides with terrain. The outer fins keep their full swept NPC hitbox.
    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
    {
        width = height = 22;
        return true;
    }

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox)
    {
        // Match the circular blade, with a swept core so small targets cannot slip between frames.
        Vector2 at = Projectile.Center;
        Vector2 nearest = Vector2.Clamp(at, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        if (Vector2.DistanceSquared(at, nearest) <= 24f * 24f) return true;
        float along = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            at - Projectile.velocity, at, 34f, ref along);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D art = TextureAssets.Projectile[Type].Value;
        Vector2 origin = art.Size() * .5f, center = Projectile.Size * .5f;
        float fade = MathHelper.Clamp(Projectile.timeLeft / 12f, .35f, 1f);
        TideBladeLight.Disk(Projectile, fade);
        for (int i = 6; i >= 1; i -= 2)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            float s = 1f - i / (float)Projectile.oldPos.Length;
            Main.EntitySpriteDraw(art, Projectile.oldPos[i] + center - Main.screenPosition, null,
                IsharmlaVisuals.Cyan * (.14f * s * fade), Projectile.oldRot[i], origin, .78f + .20f * s, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(art, Projectile.Center - Main.screenPosition, null, Color.White * fade,
            Projectile.rotation, origin, 1f, SpriteEffects.None);
        StrikeLight.Star(Projectile.Center, 19f, Projectile.rotation, new Color(54, 231, 255), fade);
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone > 0)
            TideBladeLight.Hit(target, Projectile.Center, Projectile.velocity, false, hit.Crit);
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        if (timeLeft > 0) TideBladeLight.Shatter(Projectile.Center, Projectile.oldVelocity);
        TidalParticles.Burst(Projectile.Center, 9);
    }
}

