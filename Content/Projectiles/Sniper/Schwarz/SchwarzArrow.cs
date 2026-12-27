using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Assets.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Players;

namespace ArknightsMod.Content.Projectiles.Sniper.Schwarz
{
    public class SchwarzArrow : ModProjectile
    {
        private const float TrailHalfWidth = 55f;

        Player player => Main.player[Projectile.owner];

        public override void Load()
{  }

        public override void Unload() {  }

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Projectile.type] = 15;
            ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 10;
            Projectile.timeLeft = 300;
            Projectile.aiStyle = -1;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.arrow = true;
            Projectile.friendly = true;
        }

        public override bool PreDraw(ref Color lightColor)
{ return true; }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 dir  = Projectile.velocity.SafeNormalize(Vector2.Zero);
            Vector2 head = Projectile.Center + dir * 120f;
            Vector2 tail = Projectile.Center - dir * 6f;
            float t = 0f;
            if (Collision.CheckAABBvLineCollision(
                    targetHitbox.TopLeft(), targetHitbox.Size(),
                    tail, head, 4f, ref t))
                return true;
            return null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            var modPlayer = Main.LocalPlayer.GetModPlayer<WeaponPlayer>();
            if (Main.myPlayer == player.whoAmI) {
                if (modPlayer.SkillActive == true){
                    if (modPlayer.Skill == 0 && Main.rand.NextFloat() < 0.8f) {
                        target.AddBuff(36, 300);
                    }
                    else if (modPlayer.Skill == 1 && Main.rand.NextFloat() < 0.5f) {
                        target.AddBuff(36, 300);
                    }
                    else if (modPlayer.Skill == 2 ) {
                        target.AddBuff(36, 300);
                    }
                }
                else {
                    if (Main.rand.NextFloat() < 0.2f)
					    target.AddBuff(36, 300);
                }
			}
        }

        public override void AI()
{ Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2; if (!Main.dedServ && Main.rand.NextBool(3)) Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Smoke); }
    }

    public class TrailShard : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.timeLeft = 45;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.friendly = false;
            Projectile.hostile = false;
        }

        public override void AI()
        {
            Projectile.velocity *= 0.88f;
            Projectile.velocity.Y += 0.08f;
            Projectile.alpha += 5;
            Projectile.rotation += Projectile.ai[0] == 0f ? 0.12f : -0.12f;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Projectile.alpha >= 255)
                return false;

            Texture2D tex = TextureAssets.MagicPixel.Value;
            Color color = Projectile.ai[0] == 0f ? Color.White : Color.Black;
            float alpha = 1f - Projectile.alpha / 255f;

            float w = Projectile.localAI[0];
            float h = Projectile.localAI[1];

            Main.spriteBatch.Draw(
                tex,
                Projectile.Center - Main.screenPosition,
                new Rectangle(0, 0, 1, 1),
                color * alpha,
                Projectile.rotation,
                new Vector2(0.5f, 0.5f),
                new Vector2(w, h),
                SpriteEffects.None,
                0f
            );

            Main.spriteBatch.Draw(
                tex,
                Projectile.Center - Main.screenPosition,
                new Rectangle(0, 0, 1, 1),
                color * (alpha * 0.6f),
                Projectile.rotation + MathHelper.PiOver4,
                new Vector2(0.5f, 0.5f),
                new Vector2(w * 0.6f, h * 0.6f),
                SpriteEffects.None,
                0f
            );

            return false;
        }
    }
}
