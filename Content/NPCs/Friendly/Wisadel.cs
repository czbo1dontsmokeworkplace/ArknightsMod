using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ArknightsMod.Content.NPCs.Friendly;

/// <summary>Town contact for filing and deploying frontline contingency contracts.</summary>
[AutoloadHead]
public sealed class Wisadel : ModNPC
{
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.ExtraFramesCount[Type] = 6;
        NPCID.Sets.AttackFrameCount[Type] = 1;
        NPCID.Sets.DangerDetectRange[Type] = 260;
        NPCID.Sets.AttackType[Type] = -1;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = true;
        NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.damage = 10;
        NPC.defense = 15;
        NPC.lifeMax = 350;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.knockBackResist = .5f;
        AnimationType = NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs)
    {
        if (NPC.AnyNPCs(Type)) return false;
        foreach (Player player in Main.ActivePlayers)
            if (!player.dead && !player.ghost) return true;
        return false;
    }

    public override List<string> SetNPCNameList() => [];
    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));

    public override string GetChat()
    {
        var lines = new WeightedRandom<string>();
        lines.Add(this.GetLocalizedValue("Chat.Tags"));
        lines.Add(this.GetLocalizedValue("Chat.Field"));
        lines.Add(this.GetLocalizedValue("Chat.Waves"));
        return lines;
    }

    public override void SetChatButtons(ref string button, ref string button2) =>
        button = this.GetLocalizedValue("Buttons.Contracts");

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton && !Main.dedServ)
            global::ArknightsMod.Content.Contracts.ContractPanel.OpenFromWisadel(NPC);
    }
}
