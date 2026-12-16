using System;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Projectiles.Phalanx;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class FieldOperator
{
    internal AdvancedOperatorDispatcher Terminal { get; private set; }

    internal void Deploy(AdvancedOperatorDispatcher terminal, Vector2 feet, int facing)
    {
        Terminal = terminal;
        direction = facing;
        Projectile.Resize(AdvancedDeployment.Width, AdvancedDeployment.Height);
        Projectile.Bottom = feet;
        transitAnchor = Projectile.Center;
        Projectile.sentry = true;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Summon;
        Projectile.originalDamage = AdvancedOperatorDispatcher.Data(Id).Attack;
        presentation = new AdvancedPerformance(Id, Projectile, weapon);
    }

    public override bool ShouldUpdatePosition() => Terminal == null;

    private bool StillSelected(Player owner)
    {
        int slot = (int)Projectile.ai[1];
        if (!Terminal.Enabled(slot) || AdvancedOperatorDispatcher.Roster[slot] != Id) return false;
        // Switching weapons is allowed. Dropping the terminal ends its dispatch.
        if (Main.mouseItem?.ModItem == Terminal) return true;
        for (int i = 0; i < 50; i++)
            if (owner.inventory[i].ModItem == Terminal) return true;
        return false;
    }

    private void UpdateSentry(Player owner, OperatorProfile profile)
    {
        Vector2 top = transitAnchor - Projectile.Size * .5f;
        if (owner.dead || !StillSelected(owner) ||
            !OperatorTerrain.TrySupport(top, Projectile.width, Projectile.height, 1, 2f, out Vector2 footing) ||
            Math.Abs(footing.Y - top.Y) > .5f)
        {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 20;
        Projectile.velocity = Vector2.Zero;
        if (RunTransit(owner)) return;
        Projectile.Center = transitAnchor;
        var orders = owner.GetModPlayer<OperatorAttackOrderPlayer>();
        // A defender keeps its wall even when commanded to hold fire.
        bool armed = orders.AllowsSentryAttack(Id);
        Item template = ContentSamples.ItemsByType[profile.WeaponType];
        bool mortar = OperatorAim.IsMortar(template);
        float reach = template.ModItem is PhalanxStaff staff ? PhalanxWave.BaseRadius(staff.Tier)
            : mortar ? ArtilleryBallistics.MaximumRange - 24f : profile.Reach;
        float wallRange = Math.Max(OperatorWeaponTerrain.WallRange(template), weapon.ActiveWallSkillRange);
        if (wallRange > 0) reach = wallRange;
        NPC target = armed ? ChooseTarget(owner, reach, mortar, wallRange > 0, false, orders, Projectile.originalDamage) : null;
        if (target != null && Math.Abs(target.Center.X - Projectile.Center.X) > 3f)
            direction = Math.Sign(target.Center.X - Projectile.Center.X);
        weapon.Tick(Projectile, owner, profile, target, target != null, canStartCharge: true,
            allowOffense: armed, fieldFacing: direction);
    }
}

public sealed class AdvancedSentrySystem : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ) On_Projectile.TurretShouldPersist += KeepSquad;
    }

    // The five dispatch slots are separate from maxTurrets. Ordinary sentries keep
    // their native cap even when equipment changes rescan all active projectiles.
    private static bool KeepSquad(On_Projectile.orig_TurretShouldPersist orig, Projectile p) =>
        p.ModProjectile is FieldOperator { Terminal: not null } || orig(p);

    public override void OnWorldUnload() => AdvancedDeployment.Cancel();

    public override void PostUpdateNPCs()
    {
        if (!OperatorWeaponRuntime.Available) return;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is not FieldOperator { Terminal: not null, IsInTransit: false } op ||
                !OperatorTactics.IsDefender(op.OperatorId)) continue;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.townNPC || npc.isLikeATownNPC || npc.CountsAsACritter ||
                    npc.damage <= 0 && !npc.CanBeChasedBy()) continue;
                if (!Block(p.Hitbox, npc.oldPosition, npc.position, npc.width, npc.height, out float x)) continue;
                npc.position.X = x;
                if (npc.velocity.X * (npc.Center.X - p.Center.X) < 0) npc.velocity.X = 0;
                npc.collideX = true;
            }
        }
    }

    // Sweep each enemy separately so a dash cannot skip a wall between frames.
    // Only the horizontal component is stopped. Enemies may still jump over it.
    internal static bool Block(Rectangle wall, Vector2 from, Vector2 to, int width, int height, out float x)
    {
        bool left = from.X + width * .5f < wall.Center.X;
        x = left ? wall.Left - width : wall.Right;
        if (left ? to.X <= x : to.X >= x) return false;
        float dx = to.X - from.X;
        float t = dx == 0 ? 1f : Math.Clamp((x - from.X) / dx, 0f, 1f);
        float y = MathHelper.Lerp(from.Y, to.Y, t);
        return y < wall.Bottom && y + height > wall.Top;
    }
}
