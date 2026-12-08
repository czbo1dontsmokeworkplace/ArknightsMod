using System;
using ArknightsMod.Common.UI.HeadBars;
using ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Items.BossArsenal.BossKeepsakes;

[Flags]
internal enum Keepsake : byte
{
    FrostTouch = 1, CrystalTear = 2, GlacialEmbrace = 4, WinterKiss = 8,
    AirRaidIndicator = 16, MechanicalCore = 32, MilitaryRadio = 64, SmokeMine = 128
}

public abstract class BossKeepsake : ModItem
{
    internal abstract Keepsake Effect { get; }
    protected abstract Point ArtSize { get; }
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override void SetDefaults()
    {
        Item.width = ArtSize.X; Item.height = ArtSize.Y;
        Item.accessory = true; Item.rare = ItemRarityID.Pink; Item.value = Item.sellPrice(gold: 4);
    }
    public override void UpdateAccessory(Player player, bool hideVisual)
        => player.GetModPlayer<BossKeepsakePlayer>().Equip(Effect, hideVisual);
}

public sealed class FrostCaress : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.FrostTouch;
    protected override Point ArtSize => new(32, 32);
}
public sealed class CrystalTear : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.CrystalTear;
    protected override Point ArtSize => new(60, 52);
}
public sealed class GlacialEmbrace : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.GlacialEmbrace;
    protected override Point ArtSize => new(32, 32);
}
public sealed class WinterScarKiss : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.WinterKiss;
    protected override Point ArtSize => new(38, 36);
}
public sealed class AirRaidIndicator : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.AirRaidIndicator;
    protected override Point ArtSize => new(40, 32);
}
public sealed class EvilMachineCore : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.MechanicalCore;
    protected override Point ArtSize => new(56, 44);
}
public sealed class AdvancedMilitaryRadio : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.MilitaryRadio;
    protected override Point ArtSize => new(40, 40);
}
public sealed class SmokebaitMine : BossKeepsake
{
    internal override Keepsake Effect => Keepsake.SmokeMine;
    protected override Point ArtSize => new(36, 40);
}

public sealed class BossKeepsakePlayer : ModPlayer
{
    internal const int CycleTicks = 900, ActiveTicks = 300;
    internal const float CoreMultiplier = 1.75f;
    private Keepsake equipped;
    private Keepsake visible;
    private int phase, glacialCooldown, lifeCooldown, smokeCooldown, smokeTime, markCooldown, markTime;
    private int marked = -1, markedType;
    private bool started;
    private ulong lastClockTick = ulong.MaxValue;

    internal bool CoreEquipped => Has(Keepsake.MechanicalCore);
    internal bool CoreActive => CoreEquipped && Player.active && !Player.dead && phase < ActiveTicks;
    internal bool CoreCosmetic => CoreActive && (visible & Keepsake.MechanicalCore) != 0;
    internal int CorePhase => phase;
    internal float HeadProgress => CoreActive ? (ActiveTicks - phase) / (float)ActiveTicks
        : (phase - ActiveTicks) / (float)(CycleTicks - ActiveTicks);

    private bool Has(Keepsake flag) => (equipped & flag) != 0;
    internal void Equip(Keepsake flag, bool hideVisual)
    {
        equipped |= flag;
        if (!hideVisual) visible |= flag;
    }

    public override void ResetEffects()
    {
        equipped = visible = 0;
        Advance();
    }

    public override void UpdateDead()
    {
        equipped = visible = 0;
        Advance(); // Pausing through death would let a revive grant a fresh activation.
        smokeTime = markTime = 0;
    }

    private void Advance()
    {
        ulong tick = Main.GameUpdateCount;
        if (tick == lastClockTick) return;
        lastClockTick = tick;
        if (started) phase = (phase + 1) % CycleTicks; // advances even while unequipped
        if (glacialCooldown > 0) glacialCooldown--;
        if (lifeCooldown > 0) lifeCooldown--;
        if (smokeCooldown > 0) smokeCooldown--;
        if (smokeTime > 0) smokeTime--;
        if (markCooldown > 0) markCooldown--;
        if (markTime > 0) markTime--;
    }

    public override void PostUpdateEquips()
    {
        if (!Player.active || Player.dead) return;
        if (CoreEquipped)
        {
            started = true;
            if (CoreActive) Player.GetDamage(DamageClass.Generic) *= CoreMultiplier;
        }
        if (Has(Keepsake.FrostTouch))
            Player.buffImmune[BuffID.Frostburn] = Player.buffImmune[BuffID.Frostburn2] = Player.buffImmune[BuffID.Chilled] = true;
        if (Has(Keepsake.CrystalTear))
        {
            Player.statManaMax2 += 40;
            Player.manaCost -= .12f;
        }
        if (Has(Keepsake.GlacialEmbrace)) Player.statDefense += 9;
        if (Has(Keepsake.WinterKiss)) Player.GetCritChance(DamageClass.Generic) += 7f;
        if (Has(Keepsake.MilitaryRadio))
        {
            Player.maxMinions++;
            Player.GetDamage(DamageClass.Summon) += .08f;
        }
        if (Has(Keepsake.SmokeMine) && smokeTime > 0)
        {
            Player.moveSpeed += .24f;
            Player.aggro -= 400;
        }
    }

    private bool IsMarked(NPC target) => markTime > 0 && target.whoAmI == marked && target.type == markedType;
    private static bool Enemy(NPC target) => target.active && !target.friendly && !target.dontTakeDamage
        && target.type != NPCID.TargetDummy;

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Has(Keepsake.AirRaidIndicator) && IsMarked(target) && Enemy(target))
            modifiers.FinalDamage *= 1.14f;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone <= 0 || !Enemy(target)) return;
        if (Has(Keepsake.FrostTouch))
        {
            target.AddBuff(BuffID.Frostburn2, 150);
            if (!Main.dedServ && Player.whoAmI == Main.myPlayer && target.HasBuff(BuffID.Frostburn2))
                FrostNovaEleumVfx.Begin(target.Center, new Vector2(.54f * (hit.HitDirection < 0 ? -1 : 1), -.84f), EleumCue.Accessory);
        }
        if (Has(Keepsake.WinterKiss) && hit.Crit && lifeCooldown == 0 && Player.statLife < Player.statLifeMax2)
        {
            lifeCooldown = 90;
            Player.Heal(3);
        }

        if (!Has(Keepsake.AirRaidIndicator) || markCooldown > 0) return;
        marked = target.whoAmI; markedType = target.type;
        markTime = 240; markCooldown = 360;
        if (!Main.dedServ)
            for (int i = 0; i < 12; i++)
            {
                Vector2 jump = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 12f) * 39;
                var dust = Dust.NewDustPerfect(target.Center + jump, DustID.Firework_Red, jump * -.08f, 90, default, 1.15f);
                dust.noGravity = true;
            }
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (!Has(Keepsake.GlacialEmbrace) || glacialCooldown > 0) return;
        glacialCooldown = 540;
        modifiers.FinalDamage *= .86f;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (!Has(Keepsake.SmokeMine) || smokeCooldown > 0 || info.Damage <= 0) return;
        smokeCooldown = 720; smokeTime = 180;
        if (!Main.dedServ)
            for (int i = 0; i < 22; i++)
            {
                Vector2 velocity = Main.rand.NextVector2Circular(4.4f, 2.5f);
                var dust = Dust.NewDustPerfect(Player.Center + velocity * 4, DustID.Smoke, velocity, 116, Color.Gray, 1.35f);
                dust.noGravity = true;
            }
    }

    public override void SaveData(TagCompound tag)
    {
        if (started) tag["EvilMachineCorePhase"] = phase;
    }
    public override void LoadData(TagCompound tag)
    {
        started = tag.ContainsKey("EvilMachineCorePhase");
        phase = started ? Math.Clamp(tag.GetInt("EvilMachineCorePhase"), 0, CycleTicks - 1) : 0;
    }
}

public sealed class EvilMachineCoreHeadBar : WeaponHeadBar
{
    protected override bool TryGetBar(out HeadBarRequest request)
    {
        var clock = Player.GetModPlayer<BossKeepsakePlayer>();
        Color a = clock.CoreActive ? new(221, 61, 110) : new(72, 117, 165);
        Color b = clock.CoreActive ? new(255, 165, 161) : new(172, 227, 255);
        request = new HeadBarRequest(clock.HeadProgress, new HeadBarStyle(new(19, 16, 30, 230), a, b)
            { OffsetY = 119f, FillSmoothing = 1f, FadeInTicks = 3, FadeOutTicks = 8 });
        return clock.CoreEquipped;
    }
}
