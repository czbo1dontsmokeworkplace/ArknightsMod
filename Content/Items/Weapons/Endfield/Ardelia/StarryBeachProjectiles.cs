using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Ardelia;

public abstract class StarryBeachAttack : ModProjectile, IEndfieldFx
{
    private HashSet<int> struck;
    protected Player Owner => Main.player[Projectile.owner];
    protected bool IsOwner => Projectile.owner == Main.myPlayer;
    protected StarryBeachPlayer State => Owner.GetModPlayer<StarryBeachPlayer>();
    protected bool First => struck?.Count == 1;
    protected abstract int Lifetime { get; }
    internal int Age => Lifetime - Projectile.timeLeft;

    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 800;
        if (this is StarryBeachShot or StarryBeachRush or StarryBeachComet)
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 12;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
    }

    public override void OnSpawn(IEntitySource source) =>
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((ushort)Projectile.timeLeft);
    public override void ReceiveExtraAI(BinaryReader reader) => Projectile.timeLeft = Math.Clamp((int)reader.ReadUInt16(), 1, Lifetime);
    public override bool CanHitPvp(Player target) => false;
    public override bool? CanHitNPC(NPC target) =>
        struck?.Contains(StarryBeachNPC.Root(target).whoAmI) == true ? false : null;

    protected void ResetHits() => struck?.Clear();

    protected bool Record(NPC target)
    {
        NPC root = StarryBeachNPC.Root(target);
        return (struck ??= []).Add(root.whoAmI) && IsOwner && root.type != NPCID.TargetDummy
            && !root.SpawnedFromStatue && root.lifeMax > 5;
    }

    internal static int Power(int damage, int percent) => Math.Max(1, (int)MathF.Round(damage * percent * .045f));

    protected NPC Resolve(int index)
    {
        if (!Main.npc.IndexInRange(index)) return null;
        NPC npc = Main.npc[index];
        return npc.active && !npc.friendly && npc.life > 0 && !npc.dontTakeDamage ? npc : null;
    }

    private protected bool Burst(Vector2 center, StarryBeachBurstKind kind, int damage = 0, int target = -1)
    {
        if (!IsOwner) return false;
        int id = Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero,
            ModContent.ProjectileType<StarryBeachBurst>(), damage, Projectile.knockBack * .7f, Projectile.owner,
            (int)kind, target + 1, target < 0 ? 0 : Main.npc[target].type);
        return Main.projectile.IndexInRange(id);
    }

    protected void ReleaseShadows(Vector2 point, int count)
    {
        if (!IsOwner) return;
        int type = ModContent.ProjectileType<StarryBeachShadow>();
        int free = 10;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == Projectile.owner && p.type == type) free--;

        for (int i = 0; i < Math.Min(free, count); i++)
        {
            float lane = i - (count - 1) * .5f;
            Vector2 hop = new(lane * 3.2f, -4f - (1f - Math.Abs(lane)) * 1.5f);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), point, hop, type, 0, 0f, Projectile.owner, i);
        }
    }

    protected bool Overlap(Rectangle hitbox, float rx, float ry)
    {
        Vector2 nearest = Vector2.Clamp(Projectile.Center, hitbox.TopLeft(), hitbox.BottomRight());
        return ((nearest - Projectile.Center) / new Vector2(rx, ry)).LengthSquared() <= 1f
            && Collision.CanHitLine(Projectile.Center, 1, 1, nearest, 1, 1);
    }

    protected static void Sound(SoundStyle style, Vector2 center, float volume, float pitch)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(style with { Volume = volume, Pitch = pitch, MaxInstances = 5 }, center);
    }

    protected void Pose(float raise, bool both = false)
    {
        if (Owner.HeldItem.ModItem is not StarryBeach) return;
        float angle = -(MathHelper.PiOver2 + raise * Owner.gravDir) * Owner.direction;
        Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle);
        if (both) Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, -angle);
    }

    public void DrawEndfieldFx() => StarryBeachVisuals.Effect(Projectile);
    public override bool PreDraw(ref Color lightColor)
    {
        StarryBeachVisuals.Draw(Projectile);
        return false;
    }
}

public sealed class StarryBeachShot : StarryBeachAttack
{
    internal int Beat => (int)Projectile.ai[0];
    internal const int SecondUnit = 4;
    private bool Secondary => ((int)Projectile.ai[1] & SecondUnit) != 0;
    internal int Lane => (int)Projectile.ai[1] & 3;
    internal int Launch => Beat switch { 0 => 6, 1 => 8, 2 => 9 + Lane * 13, _ => 24 };
    internal static int Travel(int beat) => beat switch { 2 => 20, 3 => 26, _ => 16 };
    internal int Flight => Travel(Beat);
    protected override int Lifetime => 80;
    private Vector2 aim;
    private int trackedType;
    private bool launched, rewarded, impactEmitted;

    public override void OnSpawn(IEntitySource source)
    {
        base.OnSpawn(source);
        aim = Projectile.Center + Projectile.velocity * Flight;
        trackedType = Resolve((int)Projectile.ai[2] - 1)?.type ?? -1;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        base.SendExtraAI(writer);
        writer.WriteVector2(aim);
        writer.Write(trackedType);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        base.ReceiveExtraAI(reader);
        Vector2 point = reader.ReadVector2();
        trackedType = reader.ReadInt32();
        NPC target = Resolve((int)Projectile.ai[2] - 1);
        bool nearTarget = target != null && target.type == trackedType && target.WithinRange(point, 112);
        aim = nearTarget || Vector2.DistanceSquared(Projectile.Center, point) < 1500f * 1500f ? point : Projectile.Center;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age >= Launch + Flight && Age <= Launch + Flight + 2 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float radius = Beat == 3 ? 148f : 110f;
        return Overlap(targetHitbox, radius, radius * .78f);
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead) { Projectile.Kill(); return; }
        int t = Age - Launch;
        if (t > Flight)
        {
            if (t > Flight + 2) Projectile.Kill();
            return;
        }
        NPC target = Resolve((int)Projectile.ai[2] - 1);
        if (target != null && target.type == trackedType && target.WithinRange(aim, 112)
            && Collision.CanHitLine(Owner.Center, 1, 1, target.Center, 1, 1))
            aim = target.Center;
        if (t <= 0)
        {
            int facing = aim.X < Owner.Center.X ? -1 : 1;
            float u = MathHelper.Clamp(1 + t / (Beat == 3 ? 24f : 9f), 0f, 1f);
            float lift = Beat == 3 ? 32f + 20f * u : 8f + 9f * Lane;
            if (Secondary) { facing = -facing; lift += 12f; }
            Vector2 at = Owner.MountedCenter + new Vector2(facing * (12f + 15f * u), -lift * Owner.gravDir);
            if (Collision.CanHitLine(Owner.MountedCenter, 1, 1, at, 1, 1)) Projectile.Center = at;
            else Projectile.Center = Owner.MountedCenter;
            Projectile.velocity = (aim - Projectile.Center) / Flight;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Secondary && u > 0) Pose(.9f - u * .75f, true);
            if (t == 0)
            {
                if (IsOwner) Projectile.netUpdate = true;
                if (!Secondary) Sound(EndfieldSound.ShoreThrow, Projectile.Center, Beat == 3 ? .53f : .32f, Beat == 3 ? -.3f : .04f + Lane * .085f);
            }
            return;
        }
        if (!launched)
        {
            launched = true;
            Array.Clear(Projectile.oldPos);
        }
        // Choose the velocity to meet the moving endpoint at a fixed tick. A parabolic
        // displacement relative to that line keeps all three lanes distinct.
        float arc = Beat switch { 0 => -10, 1 => 8, 2 => -38 - Lane * 17, _ => -88 };
        if (Secondary) arc -= Beat == 3 ? 36f : 25f;
        int left = Math.Max(1, Flight - t + 1);
        Projectile.velocity = (aim - Projectile.Center) / left + Vector2.UnitY * (4 * arc * Owner.gravDir * (left - 1) / (Flight * Flight));
        float speed = Projectile.velocity.Length();
        // A cursor lock can be farther than 80 pixels per tick on a wide screen.
        if (trackedType < 0 && speed > 80f) Projectile.velocity *= 80f / speed;
        Vector2 next = Projectile.Center + Projectile.velocity;
        if (!Collision.CanHitLine(Projectile.Center, 1, 1, next, 1, 1))
        {
            Vector2 from = Projectile.Center;
            float clear = 0f, blocked = 1f;
            // Place the impact on the reachable side of the wall, not inside the tile.
            for (int i = 0; i < 7; i++)
            {
                float mid = (clear + blocked) * .5f;
                if (Collision.CanHitLine(from, 1, 1, Vector2.Lerp(from, next, mid), 1, 1))
                    clear = mid;
                else
                    blocked = mid;
            }
            Projectile.Center = Vector2.Lerp(from, next, clear);
            Projectile.Kill();
            return;
        }
        Projectile.Center = next;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (t == Flight) EmitImpact();
    }

    private void EmitImpact()
    {
        // The normal arrival leaves a two-tick damage window; its later cleanup must not draw a second burst.
        if (!impactEmitted)
            impactEmitted = Burst(Projectile.Center, Beat == 3 ? StarryBeachBurstKind.Heavy : StarryBeachBurstKind.AreaHit);
    }

    public override void OnKill(int timeLeft) => EmitImpact();

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        bool rewards = Record(target);
        if (Secondary || (!rewards && !(IsOwner && target.type == NPCID.TargetDummy))) return;
        if (Beat == 3) EndfieldCombat.AddStagger(target, 18);
        // One resource reward per pulse, regardless of how many enemies the area hits.
        if (rewards && !rewarded)
        {
            rewarded = true;
            State.GainCharge(Beat switch { 2 => 1, 3 => 6, _ => 3 });
            if (Beat == 3) EndfieldCombat.Recover(Owner, 24);
        }
        if (target.life > 0 && State.Combo.CanPulse && Owner.HeldItem.ModItem is StarryBeach &&
            Burst(Owner.MountedCenter, StarryBeachBurstKind.Cloud, Power(Owner.GetWeaponDamage(Owner.HeldItem), 111), target.whoAmI))
            State.Combo.Pulse(120);
    }
}

public sealed class StarryBeachRush : StarryBeachAttack
{
    internal const int Duration = 20;
    internal bool Echo => Projectile.ai[0] == 1f;
    protected override int Lifetime => 45;
    public override bool ShouldUpdatePosition() => Echo;
    public override bool? CanDamage() => Echo || Age > 0 ? null : false;

    public override bool? CanHitNPC(NPC target) => Echo && target.whoAmI + 1 != (int)Projectile.ai[1] ? false : base.CanHitNPC(target);

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Overlap(targetHitbox, 38, 32);

    internal static float DashSpeed(int frame)
    {
        // Myrindael-style impulse: rise to a fast peak, then hand momentum back to vanilla.
        float progression = Math.Clamp(frame / (float)Duration, 0f, 1f);
        if (progression < .30f) return MathHelper.Lerp(28f, 47f, progression / .30f);
        float release = (progression - .30f) / .70f;
        return MathHelper.Lerp(47f, 17f, release * release * (3f - 2f * release));
    }

    internal static Vector2 SweepDash(Player player, Vector2 stride, out bool blocked)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(stride.Length() / 6f));
        Vector2 step = stride / steps;
        Vector2 total = Vector2.Zero;
        Vector2 inset = new(.25f);
        blocked = false;
        for (int i = 0; i < steps; i++)
        {
            Vector2 at = player.position + total;
            Vector2 allowed = Collision.TileCollision(at, step, player.width, player.height, false, false, (int)player.gravDir);
            if (Collision.SolidCollision(at + allowed + inset, player.width - 1, player.height - 1))
            {
                float low = 0f, high = 1f;
                for (int pass = 0; pass < 6; pass++)
                {
                    float fraction = (low + high) * .5f;
                    if (Collision.SolidCollision(at + allowed * fraction + inset, player.width - 1, player.height - 1))
                        high = fraction;
                    else
                        low = fraction;
                }
                blocked = true;
                return total + allowed * low;
            }
            total += allowed;
            if (Vector2.DistanceSquared(allowed, step) > .04f)
            {
                blocked = true;
                return total;
            }
        }
        return total;
    }

    internal void Move(Player player)
    {
        int frame = Math.Clamp(Age, 1, Duration);
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX * player.direction);
        if (Math.Abs(direction.X) > .04f) player.ChangeDir(direction.X < 0f ? -1 : 1);
        Vector2 stride = direction * DashSpeed(frame);
        player.velocity = SweepDash(player, stride, out bool blocked);
        player.fallStart = (int)(player.position.Y / 16);
        if (blocked)
        {
            Projectile.Kill();
            return;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient && frame % 6 == 1)
            NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead) { Projectile.Kill(); return; }
        if (Age == 0) Sound(EndfieldSound.ShoreThrow, Projectile.Center, Echo ? .33f : .54f, -.28f);
        if (Echo)
        {
            NPC target = Resolve((int)Projectile.ai[1] - 1);
            if (target == null || target.type != (int)Projectile.ai[2] || !target.WithinRange(Projectile.Center, 400))
            { Projectile.Kill(); return; }
            Projectile.velocity = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * Math.Min(18f, Projectile.Distance(target.Center));
            if (!Collision.CanHitLine(Projectile.Center, 1, 1, Projectile.Center + Projectile.velocity, 1, 1))
                Projectile.Kill();
        }
        else
        {
            if (Age > Duration || Owner.HeldItem.ModItem is not StarryBeach || Owner.mount.Active ||
                Owner.grappling[0] >= 0 || Owner.CCed || Owner.noItems) { Projectile.Kill(); return; }
            if (IsOwner) State.Motion = this;
            Projectile.Center = Owner.MountedCenter + new Vector2(0, 13 * Owner.gravDir);
            Pose(.45f, true);
        }
        Projectile.rotation = (Echo ? Projectile.velocity : Owner.velocity).ToRotation();
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // On contact the dash ends early, before its normal slowdown. Keep a short
        // follow-through without handing the full dash speed back to the player.
        if (!Echo && IsOwner && State.Motion == this && Owner.velocity.LengthSquared() > 36f)
            Owner.velocity = Owner.velocity.SafeNormalize(Vector2.Zero) * 6f;
        if (Record(target))
        {
            NPC root = StarryBeachNPC.Root(target);
            var geology = root.GetGlobalNPC<StarryBeachNPC>();
            State.GainCharge(geology.Corroded ? 16 : 8);
            EndfieldCombat.AddStagger(target, 10);
            ReleaseShadows(Projectile.Center, 3);
            if (geology.Corroded)
            {
                geology.Consume();
                root.AddBuff(ModContent.BuffType<StarryBeachExposure>(), 1800);
                if (!Echo) FollowUp(root);
            }
        }
        Projectile.Kill();
    }

    private void FollowUp(NPC original)
    {
        NPC next = null;
        float closest = 300f * 300f;
        foreach (NPC candidate in Main.ActiveNPCs)
        {
            if (!candidate.CanBeChasedBy()) continue;
            NPC root = StarryBeachNPC.Root(candidate);
            if (root == original || !root.GetGlobalNPC<StarryBeachNPC>().Corroded) continue;
            float distance = candidate.DistanceSQ(Projectile.Center);
            if (distance >= closest || !Collision.CanHitLine(Projectile.Center, 1, 1, candidate.Center, 1, 1)) continue;
            closest = distance;
            next = candidate;
        }
        if (next != null)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center,
                (next.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 13f, Type, Projectile.damage,
                Projectile.knockBack, Projectile.owner, 1, next.whoAmI + 1, next.type);
    }

    public override void OnKill(int timeLeft)
    {
        if (!IsOwner) return;
        if (State.Motion == this)
        {
            State.Motion = null;
            if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendData(MessageID.PlayerControls, number: Owner.whoAmI);
        }
        if (Owner.active && !Owner.dead) Burst(Projectile.Center, StarryBeachBurstKind.RushFoam);
    }
}

internal enum StarryBeachBurstKind
{
    Cloud, RushFoam, Hit, Heavy, Execute = 5, Comet, AreaHit
}

public sealed class StarryBeachBurst : StarryBeachAttack
{
    internal StarryBeachBurstKind Kind => (StarryBeachBurstKind)(int)Projectile.ai[0];
    protected override int Lifetime => 90;
    internal int Impact => Kind switch { StarryBeachBurstKind.Cloud => 64, StarryBeachBurstKind.Execute => 14, _ => 0 };
    internal float Radius => Kind switch
    {
        StarryBeachBurstKind.Cloud => 118,
        StarryBeachBurstKind.Execute => 64,
        StarryBeachBurstKind.RushFoam => 72,
        StarryBeachBurstKind.Heavy => 148,
        StarryBeachBurstKind.AreaHit => 110,
        _ => 28
    };
    private const int Arrival = 18;
    private bool FirstContact => Kind == StarryBeachBurstKind.Cloud && Age >= Arrival && Age < Arrival + 3;
    private NPC Target => Resolve((int)Projectile.ai[1] - 1) is NPC n && (Projectile.ai[2] == 0 || n.type == (int)Projectile.ai[2]) ? n : null;

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.damage > 0 && (FirstContact || Age >= Impact && Age <= Impact + 2) ? null : false;
    public override bool? CanHitNPC(NPC target)
    {
        if ((FirstContact || Kind == StarryBeachBurstKind.Execute) && target != Target) return false;
        return base.CanHitNPC(target);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Overlap(targetHitbox, Radius, Radius * .77f);

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind != StarryBeachBurstKind.Cloud) return;
        if (FirstContact) modifiers.SourceDamage *= 45f / 111f;
        else if (target != Target) modifiers.SourceDamage *= .5f;
    }

    public override void AI()
    {
        if (Age >= Impact + 24 || !Owner.active || Owner.dead) { Projectile.Kill(); return; }
        if (Kind == StarryBeachBurstKind.Cloud && Age <= Impact)
        {
            // The initiating shot may already have hit beyond the old player range.
            // Follow that target during travel, then limit movement after attachment.
            if (Target is NPC n && (Age < Arrival || n.WithinRange(Projectile.Center, 160)))
            {
                int left = Math.Max(1, Arrival - Age + 1);
                Vector2 desired = (n.Center - Projectile.Center) / left;
                desired.Y -= (left - 1) * .69f;
                Vector2 next = Projectile.Center + desired;
                if (Collision.CanHitLine(Projectile.Center, 1, 1, next, 1, 1))
                {
                    Projectile.velocity = desired;
                    Projectile.Center = next;
                }
            }
            if (Age == Arrival)
            {
                Sound(EndfieldSound.ShoreHit, Projectile.Center, .36f, .21f);
                if (IsOwner) Projectile.netUpdate = true;
            }
            if (Age == Impact)
            {
                ResetHits();
                Array.Clear(Projectile.localNPCImmunity);
                if (IsOwner) Projectile.netUpdate = true;
            }
        }
        else if (Kind == StarryBeachBurstKind.Execute && Age <= Impact)
        {
            if (Target is not NPC victim || !victim.WithinRange(Projectile.Center, 96) ||
                !Collision.CanHitLine(Owner.Center, 1, 1, victim.Center, 1, 1))
            { Projectile.Kill(); return; }
            Projectile.Center = victim.Center;
            Pose(1.35f - Age * .11f, true);
        }
        if (Age == Impact && Kind != StarryBeachBurstKind.Comet)
        {
            bool heavy = Kind != StarryBeachBurstKind.Hit;
            Sound(EndfieldSound.ShoreHit, Projectile.Center, heavy ? .45f : .21f, heavy ? -.3f : .12f);
        }
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Record(target)) return;
        if (Kind == StarryBeachBurstKind.Cloud && !FirstContact)
        {
            StarryBeachNPC.Root(target).GetGlobalNPC<StarryBeachNPC>().Corrode();
            EndfieldCombat.AddStagger(target, 10);
            if (First) State.GainCharge(12);
        }
        else if (Kind == StarryBeachBurstKind.Execute)
        {
            EndfieldCombat.Execute(target);
            EndfieldCombat.Recover(Owner, 30);
            State.GainCharge(8);
        }
    }
}

public sealed class StarryBeachParty : StarryBeachAttack
{
    internal const int Duration = 180;
    protected override int Lifetime => Duration;
    internal Vector2 CloudCenter { get; private set; }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if (!Owner.active || Owner.dead || (IsOwner && Owner.HeldItem.ModItem is not StarryBeach))
        { Projectile.Kill(); return; }
        Projectile.Center = Owner.MountedCenter;
        Vector2 up = -Vector2.UnitY * Owner.gravDir;
        float ceiling = Math.Max(0f, Perlica.WandererTargeting.ClearDistance(Projectile.Center, up, 176f) - 16f);
        CloudCenter = Projectile.Center + up * ceiling;
        Pose(1.26f + .15f * MathF.Sin(Age * .21f), true);
        if (Age == 0) Sound(EndfieldSound.ShoreRain, Projectile.Center, .59f, -.23f);
        if (Age % 12 == 4 && Age <= 154)
            Sound(EndfieldSound.ShoreThrow, CloudCenter, .19f, .13f + .16f * MathF.Sin(Age * .17f));
        if (!IsOwner || Age < 4 || Age > 154 || Age % 3 != 1) return;

        // A new random lane every three ticks. Alternating sides keeps both flanks covered.
        float side = Age % 6 == 1 ? -1f : 1f;
        float dx = side * Main.rand.NextFloat(10f, 302f);
        Vector2 from = CloudCenter + new Vector2(dx * .2f, 0);
        if (!Collision.CanHitLine(CloudCenter, 1, 1, from, 1, 1)
            || Collision.SolidCollision(from - new Vector2(12), 24, 24)) from = CloudCenter;
        float time = Main.rand.NextFloat(18, 26);
        float fall = Math.Max(0f, ceiling / time - .32f * (time + 1));
        Vector2 v = new((Projectile.Center.X + dx - from.X) / time, Owner.gravDir * fall);
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, v, ModContent.ProjectileType<StarryBeachComet>(),
            Projectile.damage, Projectile.knockBack * .45f, Projectile.owner, Owner.gravDir);
    }
}

public sealed class StarryBeachComet : StarryBeachAttack
{
    protected override int Lifetime => 32;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.width = Projectile.height = 23;
        Projectile.tileCollide = true;
    }

    public override bool? CanHitNPC(NPC target)
    {
        var root = StarryBeachNPC.Root(target).GetGlobalNPC<StarryBeachNPC>();
        return root.CanHitComet(Projectile.owner) ? base.CanHitNPC(target) : false;
    }

    public override void AI()
    {
        Projectile.velocity.Y += .64f * Projectile.ai[0];
        Projectile.rotation = Projectile.velocity.ToRotation();
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!IsOwner) return;
        StarryBeachNPC.Root(target).GetGlobalNPC<StarryBeachNPC>().LockComet(Projectile.owner);
        if (Record(target)) EndfieldCombat.AddStagger(target, 2);
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (IsOwner && oldVelocity.Y * Projectile.ai[0] > 0 && oldVelocity.Y != Projectile.velocity.Y
            && Main.rand.NextBool(10)) ReleaseShadows(Projectile.Center, 1);
        return true;
    }

    public override void OnKill(int timeLeft)
    {
        if (Owner.active && !Owner.dead) Burst(Projectile.Center, StarryBeachBurstKind.Comet);
    }
}

public sealed class StarryBeachShadow : StarryBeachAttack
{
    protected override int Lifetime => 600;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.friendly = false;
        Projectile.width = 26;
        Projectile.height = 26;
        Projectile.tileCollide = true;
        Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (oldVelocity.Y > 0 && Projectile.velocity.Y == 0) Projectile.velocity = Vector2.Zero;
        return false;
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead) { Projectile.Kill(); return; }
        Projectile.velocity.X *= .985f;
        Projectile.velocity.Y = Math.Min(8, Projectile.velocity.Y + .24f);
        if (Age < 22 || Main.netMode == NetmodeID.MultiplayerClient) return;
        foreach (Player collector in Main.ActivePlayers)
        {
            if (!MedicHealingNet.Allied(Owner, collector) || !Projectile.Hitbox.Intersects(collector.Hitbox)) continue;
            Player patient = collector;
            if (collector.statLife >= collector.statLifeMax2)
            {
                float lowest = 1f;
                foreach (Player ally in Main.ActivePlayers)
                {
                    if (!MedicHealingNet.Allied(Owner, ally) || !ally.WithinRange(collector.Center, 480f)
                        || !Collision.CanHitLine(collector.Center, 1, 1, ally.Center, 1, 1)) continue;
                    float fraction = ally.statLife / (float)ally.statLifeMax2;
                    if (fraction >= lowest) continue;
                    patient = ally;
                    lowest = fraction;
                }
            }
            if (MedicHealingNet.Heal(Owner, patient, Math.Clamp(patient.statLifeMax2 / 40, 3, 14), 30) <= 0) continue;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, Projectile.identity, Projectile.owner);
            Projectile.Kill();
            return;
        }
    }
}
