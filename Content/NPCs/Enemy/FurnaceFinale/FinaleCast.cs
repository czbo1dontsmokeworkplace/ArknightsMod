using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed class FinaleCast : ModProjectile
{
    internal int Serial { get; private set; }
    internal Stroke Kind => (Stroke)(int)Projectile.ai[0];
    private int OwnerSlot => (int)Projectile.ai[1];
    internal int Age => (int)Projectile.ai[2];
    private float param;
    internal int Elapsed => Age - (int)param;
    internal bool Line => Kind is Stroke.Ray or Stroke.Column or Stroke.Echo;
    internal int Sustain => Kind == Stroke.Column ? 26 : Kind == Stroke.Ray ? 20 : 14;
    internal float Width => Kind == Stroke.Column ? 66 : Kind == Stroke.Ray ? 38 : 30;
    internal const int SealRadius = 116, SealActive = 8;
    internal Vector2 Start => Kind == Stroke.Ray ? Projectile.Center : Projectile.Center - Projectile.velocity * 1120;
    internal Vector2 End => Projectile.Center + Projectile.velocity * (Kind == Stroke.Ray ? 2450 : 1120);
    private Vector2 launch;
    private Vector2 basis;

    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2600;
        ProjectileID.Sets.TrailCacheLength[Type] = 10;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.hostile = Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 300;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal void Init(int serial, float value)
    {
        Serial = serial;
        param = value;
        launch = Projectile.Center;
        basis = Projectile.velocity;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(Serial);
        writer.Write(param);
        writer.WriteVector2(launch);
        writer.WriteVector2(basis);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Serial = reader.ReadInt32();
        param = reader.ReadSingle();
        launch = reader.ReadVector2();
        basis = reader.ReadVector2();
    }
    public override bool ShouldUpdatePosition() => Kind is Stroke.Quill or Stroke.Hunter ||
        Kind == Stroke.Raven && Age > 30;

    // Evaluate both the travelling spark and its preview on the same arc.
    internal Vector2 RelayPoint(float progress)
    {
        float u = Math.Clamp(progress, 0f, 1f);
        float t = MathHelper.Lerp(u, u * u * (3 - 2 * u), .72f);
        Vector2 chord = basis * param;
        Vector2 normal = new Vector2(-chord.Y, chord.X).SafeNormalize(Vector2.UnitY);
        float bow = Math.Min(85f, chord.Length() * .23f);
        return launch + chord * t + normal * (4 * t * (1 - t) * bow);
    }
    public override bool? CanDamage()
    {
        if (FurnaceAmiya.Resolve(OwnerSlot, Serial) == null) return false;
        bool armed = Kind switch {
            Stroke.Relay => false,
            Stroke.Raven => Age is >= 34 and < 149,
            Stroke.Hunter => Age >= 19 && Age < 160,
            Stroke.Quill => Age >= 10 && Age < 120,
            Stroke.Seal => Elapsed is >= 0 and < SealActive,
            _ => Elapsed >= 0 && Elapsed < Sustain
        };
        return armed ? null : false;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Kind == Stroke.Seal)
            return Vector2.DistanceSquared(Projectile.Center, targetHitbox.ClosestPointInRect(Projectile.Center))
                <= SealRadius * SealRadius;
        if (!Line) return null;
        float hit = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Start, End, Width, ref hit);
    }

    public override void AI()
    {
        FurnaceAmiya boss = FurnaceAmiya.Resolve(OwnerSlot, Serial);
        if (boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        Projectile.ai[2]++;
        if (Line || Kind == Stroke.Seal)
        {
            if (Elapsed == 0 && !Main.dedServ)
                FinaleArt.Ignite(this);
            if (Elapsed >= Sustain + 9) Projectile.Kill();
            return;
        }

        if (Kind == Stroke.Raven)
        {
            // The flock banks in unison. All lanes share the lateral displacement
            // so the two empty lanes never fold shut on the player.
            if (Age <= 30) return;
            float t = Age - 30;
            float surge = MathHelper.SmoothStep(0, 1, t / 29f);
            float speed = 5.6f + surge * (13.6f + 2.3f * MathF.Sin(t * .139f));
            float bank = Math.Sign(param) * .305f * MathF.Sin(t * .107f);
            Projectile.velocity = basis.RotatedBy(bank) * speed;
            if (Age >= 158) Projectile.Kill();
            return;
        }
        if (Kind == Stroke.Relay)
        {
            if (Elapsed > 0 || !boss.InRelay) { Projectile.Kill(); return; }
            Vector2 at = RelayPoint(Age / Math.Max(1f, param));
            Projectile.velocity = at - Projectile.Center;
            Projectile.Center = at;
            return;
        }
        bool hunter = Kind == Stroke.Hunter;
        if (!hunter)
        {
            float wave = MathF.Sin(Age * .124f);
            float bend = param * (14 * wave + 5 * MathF.Sin(Age * .055f));
            float speed = basis.Length() + 1.4f + MathHelper.SmoothStep(0, 1, Age / 32f)
                * (12.4f - 1.65f * MathF.Cos(Age * .152f));
            Projectile.velocity = basis.SafeNormalize(Vector2.UnitX).RotatedBy(bend) * speed;
        }
        else
        {
            float heading = Projectile.velocity.ToRotation();
            if (Age is >= 8 and <= 46 && boss.NPC.HasValidTarget)
            {
                Player player = Main.player[boss.NPC.target];
                Vector2 aim = player.Center + player.velocity * 4 - Projectile.Center;
                heading = heading.AngleTowards(aim.ToRotation(), Age < 30 ? .104f : .068f);
                if (Age % 15 == 0 && Main.netMode == NetmodeID.Server) Projectile.netUpdate = true;
            }
            // Tighten once, then weave around a committed heading without retargeting.
            float curl = Age < 47 ? .009f : .026f;
            heading += MathF.Cos(Age * .154f) * curl;
            float surge = MathHelper.SmoothStep(0, 1, (Age - 12) / 33f);
            float speed = 7.6f + surge * (12.8f + 2.2f * MathF.Sin(Age * .158f));
            Projectile.velocity = heading.ToRotationVector2() * speed;
        }
        if (Age >= (hunter ? 170 : 130)) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (FurnaceAmiya.Resolve(OwnerSlot, Serial) != null) FinaleArt.DrawCast(this);
        return false;
    }
}
