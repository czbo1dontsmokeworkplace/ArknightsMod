using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Developer.DesertEaglePort;

internal static class DesertEagleSupport
{
    internal static Vector2 Aim(Player p) => p.whoAmI == Main.myPlayer && !Main.dedServ
        ? Main.MouseWorld : p.Center + p.itemRotation.ToRotationVector2() * p.direction * 100f;

    internal static void Shake(Player owner, Vector2 position, float strength)
    {
        if (Main.dedServ || owner.whoAmI != Main.myPlayer) return;
        var shake = owner.GetModPlayer<DesertEagleCamera>();
        float distance = Vector2.Distance(owner.Center, position);
        shake.Power = Math.Max(shake.Power, strength * Utils.GetLerpValue(1800f, 180f, distance, true));
    }

    internal static bool CircularHitboxCollision(Vector2 center, float radius, Rectangle target)
    {
        var closest = Vector2.Clamp(center, target.TopLeft(), target.BottomRight());
        return Vector2.DistanceSquared(center, closest) <= radius * radius;
    }

    internal static void DrawAfterimagesCentered(Projectile p, int mode, Color lighting, int increment)
    {
        var t = TextureAssets.Projectile[p.type].Value;
        SpriteEffects flip = p.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Color color = p.GetAlpha(lighting);
        for (int i = 0; i < p.oldPos.Length; i += increment)
        {
            float opacity = (p.oldPos.Length - i) / (float)p.oldPos.Length;
            if (p.oldPos[i] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(t, p.oldPos[i] + p.Size * .5f - Main.screenPosition + new Vector2(0, p.gfxOffY),
                null, color * opacity, p.rotation, t.Size() * .5f, p.scale, flip);
        }
    }

    internal static void SpawnLifeStealProjectile(this Player player, NPC target, Projectile source, int type, int amount)
    {
        if (target.friendly || !target.canGhostHeal || target.lifeMax <= 5 || player.moonLeech || player.lifeSteal <= 0f
            || source.owner != Main.myPlayer) return;
        amount = Math.Min(100, Math.Min(amount, player.statLifeMax2 - player.statLife));
        if (amount <= 0) return;
        player.lifeSteal -= amount;
        Projectile.NewProjectile(source.GetSource_FromThis(), source.Center, Vector2.Zero, type, 0, 0f,
            source.owner, player.whoAmI, amount);
    }

    // From Calamity's CleanHoldStyle with the input and sprite offsets used by RR.
    internal static void CleanHoldStyle(Player p, float rotation, Vector2 position, Vector2 size, Vector2 origin)
    {
        origin.X *= p.direction;
        origin.Y *= p.gravDir;
        p.itemRotation = p.direction < 0 ? rotation + MathHelper.Pi : rotation;
        Vector2 anchor = p.itemRotation.ToRotationVector2() * (size.X / -2f - 10f) * p.direction
            - origin.RotatedBy(p.itemRotation);
        int frame = p.bodyFrame.Height > 0 ? p.bodyFrame.Y / p.bodyFrame.Height : 0;
        p.itemLocation = position + anchor - new Vector2(0, size.Y * .5f +
            ((frame is > 6 and < 10 or > 13 and < 17) ? 2 : 0));
    }
}

internal sealed class DesertEagleTransfusionTrail : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bullet;
    public override bool PreDraw(ref Color lightColor) => false;
    public override bool? CanDamage() => false;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.MaxUpdates = 4;
        Projectile.timeLeft = 120 * Projectile.MaxUpdates;
    }

    public override void AI()
    {
        int id = (int)Projectile.ai[0];
        if (id < 0 || id >= Main.maxPlayers || !Main.player[id].active || Main.player[id].dead)
        {
            Projectile.Kill();
            return;
        }
        Player p = Main.player[id];
        if (Projectile.Hitbox.Intersects(p.Hitbox))
        {
            if (Projectile.owner == Main.myPlayer && !p.moonLeech)
                p.Heal(Math.Clamp((int)Projectile.ai[1], 0, Math.Max(0, p.statLifeMax2 - p.statLife)));
            Projectile.Kill();
            return;
        }
        Vector2 direction = Projectile.DirectionTo(p.Center);
        Projectile.velocity = (Projectile.velocity * 15 + direction * (p.lifeMagnet ? 7.5f : 5f)) / 16;
        if (Main.dedServ) return;
        var d = Dust.NewDustDirect(Projectile.position, 4, 4, DustID.VampireHeal, Alpha: 100);
        d.noGravity = true;
        d.velocity = Vector2.Zero;
        d.position += new Vector2(-Projectile.velocity.X, Projectile.velocity.Y) * .2f;
    }
}

internal sealed class DesertEagleCamera : ModPlayer
{
    internal float Power;
    public override void UpdateDead() => Power = 0f;
    public override void ModifyScreenPosition()
    {
        if (Power <= 0f) return;
        Main.screenPosition += Main.rand.NextVector2Circular(Power, Power);
        Power = MathHelper.Clamp(Power - .185f, 0f, 20f);
    }
}

// Same particle asset/animation classes as the source, driven by a local client-only pass.
internal sealed class GeneralParticleHandler : ModSystem
{
    private static readonly List<Particle> Active = new();
    internal static void SpawnParticle(Particle particle)
    {
        if (!Main.dedServ && (Active.Count < 2500 || (particle.Important && Active.Count < 2750)))
            Active.Add(particle);
    }
    internal static void RemoveParticle(Particle particle) => Active.Remove(particle);
    public override void OnWorldUnload() => Active.Clear();
    public override void Load()
    {
        if (!Main.dedServ) On_Main.DrawDust += DrawAfterDust;
    }

    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawDust -= DrawAfterDust;
        Active.Clear();
    }

    public override void PostUpdateEverything()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            Particle p = Active[i];
            p.Position += p.Velocity;
            p.Time++;
            p.Update();
            if (p.Time >= p.Lifetime && i < Active.Count && ReferenceEquals(Active[i], p)) Active.RemoveAt(i);
        }
    }

    private static void DrawAfterDust(On_Main.orig_DrawDust orig, Main self)
    {
        orig(self);
        if (Active.Count == 0) return;
        Draw(BlendState.AlphaBlend);
        Draw(BlendState.NonPremultiplied);
        Draw(BlendState.Additive);
    }

    private static void Draw(BlendState blend)
    {
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, blend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            foreach (Particle p in Active)
            {
                BlendState particleBlend = p.UseAdditiveBlend ? BlendState.Additive
                    : p.UseHalfTransparency ? BlendState.NonPremultiplied : BlendState.AlphaBlend;
                if (particleBlend != blend) continue;
                if (p.UseCustomDraw)
                {
                    p.CustomDraw(Main.spriteBatch);
                    continue;
                }
                Texture2D tex = ModContent.Request<Texture2D>(p.Texture).Value;
                Rectangle frame = tex.Frame(1, p.FrameVariants, 0, p.Variant);
                Color color = p.AffectedByLight ? p.Color.MultiplyRGB(Lighting.GetColor((p.Position/16).ToPoint())) : p.Color;
                Main.spriteBatch.Draw(tex, p.Position - Main.screenPosition, frame, color,
                    p.Rotation, frame.Size() * .5f, p.Scale, SpriteEffects.None, 0f);
            }
        }
        finally { Main.spriteBatch.End(); }
    }
}

