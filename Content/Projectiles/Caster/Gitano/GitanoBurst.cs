using System;

using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Projectiles.Caster.SpreadArts;

namespace ArknightsMod.Content.Projectiles.Caster.Gitano;

/// <summary>普攻为延迟光爆；命运为一次范围内全目标判定，不叠加多枚爆破。</summary>
public sealed class GitanoBurst : ModProjectile
{
    private const int Lifetime = 20;
    internal const int HalfDepth = 240;
    private const int HalfSpan = 160;
    private const int Windup = 24;
    private Vector2 Forward => Projectile.ai[1].ToRotationVector2();
    private bool Fate => Projectile.ai[0] > 0f;
    private float Age => Projectile.localAI[0];
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 160;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Lifetime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        Vector2 center = Projectile.Center;
        bool panel = Fate;
        Vector2 axis = new(MathF.Abs(Forward.X), MathF.Abs(Forward.Y));
        Projectile.width = panel ? 2 * (int)MathF.Ceiling(axis.X * HalfDepth + axis.Y * HalfSpan) : 160;
        Projectile.height = panel ? 2 * (int)MathF.Ceiling(axis.Y * HalfDepth + axis.X * HalfSpan) : 160;
        Projectile.Center = center;
        if (panel) Projectile.timeLeft = Windup + Lifetime;
        if (!panel && Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<SpreadAfterfield>(), DelayedArts.AfterfieldDamage(Projectile, .28f),
                Projectile.knockBack, Projectile.owner, 1f);
    }

    public override bool? CanDamage() => (Fate ? Age == Windup : Age <= 2f) ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Fate)
        {
            // Separating axes of the target box and the cast rectangle.
            Vector2 u = Forward, v = new(-u.Y, u.X);
            Vector2 h = targetHitbox.Size() * .5f;
            Vector2 d = targetHitbox.TopLeft() + h - Projectile.Center;
            float x = MathF.Abs(u.X), y = MathF.Abs(u.Y);
            return MathF.Abs(d.X) <= h.X + x * HalfDepth + y * HalfSpan
                && MathF.Abs(d.Y) <= h.Y + y * HalfDepth + x * HalfSpan
                && MathF.Abs(Vector2.Dot(d, u)) <= HalfDepth + x * h.X + y * h.Y
                && MathF.Abs(Vector2.Dot(d, v)) <= HalfSpan + y * h.X + x * h.Y;
        }
        Vector2 closest = new(MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom));
        return Vector2.DistanceSquared(Projectile.Center, closest) <= Projectile.width * Projectile.width * .25f;
    }

    public override void AI()
    {
        Projectile.localAI[0]++;
        if (Main.dedServ) return;
        if (Age == (Fate ? Windup : 1)) OperatorDust.Scatter(Projectile.Center, 172, Fate ? 18 : 10);
        if (Fate && Age == Windup) Lighting.AddLight(Projectile.Center, .76f, .56f, .1f);
        if (!Fate && Age == 1) Lighting.AddLight(Projectile.Center, .1f, .45f, .65f);
    }

    // Both the short edge and the direction are locked on cast. Only the glints move.
    public override bool PreDraw(ref Color lightColor) => false;
}
