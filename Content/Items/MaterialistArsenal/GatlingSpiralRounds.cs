using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.MaterialistArsenal;

// RR ANE_Infinity left fire: one side of the original 2-degree sweep.
internal static class GatlingSpiralRules
{
    internal static bool FireAt(int age)
    {
        if (age < 1) return false;
        int phase = (age - 1) % 24;
        return phase < 12 && phase % 2 == 0;
    }

    internal static int SweepDegrees(int shot)
    {
        int phase = (shot + 6) % 24;
        return 2 * Math.Min(phase, 24 - phase) - 12;
    }

    internal static int Damage(int damage) => damage + damage / 2;
}

public abstract class GatlingSpiralBase : ModProjectile
{
    protected abstract bool Fragment { get; }
    public override string LocalizationCategory => "Projectiles.MaterialistArsenal";
    public override string Texture => "ArknightsMod/Content/Items/MaterialistArsenal/GatlingSpiralLaser";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 5;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = Fragment ? 3 : 1;
        Projectile.MaxUpdates = 2;
        Projectile.alpha = 255;
        Projectile.timeLeft = 180;
        Projectile.tileCollide = true;
        if (Fragment)
        {
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }
    }

    public override void AI()
    {
        if (Fragment && Projectile.timeLeft < 60)
        {
            Projectile.alpha += 5;
            if (Projectile.alpha >= 255)
            {
                Projectile.Kill();
                return;
            }
        }
        else Projectile.alpha = Math.Max(0, Projectile.alpha - 25);
        Projectile.localAI[0] = Math.Min(Fragment ? 30f : 60f, Projectile.localAI[0] + (Fragment ? .5f : 1f));
        float light = 1f - Projectile.alpha / 255f;
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, 0f, .3f * light, .7f * light);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var tex = TextureAssets.Projectile[Type].Value;
        var direction = Projectile.velocity.SafeNormalize(Vector2.UnitY);
        var origin = new Vector2(tex.Width * .5f, Projectile.height / 2);
        var start = Projectile.position + origin - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
        Color color = new Color(100, 100, 255, 0) * (1f - Projectile.alpha / 255f);
        for (int i = 1; i <= (int)Projectile.localAI[0]; i++)
            Main.EntitySpriteDraw(tex, start - direction * (i * 3), null, color * ((100f - i) / 100f),
                MathHelper.PiOver2, origin, Projectile.scale, SpriteEffects.None);
        return false;
    }
}

public sealed class GatlingSpiralRound : GatlingSpiralBase
{
    protected override bool Fragment => false;
    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item62, Projectile.position);
        if (Projectile.owner != Main.myPlayer) return;
        for (int i = 0; i < 2; i++)
        {
            int index = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center,
                Main.rand.NextVector2CircularEdge(5f, 5f), ModContent.ProjectileType<GatlingSpiralFragment>(),
                Projectile.damage / 2, Projectile.knockBack * .8f, Projectile.owner);
            if ((uint)index < Main.maxProjectiles)
            {
                Main.projectile[index].CritChance = Projectile.CritChance;
                Main.projectile[index].ArmorPenetration = Projectile.ArmorPenetration;
            }
        }
    }
}

public sealed class GatlingSpiralFragment : GatlingSpiralBase
{
    protected override bool Fragment => true;
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item10, Projectile.position);
        if (--Projectile.penetrate <= 0)
            Projectile.Kill();
        else
        {
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X;
            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y;
        }
        return false;
    }
}
