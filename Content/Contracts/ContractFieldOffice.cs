using System;
using Terraria.DataStructures;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractFieldOffice : ModPlayer
{
    private static ModKeybind DeployKey;
    internal int FiledPlan { get; private set; } = -1;
    internal static string Hotkey
    {
        get
        {
            var keys = DeployKey?.GetAssignedKeys();
            return keys != null && keys.Count != 0 ? string.Join(" / ", keys) : ContractRules.Text("FieldUnbound");
        }
    }

    public override void SetStaticDefaults() => DeployKey = KeybindLoader.RegisterKeybind(Mod, "Deploy Filed Contract", "J");
    public override void Unload() => DeployKey = null;
    public override void SaveData(TagCompound tag) { if (FiledPlan >= 0) tag["FiledDefensePlan"] = FiledPlan; }
    public override void LoadData(TagCompound tag)
    {
        int plan = tag.ContainsKey("FiledDefensePlan") ? tag.GetInt("FiledDefensePlan") : -1;
        FiledPlan = ContractRules.Score(plan) < 0 ? -1 : plan;
    }
    internal bool File(int selection)
    {
        if (Main.netMode != NetmodeID.SinglePlayer || Player.whoAmI != Main.myPlayer || Player.dead ||
            Main.GameMode == GameModeID.Creative || ContractRun.Active || ContractRun.Pending)
            return false;
        int risk = ContractRules.Score(selection);
        if (risk < 0 || risk > ContractProgression.Cap(Player)) return false;
        FiledPlan = selection;
        return true;
    }

    internal bool TryDeploy()
    {
        if (Player.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server) return false;
        if (ContractRun.Active && Player.whoAmI == ContractRun.Owner)
        {
            ContractRun.Stop("Abandon");
            return true;
        }
        if (FiledPlan < 0)
        {
            Main.NewText(ContractRules.Text("VisitWisadel"));
            return false;
        }
        return ContractRun.Begin(Player, FiledPlan);
    }

    public override void PostUpdateEquips()
    {
        if (ContractRun.Active && Player.whoAmI == ContractRun.Owner)
            Player.statLifeMax2 = Math.Max(1, Player.statLifeMax2 * (100 - 10 * ContractRun.Level(4)) / 100);
    }

    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound,
        ref bool genGore, ref PlayerDeathReason damageSource)
    {
        if (!ContractRun.Active || Player.whoAmI != ContractRun.Owner)
            return true;
        // A failed training operation extracts the operator before items or
        // coin can be dropped into a temporary world, including mediumcore.
        Player.statLife = 1;
        ContractRun.DeferDeath();
        return false;
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (DeployKey?.JustPressed == true && !Main.playerInventory && Player.talkNPC < 0 && !ContractPanel.Open)
            TryDeploy();
    }
}

