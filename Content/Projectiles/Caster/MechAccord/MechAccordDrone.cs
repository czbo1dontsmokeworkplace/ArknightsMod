using System;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.MechAccord;

public class MechAccordDrone : ModProjectile
{
    // ai[0] parent identity, ai[1] 0 docked / -1 returning / NPC index + 1, ai[2] formation slot.
    private MechAccordHeldStaff parent;
    private int streak, failures, lockedType, flash, retry;
    private float cooldown;
    private bool released;
    private byte step;
    public override void SendExtraAI(System.IO.BinaryWriter writer) => writer.Write(step);
    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        byte next = reader.ReadByte();
        if (next != step) flash = 10;
        step = next;
    }

    private Vector2 BeaconPoint(NPC target)
    {
        // Golden-angle steps keep satellites apart, even on the same target.
        float theta = Slot * MathHelper.TwoPi / 3f + step * 2.399963f;
        return target.Center + theta.ToRotationVector2() * Math.Clamp(60 + target.width * .38f, 74, 153);
    }

    private int Slot => (int)Projectile.ai[2];
    private int Lock => (int)Projectile.ai[1] - 1;
    public bool HasLockedTarget => Lock >= 0 && Lock < Main.maxNPCs && Main.npc[Lock].active;
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 26;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.netImportant = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 30;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    private void SetTarget(NPC n, bool returning = false)
    {
        int next = n != null ? n.whoAmI + 1 : returning ? -1 : 0;
        if (next == Projectile.ai[1] && (n == null || n.type == lockedType)) return;
        streak = 0;
        lockedType = n?.type ?? -1;
        Projectile.ai[1] = next;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        bool owner = player.whoAmI == Main.myPlayer;
        if (parent == null)
        {
            foreach (var p in Main.ActiveProjectiles)
                if (p.owner == player.whoAmI && p.identity == (int)Projectile.ai[0] &&
                    p.ModProjectile is MechAccordHeldStaff staff) { parent = staff; break; }
            if (parent == null) return;
        }
        if (!parent.Projectile.active || parent.Projectile.ModProjectile != parent ||
            player.HeldItem.ModItem is not MechAccordStaffBase weapon || weapon.Kind != parent.Kind)
        { Projectile.Kill(); return; }
        Projectile.timeLeft = 30;
        if (flash > 0) flash--;
        if (cooldown > 0) cooldown--;
        bool retiring = Slot >= parent.UnitCount;
        float time = Main.GameUpdateCount * .055f + Slot * 2.1f;
        Vector2 home = player.MountedCenter + new Vector2((-28 + Slot * 24) * player.direction,
            (-37 - (Slot == 1 ? 14 : 0) + MathF.Sin(time) * 3) * player.gravDir);
        NPC n = HasLockedTarget ? Main.npc[Lock] : null;
        if (owner)
        {
            if (released != parent.Released)
            {
                SetTarget(null, released && Lock >= 0);
                released = parent.Released;
                cooldown = 0;
                failures = retry = 0;
            }
            if (Lock >= 0 && (n == null || n.type != lockedType || !n.CanBeChasedBy() ||
                released && n.DistanceSQ(player.Center) > parent.ScanRadius * parent.ScanRadius))
                SetTarget(null, released);
            if (Lock == -2 && Projectile.Distance(home) < 9) SetTarget(null);
            if (Lock != -2)
            {
                if (retiring) { Projectile.Kill(); return; }
                if (!released) SetTarget(parent.Target);
                else if (Lock == -1 && retry-- <= 0)
                {
                    SetTarget(parent.Acquire(player));
                    retry = 5;
                }
            }
            n = HasLockedTarget ? Main.npc[Lock] : null;
        }
        bool chasing = parent.Released && n != null;
        bool beacon = weapon.Kind == UnitKind.Goldenglow;
        float side = n != null && n.Center.X < player.Center.X ? -1 : 1;
        Vector2 goal = chasing ? n.Center + new Vector2((Slot switch { 0 => -53, 1 => 43, _ => -6 }) * side,
            -31 - Math.Min(n.height * .35f, 50) - (Slot == 2 ? 45 : 0) + MathF.Sin(time) * 6) : home;
        if (beacon && chasing)
        {
            goal = BeaconPoint(n);
            Projectile.Center = goal;
        }
        Vector2 delta = goal - Projectile.Center;
        float speed = Math.Max(24, delta.Length() / 24);
        Projectile.velocity = delta.SafeNormalize(Vector2.Zero) * Math.Min(delta.Length() * .3f, speed);
        Projectile.Center += Projectile.velocity;
        Projectile.spriteDirection = n == null ? player.direction : n.Center.X >= Projectile.Center.X ? 1 : -1;
        Projectile.rotation = n == null ? MathF.Sin(time) * .12f : (n.Center - Projectile.Center).ToRotation();
        if (!owner || n == null || retiring) return;
        if (released ? cooldown > 0 || delta.LengthSquared() > 55 * 55 : !parent.Fire) return;

        cooldown = parent.Period;
        flash = 10;
        var skills = player.GetModPlayer<WeaponPlayer>();
        float cap = MechAccordStaffBase.DroneCap(parent.Mode, MechAccordStaffBase.Rank(skills));
        float power = Math.Min(cap, .2f + .15f * streak++);
        bool explode = released && weapon.Kind == UnitKind.Goldenglow && weapon.EliteStage >= 1 &&
            (++failures >= 40 || Main.rand.NextFloat() < failures * .015f);
        if (explode) power = weapon.EliteStage >= 2 ? 3f : 2f;
        MechAccordShot.Launch(player, weapon, Projectile.Center, n, parent.Mode, power, true, explode);
        if (!beacon) return;
        // Launch() already captured the previous emitter, so the lightning
        // remains in place as the drone folds to its next firing point.
        step++;
        Projectile.velocity = Vector2.Zero;
        if (explode)
        {
            failures = 0;
            SetTarget(null, true);
            retry = Math.Max(12, (int)parent.Period);
            Projectile.Center = home;
        }
        else Projectile.Center = released ? BeaconPoint(n) : home + new Vector2((step % 2 == 0 ? -1 : 1) * 25, -8);
        Projectile.netUpdate = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (parent != null) AccordArt.Unit(parent, Projectile, flash / 10f);
        return false;
    }
}
