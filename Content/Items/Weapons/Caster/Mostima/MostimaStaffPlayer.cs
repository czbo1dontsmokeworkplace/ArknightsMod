using ArknightsMod.Content.Projectiles.Caster.Mostima;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Caster.Mostima;

public sealed class MostimaStaffPlayer : ModPlayer
{
    internal int Field = -1;
    private void UpdateField()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead || Player.HeldItem.ModItem is not MostimaStaff
            || !MostimaStaff.SkillActive(Player, 2)) return;
        int type = ModContent.ProjectileType<MostimaField>();
        if (Player.ownedProjectileCounts[type] == 0)
            Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.MountedCenter,
                MostimaStaff.Aim(Player), type, 0, 0, Player.whoAmI);
    }
    private bool keyConsumed;
    private ulong nextPulse;

    // Releasing and starting a new channel must not skip the recovery after a paid hit.
    internal bool CanWindUp => (ulong)Main.GameUpdateCount + MostimaClockwork.MoveTicks - 1 >= nextPulse;
    internal void RecordPulse() => nextPulse = (ulong)Main.GameUpdateCount + MostimaClockwork.BeatTicks;
    public override void OnEnterWorld() => nextPulse = 0;

    internal void TryActivate()
    {
        if (Player.whoAmI != Main.myPlayer || keyConsumed || Player.HeldItem.ModItem is not MostimaStaff
            || Player.dead || Player.CCed || Player.noItems) return;
        keyConsumed = true;
        WeaponPlayer s = Player.GetModPlayer<WeaponPlayer>();
        if (s.Skill is < 0 or > 2 || s.CurrentSkill?.Key.Item != nameof(MostimaStaff)
            || s.SkillActive || s.StockCount <= 0) return;
        if (s.Skill == 1 && !CastTimeLock(s)) return;
        s.DelStockCount();
        s.SkillActive = true;
        s.SkillTimer = 0;
        SoundEngine.PlaySound(SoundID.Item29 with { Volume = .6f, Pitch = -.35f }, Player.Center);
    }
    private bool CastTimeLock(WeaponPlayer skills)
    {
        Vector2 center = Main.MouseWorld;
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y)) return false;
        int duration = (int)System.MathF.Ceiling(skills.CurrentSkill.CurrentLevelData.ActiveTime *
            60f * WeaponPlayer.ActiveDurationMultiplier);
        if (duration <= 0 || !MostimaStaff.PayCastMana(Player)) return false;
        Item staff = Player.HeldItem;
        int level = skills.CurrentSkill.ForceReplaceLevel ?? skills.CurrentSkill.Level;
        float scale = level switch
        {
            <= 1 => .8f, 2 => .9f, 3 or 4 => 1f, 5 => 1.1f,
            6 or 7 => 1.2f, 8 or 9 => 1.3f, _ => 1.4f
        };
        int index = Projectile.NewProjectile(Player.GetSource_ItemUse(staff), center, Vector2.Zero,
            ModContent.ProjectileType<MostimaTimeLock>(), System.Math.Max(1, (int)(Player.GetWeaponDamage(staff) * scale)),
            0f, Player.whoAmI, duration, 0f, 60f * WeaponPlayer.ActiveDurationMultiplier);
        if (!Main.projectile.IndexInRange(index)) return false;
        Projectile field = Main.projectile[index];
        field.CritChance = Player.GetWeaponCrit(staff);
        field.netUpdate = true;
        // Cast independently of both mouse buttons. Retire an old channel on this frame.
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != Player.whoAmI || p == field) continue;
            if (p.ModProjectile is MostimaCrossBurst or MostimaFocus or MostimaTimeLock)
                p.Kill();
        }
        Player.itemTime = Player.itemAnimation = 0;
        return true;
    }

    public override void PostUpdate()
    {
        if (!ArknightsKeybinds.SkillActivatePressed(Player)) keyConsumed = false;
        else TryActivate();
        UpdateField();
    }
}
