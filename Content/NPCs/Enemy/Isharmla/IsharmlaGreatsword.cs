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
    // The three original 1x4 melee swing sheets have a broad body at frame
    // zero and a separate luminous rim at frame three.
    internal const int DeepWakeSheet = ProjectileID.NightsEdge;
    internal const int BladeBodySheet = ProjectileID.Excalibur;
    internal const int BladeEdgeSheet = ProjectileID.TerraBlade2;
    public override string Texture => $"Terraria/Images/Projectile_{BladeBodySheet}";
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
        if (Projectile.localAI[0] >= Projectile.ai[1]) Projectile.Kill();
    }

    internal static float SlashOpacity(float progress) =>
        IsharmlaRules.Smooth(progress / .30f) * IsharmlaRules.Smooth((1f - progress) / .42f);

    private static Texture2D SlashSheet(int type)
    {
        if (!TextureAssets.Projectile[type].IsLoaded) Main.instance.LoadProjectile(type);
        return TextureAssets.Projectile[type].Value;
    }

    private static void Layer(Texture2D sheet, int row, Vector2 at, float turn, float radius, SpriteEffects flip, Color tint)
    {
        int frameHeight = sheet.Height / 4;
        var frame = new Rectangle(0, row * frameHeight, sheet.Width, frameHeight);
        Main.EntitySpriteDraw(sheet, at, frame, tint, turn, frame.Size() * .5f, radius * 2f / sheet.Width, flip);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Player owner = Main.player[Projectile.owner];
        float side = Projectile.ai[0] * owner.gravDir;
        float progress = MathHelper.Clamp(Projectile.localAI[0] / Projectile.ai[1], 0f, 1f);
        float opacity = SlashOpacity(progress);
        if (opacity < .005f) return false;
        SpriteEffects flip = side < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        float turn = owner.itemRotation + (Projectile.ai[0] < 0 ? MathHelper.Pi : 0) - MathHelper.PiOver4 * side;
        Vector2 at = Projectile.Center - Main.screenPosition;
        float radius = MathHelper.Lerp(60f, 73f, IsharmlaRules.Smooth(progress / .62f))
            * owner.GetAdjustedItemScale(owner.HeldItem);
        var wake = SlashSheet(DeepWakeSheet);
        var body = SlashSheet(BladeBodySheet);
        var rim = SlashSheet(BladeEdgeSheet);
        Color deep = new(28, 67, 128), water = new(67, 181, 246), edge = new(202, 244, 255);
        // Night's Edge is the soft trailing shadow. Excalibur carries the broad
        // sweep and its inner rim. Terra Blade supplies the bright leading edge.
        Layer(wake, 0, at, turn - side * MathHelper.Lerp(.48f, .15f, progress),
            radius * .97f, flip, deep * (.78f * opacity));
        Layer(body, 0, at, turn, radius, flip, water * (.86f * opacity));
        Layer(body, 3, at, turn - side * .06f, radius * .81f, flip, water * (.39f * opacity));
        Layer(body, 3, at, turn - side * .025f, radius * .99f, flip, water * (.64f * opacity));
        Layer(rim, 3, at, turn, radius, flip, edge * (.78f * opacity));

        // Sparse edge glints only, with the same sweep and opacity as the sheets.
        Texture2D glow = IsharmlaVisuals.Glow;
        for (int i = 0; i < 6; i++)
        {
            float along = i / 6f, angle = turn + side * (.59f - along * .93f);
            Vector2 position = at + angle.ToRotationVector2() * radius * (.94f + .04f * along);
            Main.EntitySpriteDraw(glow, position, null, edge * (opacity * (.60f - .34f * along)), angle + MathHelper.PiOver2,
                glow.Size() * .5f, new Vector2(15f - along * 6f, 5f - along * 2f) / glow.Width, SpriteEffects.None);
        }
        return false;
    }
}


public sealed class TideCutterDisk : ModProjectile
{
    public override string Texture => Isharmla.Root + "TideCutterDisk";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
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
        for (int i = Projectile.oldPos.Length - 1; i >= 1; i -= 2)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            float s = 1f - i / (float)Projectile.oldPos.Length;
            Main.EntitySpriteDraw(art, Projectile.oldPos[i] + center - Main.screenPosition, null,
                IsharmlaVisuals.Cyan * (.24f * s * fade), Projectile.oldRot[i], origin, .78f + .20f * s, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(art, Projectile.Center - Main.screenPosition, null, Color.White * fade,
            Projectile.rotation, origin, 1f, SpriteEffects.None);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) TidalParticles.Burst(Projectile.Center, 9);
    }
}

