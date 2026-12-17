using ArknightsMod.Content;
using ArknightsMod.Content.Items.Weapons.Vanguard;
using ArknightsMod.Content.Projectiles.Vanguard.Spears;
using Terraria;
using Terraria.Audio;
using ArknightsMod.Content.Items.Weapons.Charged;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Players;

public sealed class VanguardSpearPlayer : ModPlayer, global::ArknightsMod.Players.IProbabilityDodgeSource, global::ArknightsMod.Players.IGuaranteedAvoidanceSource
{
    public global::ArknightsMod.Players.GuaranteedAvoidanceState? GuaranteedAvoidance => ActiveCharge == null ? null
        : new("先锋长枪·冲锋保护", ActiveCharge.ProtectsContact, "仅有效冲锋阶段免疫敌怪碰撞");

    public string DodgeName => "格拉尼长枪";
    public double DodgeChance => Player.HeldItem.ModItem is VanguardSpearWeapon { Kind: VanguardSpearKind.Grani } ? .20 : 0;

    public VanguardChargeCooldown Cooldown { get; private set; } = new();
    internal VanguardLanceCharge ActiveCharge { get; set; }
    // Read the held input before movement, independently of native alternate-use timers.
    // Only the owning client reads its controls; remote charges follow projectile/player sync.
    internal bool ChargeHeld => global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.TryGetNativeDashHeld(Player, out bool held)
        ? held : Player.whoAmI == Main.myPlayer && ChargedOperatorWeapon.SecondaryHeld(Player)
        && ChargedOperatorWeapon.WorldInputAllowed(Player) && !Main.blockMouse;
    public override void PreUpdateMovement()
    {
        if (Player.whoAmI == Main.myPlayer) ActiveCharge?.ApplyMovement(Player);
    }
    public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => ActiveCharge?.ProtectsContact != true;
    private bool skillKeyDown, wasReady;
    internal int ReadyFlash;
    public override void Initialize() => Cooldown = new();
    public override void UpdateDead()
    {
        Cooldown.Tick(); ReadyFlash = 0;
        skillKeyDown = wasReady = false;
    }
    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead) return;
        Cooldown.Tick();
        if (ReadyFlash > 0) ReadyFlash--;
        if (Player.HeldItem.ModItem is not VanguardSpearWeapon weapon)
        { skillKeyDown = false; return; }
        if (Cooldown.Ready && !wasReady)
        {
            ReadyFlash = 24;
            SoundEngine.PlaySound(SoundID.MaxMana with { Volume = .32f, Pitch = .35f }, Player.Center);
            VanguardSpearVfx.Ready(Player, weapon.Kind);
        }
        wasReady = Cooldown.Ready;
        if (weapon.Kind == VanguardSpearKind.Bagpipe) global::ArknightsMod.Content.Projectiles.Vanguard.Bagpipe.BagpipeVfx.Tick(Player);
        bool pressed = ArknightsKeybinds.SkillActivatePressed(Player);
        if (pressed && !skillKeyDown && !Player.CCed && !Player.noItems)
        {
            WeaponPlayer skills = Player.GetModPlayer<WeaponPlayer>();
            if (skills.CurrentSkill?.AutoTrigger == false) Activate(skills, weapon.Kind);
        }
        skillKeyDown = pressed;
    }
    // Snapshot skill state at the start of an action. Changing the skill slot cannot mutate
    // an active charge or consume S2 stock when a charge was refused.
    internal int AttackSkill(VanguardSpearKind kind, bool charge)
    {
        WeaponPlayer skills = Player.GetModPlayer<WeaponPlayer>();
        if (NecrosisPlayer.BlocksSkill(Player)) return skills.SkillActive ? skills.Skill + 1 : 0;
        if (kind == VanguardSpearKind.Bagpipe && skills.Skill == 1)
        {
            if (charge || skills.StockCount <= 0) return 0;
            skills.DelStockCount(); // one stored S2 charge per melee action, never per enemy
            return 2;
        }
        if (kind == VanguardSpearKind.WildMane && skills.Skill == 0)
            Activate(skills, kind);
        return skills.SkillActive ? skills.Skill + 1 : 0;
    }
    private void Activate(WeaponPlayer skills, VanguardSpearKind kind)
    {
        if (skills.CurrentSkill == null || skills.SkillActive || skills.StockCount <= 0) return;
        skills.SkillActive = true; skills.SkillTimer = 0; skills.DelStockCount();
        SoundEngine.PlaySound(SoundID.Item4 with { Volume = .5f }, Player.Center);
        VanguardSpearVfx.Ready(Player, kind);
        if (kind == VanguardSpearKind.Bagpipe) global::ArknightsMod.Content.Projectiles.Vanguard.Bagpipe.BagpipeVfx.SkillStart(Player, skills.Skill);
    }
    public override void PostUpdateEquips()
    {
        if (Player.HeldItem.ModItem is not VanguardSpearWeapon weapon) return;
        WeaponPlayer skills = Player.GetModPlayer<WeaponPlayer>();
        if (!skills.SkillActive) return;
        if (weapon.Kind == VanguardSpearKind.Grani)
        {
            Player.statDefense *= skills.Skill == 0 ? 2f : 1.8f;
            if (skills.Skill == 1) Player.noKnockback = true;
        }
        else if (weapon.Kind == VanguardSpearKind.Bagpipe && skills.Skill == 2)
            Player.statDefense *= 2.2f;
    }
    public void OnProbabilityDodge(Player.HurtInfo info)
    {
        Player.immune = true; Player.immuneTime = 30;
        VanguardSpearVfx.Ready(Player, VanguardSpearKind.Grani);

    }
}
