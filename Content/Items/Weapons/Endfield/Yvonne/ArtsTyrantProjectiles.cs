using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

// Each stage has its own visible cryo projectile. Picking ammunition still applies
// its damage, speed, knockback and conservation rolls before the shot is created.
public class ArtsRound : ModProjectile, IEndfieldFx
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private ArtsShot Kind => (ArtsShot)(int)Projectile.ai[0];
    private bool Heavy => Kind is ArtsShot.Heavy or ArtsShot.Finish;
    private int ticks;
    private Vector2 head, stepStart, previousCenter;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 26;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = this is ArtsIceBolt ? 20 : this is ArtsFinish ? 16 : 10;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 118;
        Projectile.extraUpdates = this is ArtsIceBolt ? 1 : 2;
        // Local immunity on a single-hit round also checks the owner's shared
        // cooldown. Use the same immunity rules as ordinary non-piercing bullets.
        Projectile.penetrate = 1;
    }

    public override void AI()
    {
        previousCenter = ticks == 0 ? Projectile.Center : stepStart;
        stepStart = Projectile.Center;
        if (ticks++ == 0) head = stepStart;
        if (!Main.dedServ && Projectile.numUpdates == 0)
            Lighting.AddLight(Projectile.Center, Heavy ? new Vector3(.2f, .52f, .85f) : new Vector3(.23f, .12f, .27f));
    }

    private bool Crosses(Vector2 start, Vector2 end, Rectangle box)
    {
        float distance = 0;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), start, end, Projectile.width, ref distance);
    }

    private bool InsideBarrelPath(Rectangle box)
    {
        if (ticks != 1 || Projectile.owner != Main.myPlayer) return false;
        Vector2 from = Main.player[Projectile.owner].MountedCenter;
        return Vector2.DistanceSquared(from, head) <= 64 * 64 && Crosses(from, head, box)
            && Collision.CanHitLine(from, 1, 1, head, 1, 1);
    }

    // Damage() runs after movement. Include the substep and the first gap
    // between the player and the muzzle, then let Terraria resolve the hit.
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        projHitbox.Intersects(targetHitbox) || Crosses(stepStart, Projectile.Center, targetHitbox)
        || InsideBarrelPath(targetHitbox);

    public override bool CanHitPvp(Player target) => false;

    // The shell itself deals no extra contact hit. Only its area detonation should roll damage.
    public override bool? CanDamage() => Kind == ArtsShot.Ice ? false : null;

    public override void PostAI()
    {
        if (Kind != ArtsShot.Ice || Projectile.owner != Main.myPlayer) return;
        // PostAI precedes movement. Sweep the last completed substep, including the
        // muzzle gap on spawn, so tile collision has already limited the travel.
        Vector2 from = ticks == 1 ? Main.player[Projectile.owner].MountedCenter : previousCenter;
        if (ticks == 1 && (Vector2.DistanceSquared(from, head) > 64 * 64 ||
            !Collision.CanHitLine(from, 1, 1, head, 1, 1))) from = head;
        Vector2 end = Projectile.Center;
        float first = float.PositiveInfinity;
        foreach (var npc in Main.ActiveNPCs)
        {
            if (!ArtsAreaHit.CanTarget(npc)) continue;
            Rectangle box = npc.Hitbox;
            box.Inflate(Projectile.width / 2, Projectile.height / 2);
            float distance = 0;
            if (!box.Contains(from.ToPoint()) &&
                !Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), from, end, 0f, ref distance) &&
                !Projectile.Hitbox.Intersects(npc.Hitbox)) continue;
            first = Math.Min(first, distance);
        }
        if (!float.IsFinite(first)) return;
        Projectile.Center = from + (end - from).SafeNormalize(Vector2.Zero) * Math.Min(first, Vector2.Distance(from, end));
        Projectile.velocity = Vector2.Zero;
        Projectile.Kill();
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Projectile.owner != Main.myPlayer) return;
        ArtsAreaHit.CryoCrit(Main.player[Projectile.owner].GetModPlayer<ArtsTyrantPlayer>(), target, ref modifiers);
        if (Projectile.ai[1] >= 10) modifiers.CritDamage += .6f;
        if (Kind == ArtsShot.Rapid) modifiers.ArmorPenetration += Math.Min(target.defense, Projectile.damage);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.owner == Main.myPlayer)
            Main.player[Projectile.owner].GetModPlayer<ArtsTyrantPlayer>().Hit(Projectile, target, Kind);
    }

    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner != Main.myPlayer) return;
        if (Kind == ArtsShot.Ice)
        {
            ArtsBlast.Spawn(Projectile.GetSource_FromThis(), Projectile.Center, Projectile.owner, Projectile.damage,
                Projectile.knockBack, Projectile.CritChance, Projectile.ArmorPenetration, ArtsBlastKind.Ice);
            return;
        }
        if (timeLeft <= 0) return;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<ArtsRoundEffect>(), 0, 0, Projectile.owner, (int)Kind,
            Projectile.oldVelocity.SafeNormalize(Projectile.velocity.SafeNormalize(Vector2.UnitX)).ToRotation());
    }

    public void DrawEndfieldFx()
    {
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float length = Math.Min((head - Projectile.Center).Length(), Heavy ? 245 : Kind == ArtsShot.Rapid ? 130 : 165);
        Color color = Kind is ArtsShot.First or ArtsShot.Second or ArtsShot.Third ||
            (Kind == ArtsShot.Rapid && (Projectile.identity & 1) != 0) ? ArtsTyrantVisuals.Pink : ArtsTyrantVisuals.Aqua;
        float width = Heavy ? 36 : Kind == ArtsShot.Ice ? 32 : 20;
        if (length > 3)
        {
            EndfieldFx.Trail(Projectile, color, width, length, .88f);
            Vector2 tail = Projectile.Center - dir * length;
            EndfieldFx.Streak(tail, Projectile.Center, Color.White, width * .21f, .82f);
            if (!ArtsTyrantVisuals.Reduced && Kind != ArtsShot.Rapid)
                ArtsTyrantVisuals.Corkscrew(Projectile.Center, dir, length, width * .32f, ticks * .16f, color);
        }

        if (Kind == ArtsShot.Ice)
        {
            ArtsTyrantVisuals.Orb(Projectile.Center, 23, ticks * .09f);
            return;
        }

        Vector2 tip = Projectile.Center + dir * (Heavy ? 13 : 6);
        EndfieldFx.Ice(Projectile.Center - dir * width, tip, width * .51f, color, 1f, Projectile.identity * .371f);
        EndfieldFx.Flash(Projectile.Center, new Vector2(Heavy ? 71 : 36, Heavy ? 35 : 20), Color.White, .91f, dir.ToRotation());
        if (Heavy)
        {
            Vector2 cross = new(-dir.Y, dir.X);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 wing = Projectile.Center - dir * 32 + cross * side * 19;
                EndfieldFx.Ice(wing, tip, 10, ArtsTyrantVisuals.Aqua, .9f, side);
                EndfieldFx.Streak(wing, tip, ArtsTyrantVisuals.Pink, 5);
            }
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Kind == ArtsShot.Ice) ArtsTyrantVisuals.Device(Projectile.Center, 1.05f, ticks * .07f);
        return false;
    }
}

public sealed class ArtsIceBolt : ArtsRound { }
public sealed class ArtsFinish : ArtsRound { }

public sealed class ArtsRoundEffect : ModProjectile, IEndfieldFx
{
    private int age;
    private ArtsShot Kind => (ArtsShot)(int)Projectile.ai[0];
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.timeLeft = 32;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if (age++ == 0 && !Main.dedServ && Kind != ArtsShot.Rapid)
        {
            bool heavy = Kind is ArtsShot.Heavy or ArtsShot.Finish;
            SoundEngine.PlaySound((heavy ? SoundID.Item27 : SoundID.Item28) with
                { Volume = heavy ? .54f : .24f, Pitch = heavy ? -.19f : .43f, MaxInstances = 3 }, Projectile.Center);
            if (heavy) ArtsTyrantVisuals.Impact(Projectile.Center, Kind == ArtsShot.Finish ? 5f : 2f);
        }
    }

    public void DrawEndfieldFx()
    {
        float size = Kind switch
        {
            ArtsShot.Finish => 123, ArtsShot.Heavy => 80, ArtsShot.Fourth => 56,
            ArtsShot.Rapid => 26, _ => 39
        };
        float t = age / (Kind == ArtsShot.Rapid ? 12f : size >= 80 ? 32f : 20f);
        if (t < 1) ArtsTyrantVisuals.Flower(Projectile.Center, t, size, Projectile.identity, Projectile.ai[1]);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}

