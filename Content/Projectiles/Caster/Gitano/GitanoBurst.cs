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
        if (Fate && Age == Windup) Lighting.AddLight(Projectile.Center, .76f, .56f, .1f);
        if (!Fate && Age == 1) Lighting.AddLight(Projectile.Center, .1f, .45f, .65f);
    }

    // Both the short edge and the direction are locked on cast. Only the glints move.
    private void Trace(Vector2 from, Vector2 to, float opacity)
    {
        Vector2 d = to - from;
        ArtsPulse.Line(from, to, 10, new Color(129, 90, 7), opacity * .24f);
        ArtsPulse.Line(from, to, 4, new Color(92, 66, 7), opacity * .85f, true);
        ArtsPulse.Line(from, to, 1.5f, new Color(255, 225, 70), opacity);
        for (int j = 0; j < 3; j++)
        {
            float u = (Age / 51f + j / 3f) % 1;
            Vector2 at = from + d * u;
            ArtsPulse.Line(at - d * .035f, at + d * .035f, 2, Color.White,
                opacity * .68f * MathF.Sin(u * MathHelper.Pi));
        }
        ArtsPulse.Line(from - Vector2.UnitX * 5, from + Vector2.UnitX * 5, 1.4f, ArtsPulse.Gold, opacity);
        ArtsPulse.Line(from - Vector2.UnitY * 5, from + Vector2.UnitY * 5, 1.4f, ArtsPulse.Gold, opacity);
    }
    private void DrawCards()
    {
        float t = Math.Clamp((Age - Windup) / Lifetime, 0, 1);
        float fade = 1 - t;
        float power = Age < Windup ? .42f + .38f * (Age / Windup) : fade;
        Vector2 f = Forward, side = new(-f.Y, f.X);
        Vector2 c = Projectile.Center, depth = f * HalfDepth, span = side * HalfSpan;
        Trace(c - depth - span, c + depth - span, power);
        Trace(c + depth - span, c + depth + span, power);
        Trace(c + depth + span, c - depth + span, power);
        Trace(c - depth + span, c - depth - span, power);
        if (Age < Windup) return;
        for (int i = 0; i < 15; i++)
        {
            Vector2 at = c + side * ((i / 5 - 1) * 98) + f * ((i % 5 - 2) * 94 + 12 * t);
            Vector2 half = new Vector2(0, 29).RotatedBy(.32f * MathF.Sin(i * 2 + t * 4));
            float width = 4 + 30 * MathF.Abs(MathF.Cos(t * 5 + i));
            ArtsPulse.Line(at - half, at + half, width + 3, ArtsPulse.Gold, fade);
            ArtsPulse.Line(at - half * .94f, at + half * .94f, width, new Color(14, 39, 101), fade * .94f, true);
            ArtsPulse.Line(at - half * .36f, at + half * .36f, 2, ArtsPulse.Ice, fade);
            ArtsPulse.Line(at - Vector2.UnitX * width * .28f, at + Vector2.UnitX * width * .28f, 2, ArtsPulse.Ice, fade);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Fate) DrawCards();
        else
        {
            float t=Age/Lifetime, fade=1-t, r=80*(1-.80f*MathF.Pow(fade,3));
            StrikeLight.Lens(Projectile.Center,r,new Color(24,94,242),fade);
            StrikeLight.Ring(Projectile.Center,r+26*t,.08f,1,ArtsPulse.Ice,fade);
            StrikeLight.Ray(Projectile.Center,0,240,10,Color.White,fade*fade);
            StrikeLight.Star(Projectile.Center,93,0,ArtsPulse.Azure,fade);
        }
        return false;
    }
}
