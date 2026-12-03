using System;
using ArknightsMod.Content.Projectiles.Guard.Talulah;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Guard.Talulah;

public sealed class TalulahCombatPlayer : ModPlayer
{
    private const int CounterDuration = 300;
    private const int ShelterDuration = 62;
    private int counterStacks;
    private int counterTime;
    private int shelterTime;
    private bool counterPending;

    private WeaponPlayer Skills => Player.GetModPlayer<WeaponPlayer>();
    private bool Holding => Player.HeldItem.ModItem is TalulahSword;
    internal float CounterPower => 1f + .14f * counterStacks;
    internal bool CoronaActive => Holding && Skills.Skill == 2 && Skills.SkillActive;
    internal bool CoronaChanneling => Holding && (Player.whoAmI == Main.myPlayer
        ? CoronaActive
        : Player.ownedProjectileCounts[ModContent.ProjectileType<TalulahChannel>()] > 0);

    internal bool TriggerWhiteNight()
    {
        if (!Holding || Skills.Skill != 0 || Skills.SkillActive || Skills.StockCount <= 0 || Skills.SkillRecoveryBlocked)
            return false;
        Skills.SkillActive = true;
        Skills.SkillTimer = 0;
        Skills.DelStockCount();
        return true;
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!Holding || Player.dead || Player.CCed || Skills.Skill != 2
            || !ArknightsKeybinds.SkillActivatePressed(Player) || !ArknightsKeybinds.SkillActivate.JustPressed)
            return;

        if (Skills.SkillActive)
        {
            Skills.SkillActive = false;
            return;
        }
        if (Skills.StockCount <= 0 || Skills.SkillRecoveryBlocked)
            return;

        Skills.SkillActive = true;
        if (!Skills.SkillActive)
            return;
        Skills.DelStockCount();
        Skills.SkillTimer = 0;
        Vector2 aim = (Main.MouseWorld - Player.MountedCenter).SafeNormalize(Vector2.UnitX * Player.direction);
        float facing = aim.X < -.08f ? -1 : aim.X > .08f ? 1 : Player.direction;
        float time = Skills.CurrentSkill.CurrentLevelData.ActiveTime * 60f * WeaponPlayer.ActiveDurationMultiplier;
        Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.MountedCenter,
            new Vector2(facing, 0), ModContent.ProjectileType<TalulahChannel>(),
            Player.GetWeaponDamage(Player.HeldItem), Player.GetWeaponKnockback(Player.HeldItem),
            Player.whoAmI, time);
    }

    public override void PostUpdate()
    {
        if (!Holding || Skills.Skill != 1)
        {
            counterStacks = counterTime = shelterTime = 0;
            return;
        }
        if (shelterTime > 0)
            shelterTime--;
        if (counterTime > 0 && --counterTime == 0)
            counterStacks = 0;
    }

    public override void PostUpdateEquips()
    {
        if (Holding && Skills.Skill == 1)
            Player.statDefense += 7 * counterStacks;
    }

    public override void UpdateDead()
    {
        counterStacks = counterTime = shelterTime = 0;
        counterPending = false;
    }

    private static bool HostileSource(Player.HurtInfo info)
    {
        if (info.PvP || info.DamageSource == null)
            return false;
        int npc = info.DamageSource.SourceNPCIndex;
        int projectile = info.DamageSource.SourceProjectileLocalIndex;
        if ((uint)npc < Main.maxNPCs && Main.npc[npc].active && !Main.npc[npc].friendly)
            return true;
        return (uint)projectile < Main.maxProjectiles && Main.projectile[projectile].hostile;
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        counterPending = false;
        if (Player.whoAmI != Main.myPlayer || !Holding || Skills.Skill != 1)
            return;
        modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
        {
            if (info.Cancelled || !HostileSource(info))
                return;
            counterPending = shelterTime == 0 && !Skills.SkillActive && Skills.StockCount > 0 && !Skills.SkillRecoveryBlocked;
            float shelter = counterPending ? .78f : .78f * MathHelper.Clamp((shelterTime - 1) / 49f, 0f, 1f);
            if (shelter > 0f)
                info.Damage = Math.Max(1, (int)MathF.Ceiling(info.Damage * (1f - shelter)));
        };
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (!counterPending || Player.whoAmI != Main.myPlayer || !Holding || Skills.Skill != 1
            || Skills.StockCount <= 0 || !HostileSource(info))
            return;

        counterPending = false;
        Skills.SkillActive = true;
        Skills.SkillTimer = 0;
        Skills.DelStockCount();
        shelterTime = ShelterDuration;
        counterTime = CounterDuration;
        counterStacks = Math.Min(counterStacks + 1, 3);

        NPC target = null;
        if (info.DamageSource.TryGetCausingEntity(out var entity) && entity is NPC npc && npc.CanBeChasedBy()
            && Vector2.DistanceSquared(npc.Center, Player.Center) < 1280f * 1280f)
            target = npc;
        if (target == null)
        {
            float nearest = 185f * 185f;
            foreach (NPC enemy in Main.ActiveNPCs)
            {
                float distance = Vector2.DistanceSquared(enemy.Center, Player.Center);
                if (!enemy.CanBeChasedBy() || distance >= nearest
                    || !Collision.CanHitLine(Player.position, Player.width, Player.height, enemy.position, enemy.width, enemy.height))
                    continue;
                target = enemy;
                nearest = distance;
            }
        }

        var source = Player.GetSource_ItemUse(Player.HeldItem);
        Vector2 feet = Player.Center + new Vector2(0f, Player.height * .44f * Player.gravDir);
        TalulahImpact.Spawn(source, feet, Player.whoAmI, TalulahImpactKind.Shelter, volley: (int)Player.gravDir);
        if (target != null)
        {
            int damage = (int)(Player.GetWeaponDamage(Player.HeldItem) * CounterPower * 1.85f);
            TalulahImpact.Spawn(source, target.Center, Player.whoAmI, TalulahImpactKind.Counter, damage);
        }
    }
}
