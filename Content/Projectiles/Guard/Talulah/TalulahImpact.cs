using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Armor;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

internal enum TalulahImpactKind { Cinder, WhiteNight, Counter, Shelter, CinderLaunch }

public sealed class TalulahImpact : ModProjectile
{
    internal const float CinderRadius = 80f;
    private static readonly SoundStyle CinderHitSound = SoundID.Item14 with
    {
        Volume = .68f, Pitch = -.12f, PitchVariance = .12f,
        MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
    };
    private int age;
    private bool healed;
    private HashSet<int> hitRoots;
    private HashSet<int> reportedRoots;
    internal TalulahImpactKind Kind => (TalulahImpactKind)(int)Projectile.ai[0];

    internal static void Spawn(IEntitySource source, Vector2 position, int owner, TalulahImpactKind kind,
        int damage = 0, float volley = 0f, int direction = 0) =>
        Projectile.NewProjectile(source, position, Vector2.Zero, ModContent.ProjectileType<TalulahImpact>(),
            damage, 1.7f, owner, (int)kind, direction, volley);

    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.timeLeft = 28;
        Projectile.tileCollide = false;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Kind == TalulahImpactKind.Cinder) Projectile.DamageType = DamageClass.Magic;
    }

    private float Radius => Kind switch
    {
        TalulahImpactKind.WhiteNight => 97f,
        TalulahImpactKind.Counter => 86f,
        _ => CinderRadius
    };

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() =>
        Kind is TalulahImpactKind.Shelter or TalulahImpactKind.CinderLaunch
        || age > (Kind == TalulahImpactKind.Cinder ? 3 : 6) ? false : null;

    public override bool? CanHitNPC(NPC target)
    {
        if (Kind == TalulahImpactKind.WhiteNight && target.noGravity)
            return false;
        return hitRoots?.Contains(TalulahTarget.Root(target).whoAmI) == true ? false : null;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Vector2.DistanceSquared(Projectile.Center, targetHitbox.ClosestPointInRect(Projectile.Center)) <= Radius * Radius
        && (Kind == TalulahImpactKind.Cinder
            || Collision.CanHitLine(Projectile.Center, 1, 1, targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height));

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind != TalulahImpactKind.Cinder)
        {
            modifiers.ArmorPenetration += 20;
            return;
        }

        if (TalulahTarget.IsBurning(target))
            modifiers.DefenseEffectiveness *= 0f;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        (hitRoots ??= new()).Add(TalulahTarget.Root(target).whoAmI);
        TalulahHitNet.Report(Projectile, target, damageDone);
    }

    internal bool AcceptHitReport(int target) => (reportedRoots ??= new()).Add(target);

    internal bool TakeCounterHeal()
    {
        if (healed)
            return false;
        healed = true;
        return true;
    }

    public override void AI()
    {
        age++;
        if (Main.dedServ)
            return;

        Vector2 center = Projectile.Center;
        if (age == 1 && TalulahVisuals.Visible(center, 220f))
        {
            SoundStyle sound = Kind switch
            {
                TalulahImpactKind.Cinder => CinderHitSound,
                TalulahImpactKind.CinderLaunch => SoundID.DD2_BetsyFireballShot with { Volume = .53f, Pitch = -.30f },
                TalulahImpactKind.WhiteNight => SoundID.Item45 with { Volume = .65f, Pitch = .19f },
                TalulahImpactKind.Counter => SoundID.DD2_ExplosiveTrapExplode with { Volume = .68f, Pitch = .23f },
                _ => SoundID.Item62 with { Volume = .66f, Pitch = -.27f }
            };
            SoundEngine.PlaySound(sound, center);
            if (Kind == TalulahImpactKind.Cinder)
                TalulahVisuals.Sparks(center, new Vector2(Projectile.ai[1], -.40f), 9, 1.12f);
            else if (Kind != TalulahImpactKind.CinderLaunch)
                TalulahVisuals.Sparks(center, -Vector2.UnitY, 15, Kind == TalulahImpactKind.Shelter ? 1.8f : .72f);
        }
        if (age < 12 && Kind != TalulahImpactKind.CinderLaunch)
            Lighting.AddLight(center, (12 - age) * .046f, (12 - age) * .012f, .02f);
    }

    internal void DrawFlame()
    {
        if (Kind == TalulahImpactKind.Shelter)
            TalulahVisuals.CounterEruption(Projectile.Center, age, Projectile.identity, Projectile.ai[2] < 0f ? -1 : 1);
        else if (Kind != TalulahImpactKind.CinderLaunch)
            TalulahVisuals.Impact(Projectile.Center, age, Projectile.identity, Kind);
    }

    public override bool PreDraw(ref Color lightColor) => false;
}
