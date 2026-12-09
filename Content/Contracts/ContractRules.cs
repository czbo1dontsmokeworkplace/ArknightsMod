
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using T1 = ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l1;
using T2 = ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l2;
using T3 = ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l3;
using T4 = ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l4;

namespace ArknightsMod.Content.Contracts;

internal static class ContractRules
{
    internal const int Groups = 6, MaxRisk = 18, Stages = 4;
    internal static int Score(int tags)
    {
        if (tags < 0 || (tags >> (Groups * 2)) != 0) return -1;
        int sum = 0;
        for (int i = 0; i < Groups; i++) sum += Level(tags, i);
        return sum;
    }

    internal static int Level(int tags, int group) => (tags >> (group * 2)) & 3;
    internal static int Cycle(int tags, int group, int step) =>
        (tags & ~(3 << (group * 2))) | (((Level(tags, group) + step + 4) % 4) << (group * 2));

    internal static int Stage() => NPC.downedMoonlord ? 3 : NPC.downedPlantBoss ? 2 : Main.hardMode ? 1 : 0;
    internal static int Waves(int stage) => ContractWaveRoster.Waves(stage);
    internal static int Count(int stage, int wave, int surge) => ContractWaveRoster.Count(stage, wave, surge);
    internal static int Concurrent(int stage, int wave, int surge) => ContractWaveRoster.Concurrent(stage, wave, surge);
    internal static int DeployEvery(int stage, int wave) => ContractWaveRoster.DeployEvery(stage, wave);
    internal static int PrepSeconds(int austerity) => 15 - austerity * 4;
    internal static int Integrity(int fragility) => 120 - 20 * fragility;
    internal static float Resistance(int rank) => 1 - rank * .10f;
    internal static float Pressure(int rank) => 1 + rank * .12f;
    internal static float March(int rank) => 1 + rank * .10f;
    internal static int CoinGold(int stage, int risk, float integrity) =>
        stage switch { 0 => 10 + risk, 1 => 24 + 2 * risk, 2 => 45 + 3 * risk, _ => 80 + 5 * risk }
        + (integrity >= .8f ? (4 + stage * 3) : 0);
    internal static int Relics(int risk) => 1 + (risk >= 6 ? 1 : 0) + (risk >= 12 ? 1 : 0);

    internal readonly record struct Unit(int Type, byte Job);
    internal const byte Foot = 0, Runner = 1, Shooter = 2, Flyer = 3, Elite = 4;
    internal static Unit Plan(int stage, int wave, int index) => ContractWaveRoster.Plan(stage, wave, index);

    internal static ModItem[] Collectibles(int stage) => stage switch
    {
        0 => [I<T1.ActiveDust>(), I<T1.CheapEdibleSalt>(), I<T1.FightingManual>(), I<T1.File>(), I<T1.FurongNutritiousMeal>(),
            I<T1.HydraulicCylinder>(), I<T1.NamelessPoetryCollection>()],
        1 => [I<T2.CoinOperatedToy>(), I<T2.CrackedRestraintStrap>(), I<T2.LiveRoses>(), I<T2.ManifestationPendant>(),
            I<T2.TheEmperorFavor>(), I<T2.TheNightMurmurs>(), I<T2.UnpleasantHemostaticAgent>(), I<T2.VanillaSauceSoda>()],
        2 => [I<T3.FirstAidMedicineKit>(), I<T3.GoldBone>(), I<T3.HotWaterKettle>(), I<T3.KnightlyCodexRenewed>(),
            I<T3.OldSteamArmor>(), I<T3.PaleCorolla>(), I<T3.RosmontissEmbrace>(), I<T3.StandardAntiRiotEquipment>()],
        _ => [I<T4.BrightWeeping>(), I<T4.ChildlikePlaythings>(), I<T4.Dedication>(), I<T4.EmptyFeatheredBeast>(),
            I<T4.FearlessBlade>(), I<T4.GoldenGinChalice>(), I<T4.ScoutsScope>(), I<T4.TheTokenGodmother>()]
    };
    private static ModItem I<T>() where T : ModItem => ModContent.GetInstance<T>();
    internal static string Text(string key, params object[] args) => Language.GetTextValue("Mods.ArknightsMod.ContractBoard." + key, args);
}

public sealed class ContractAccount : ModPlayer
{
    // The retired board's data survives, without allowing the old shop to accrue or spend any.
    internal int Vouchers;
    internal int[] Records = new int[4];
    internal int[] DefenseBest = new int[4];
    internal HashSet<string> Seen = new(StringComparer.Ordinal);
    internal bool FieldKit, Relay, Citation;
    private int repair, pulse;

    public override void SaveData(TagCompound tag)
    {
        if (Vouchers > 0) tag["ContractVouchers"] = Vouchers;
        for (int i = 0; i < Records.Length; i++)
        {
            if (Records[i] > 0) tag["ContractRecord" + i] = Records[i];
            if (DefenseBest[i] > 0) tag["DefenseBest" + i] = DefenseBest[i];
        }
        if (Seen.Count > 0) tag["DefenseCollectibles"] = new List<string>(Seen);
    }

    public override void LoadData(TagCompound tag)
    {
        Vouchers = Math.Clamp(tag.GetInt("ContractVouchers"), 0, 99999);
        for (int i = 0; i < Records.Length; i++)
        {
            Records[i] = Math.Clamp(tag.GetInt("ContractRecord" + i), 0, ContractRules.MaxRisk);
            DefenseBest[i] = Math.Clamp(tag.GetInt("DefenseBest" + i), 0, ContractRules.MaxRisk + 1);
        }
        Seen = new HashSet<string>(tag.GetList<string>("DefenseCollectibles"), StringComparer.Ordinal);
    }

    public override void ResetEffects() => FieldKit = Relay = Citation = false;
    public override void UpdateDead() { repair = pulse = 0; FieldKit = Relay = Citation = false; }
    public override void PostUpdateEquips()
    {
        if (FieldKit) { Player.statDefense += 5; Player.lifeRegen += 1; }
        if (Relay) { Player.GetDamage(DamageClass.Generic) += .07f; Player.moveSpeed += .10f; }
        if (Citation) { Player.GetCritChance(DamageClass.Generic) += 6f; Player.statLifeMax2 += 30; }
    }
    public override void PostUpdate()
    {
        if (repair > 0) repair--;
        if (pulse > 0) pulse--;
    }

    public override void PostHurt(Player.HurtInfo info)
    {
        if (info.PvP || info.Damage <= 0 || Player.whoAmI != Main.myPlayer) return;
        if (FieldKit && repair <= 0 && Player.statLife > 0 && Player.statLife <= Player.statLifeMax2 / 2)
        {
            repair = 32 * 60;
            Player.Heal(Math.Min(22, Player.statLifeMax2 - Player.statLife));
        }
        if (Citation && pulse <= 0 && Player.statLife > 0 && Player.statLife <= Player.statLifeMax2 * .35f)
        {
            pulse = 45 * 60;
            Player.AddBuff(BuffID.Endurance, 6 * 60);
        }
    }
    public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
    {
        if (ContractRun.Active && Player.whoAmI == ContractRun.Owner) ContractRun.Stop("Death");
    }
}

public sealed class ContractBoardItem : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.rare = ItemRarityID.Orange;
        Item.useAnimation = Item.useTime = 20;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.consumable = false;
        Item.noUseGraphic = true;
    }
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer) player.GetModPlayer<ContractFieldOffice>().TryDeploy();
        return true;
    }
    // Existing terminals can deploy a filed plan; new plans are only issued at Wisadel's office.
}

// Legacy compatibility: no recipes or reward entries. Existing items keep their original effects.
public abstract class ContractPrize : ModItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 28; Item.accessory = true; Item.rare = ItemRarityID.Orange;
    }
}
public sealed class ContractFieldKit : ContractPrize
{
    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ContractAccount>().FieldKit = true;
}
public sealed class ContractRelay : ContractPrize
{
    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ContractAccount>().Relay = true;
}
public sealed class ContractCitation : ContractPrize
{
    public override void SetDefaults() { base.SetDefaults(); Item.rare = ItemRarityID.LightPurple; }
    public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<ContractAccount>().Citation = true;
}

