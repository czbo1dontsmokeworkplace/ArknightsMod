using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Rangers;

// Flight and VFX reference: Calamity Mod's Barinade Arrow (Azafure, LLC).
// https://github.com/CalamityTeam/CalamityModPublic
public sealed class RangersTideArrow : ModProjectile
{
    internal static readonly Color Mote = new(133, 190, 162);
    private static readonly Color Core = new(204, 235, 199);

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.arrow = true;
        Projectile.penetrate = 1;
        Projectile.tileCollide = true;
        Projectile.extraUpdates = 2;
        Projectile.timeLeft = 300;
    }

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (Main.dedServ)
            return;
        Lighting.AddLight(Projectile.Center, Mote.ToVector3() * .44f);

        if (Projectile.localAI[0]++ == 0)
            EmitDust(Projectile.velocity, 15f, true, 1.2f, 1.6f);

        if (Projectile.timeLeft < 295 && Projectile.timeLeft % 2 == 0 &&
            Vector2.DistanceSquared(Main.player[Projectile.owner].Center, Projectile.Center) < 1400f * 1400f)
        {
            new RangersTideSpark(Projectile.Center - Projectile.velocity * 2f, -Projectile.velocity * .1f).Spawn();
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ)
            return;
        SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
        EmitDust(Projectile.velocity, 8f, false, .9f, 1.2f);
    }

    private void EmitDust(Vector2 velocity, float spread, bool noGravity, float minScale, float maxScale)
    {
        for (int i = 0; i < 6; i++)
        {
            var color = Main.rand.NextBool(3) ? Core : Mote;
            var d = Dust.NewDustPerfect(Projectile.Center, DustID.TintableDustLighted,
                velocity.RotatedByRandom(MathHelper.ToRadians(spread)) * Main.rand.NextFloat(.1f, .6f),
                0, color, Main.rand.NextFloat(minScale, maxScale));
            d.noGravity = noGravity;
            d.noLight = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var texture = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
        var origin = texture.Size() * .5f;
        for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero)
                continue;
            float alpha = (1f - i / (float)Projectile.oldPos.Length) * .46f;
            Main.EntitySpriteDraw(texture, Projectile.oldPos[i] + Projectile.Size * .5f - Main.screenPosition,
                null, Mote * alpha, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null,
            Color.White, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None);
        return false;
    }
}

internal sealed class RangersTideSpark : Particle
{
    public override string TexturePath => "ArknightsMod/Common/Particle/DefaultParticle";
    public override BlendState DrawBlendState => BlendState.Additive;

    public RangersTideSpark() { }

    public RangersTideSpark(Vector2 position, Vector2 velocity)
    {
        Position = position;
        Velocity = velocity;
        Rotation = velocity.ToRotation() + MathHelper.PiOver2;
        Lifetime = 9;
        Scale = 1.5f;
        Color = RangersTideArrow.Mote * .23f;
    }

    public override void Update()
    {
        Scale *= .95f;
        Velocity *= .95f;
        Opacity = 1f - LifetimeRatio * LifetimeRatio * LifetimeRatio;
    }

    public override void Draw()
    {
        Vector2 scale = new Vector2(.5f, 1.6f) * Scale;
        var pos = Position - Main.screenPosition;
        var origin = Texture.Size() * .5f;
        Main.spriteBatch.Draw(Texture, pos, null, Color * Opacity, Rotation, origin, scale, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(Texture, pos, null, Color * Opacity, Rotation, origin, scale * new Vector2(.45f, 1), SpriteEffects.None, 0f);
    }
}
