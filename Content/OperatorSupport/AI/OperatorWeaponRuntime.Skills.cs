using System;
using ArknightsMod.Players;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal readonly record struct SquadSkillStatus(int Skill, float Progress, bool Active, bool Ready, bool Pending);

// A command belongs to this live actor. Withdrawal, changing skills or switching to
// automatic cannot replay a click on a replacement actor. Only the choice and mode persist.
internal sealed partial class OperatorWeaponRuntime
{
    private bool manual, issued, spawningExtraShot;
    private int commandTicks, commandSkill;
    private int artSlot, artTime, artCooldown, recoveryLength;
    private SquadArt art;

    private static bool NativeReady(WeaponPlayer wp) => wp.StoredCharges > 0 ||
        wp.CurrentSkill?.UsesCustomCharge == true && wp.SkillChargeMax > 0 && wp.SkillCharge >= wp.SkillChargeMax;

    internal static OperatorWeaponRuntime Deployed(Player owner, int id)
    {
        if (owner == null || !Available) return null;
        foreach (var runtime in BySlot.Values)
        {
            if (runtime.actorOwner != owner.whoAmI || runtime.ammoProfileId != id || runtime.fighter == null ||
                !Main.projectile.IndexInRange(runtime.actorIndex)) continue;
            Projectile p = Main.projectile[runtime.actorIndex];
            if (p.active && p.owner == owner.whoAmI && p.identity == runtime.actorIdentity &&
                p.ModProjectile is FieldOperator { Terminal: null, IsInTransit: false } field && field.Combat == runtime)
                return runtime;
        }
        return null;
    }

    internal SquadSkillStatus Status()
    {
        if (artSlot != 0)
            return new(artSlot, artTime > 0 ? artTime / (float)art.Duration :
                1 - artCooldown / (float)Math.Max(1, recoveryLength), artTime > 0,
                artTime == 0 && artCooldown == 0, commandTicks > 0);
        var wp = fighter.GetModPlayer<WeaponPlayer>();
        if (wp.CurrentSkill == null) return default;
        bool ready = NativeReady(wp) && !wp.SkillRecoveryBlocked && !wp.SkillActive;
        float progress = ready || wp.SkillActive ? 1f : Math.Clamp(wp.SkillCharge / (float)Math.Max(1, wp.SkillChargeMax), 0, 1);
        return new(wp.Skill + 1, progress, wp.SkillActive, ready, commandTicks > 0);
    }

    internal bool Command(Player owner)
    {
        if (owner == null || owner.dead || !OperatorSkillSettings.IsManual(owner, ammoProfileId) ||
            Deployed(owner, ammoProfileId) != this) return false;
        var state = Status();
        if (state.Pending || !state.Ready || state.Skill != OperatorSkillSettings.Selected(owner, ammoProfileId)) return false;
        commandSkill = state.Skill;
        commandTicks = 240;
        skillRetry = 0;
        return true;
    }

    internal void CancelCommand()
    {
        commandSkill = commandTicks = 0;
        issued = false;
        if (fighter != null && manual) fighter.GetModPlayer<WeaponPlayer>().ReserveOperatorCharges(true);
    }

    private void BeginSkillFrame(Player owner, OperatorProfile profile, WeaponPlayer wp, bool sentry)
    {
        manual = !sentry && OperatorSkillSettings.IsManual(owner, profile.Id);
        if (commandTicks > 0 && (!manual || commandSkill != OperatorSkillSettings.Selected(owner, profile.Id) ||
            --commandTicks == 0 || issued && !wp.AwaitingOperatorSpend)) CancelCommand();
        wp.ReserveOperatorCharges(manual, manual && issued);
    }

    private void FinishSkillFrame(WeaponPlayer wp)
    {
        if (manual && issued && (!wp.AwaitingOperatorSpend || wp.SkillActive || !NativeReady(wp)))
            CancelCommand();
    }

    private void UpdateSquadArt(Player owner, OperatorProfile profile, bool moment)
    {
        if (artTime > 0 && --artTime == 0)
        {
            artCooldown = recoveryLength = art.Recovery;
            art = null;
        }
        if (artTime == 0)
        {
            artSlot = OperatorSkillSettings.Selected(owner, profile.Id);
            if (artCooldown > 0) artCooldown--;
            else if (moment && (!manual || commandTicks > 0))
            {
                art = SquadArts.Find(profile.Id, artSlot);
                if (art == null) return;
                artTime = art.Duration;
                CancelCommand();
                SquadArts.Start(fighter, art);
            }
        }
        if (art == null) return;
        var damageClass = fighter.HeldItem.DamageType;
        fighter.GetDamage(damageClass) *= art.Damage;
        fighter.GetAttackSpeed(damageClass) *= art.Speed;
    }

    internal static void ApplySquadShot(Projectile projectile)
    {
        if (!TryResolve(projectile.owner, out var r) || r.art == null) return;
        if (r.art.Arts)
            projectile.GetGlobalProjectile<global::ArknightsMod.Systems.Gameplay.Damage.ArtsProjectileMarker>().IsArtsDamage = true;
        if (r.spawningExtraShot) return;
        // NewProjectile calls OnSpawn synchronously, before all ai fields are reliable.
        r.spawningExtraShot = true;
        try { SquadArts.OnShot(r.fighter, r.art, projectile); }
        finally { r.spawningExtraShot = false; }
    }
}
