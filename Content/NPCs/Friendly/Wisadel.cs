using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ArknightsMod.Content.NPCs.Friendly;

/// <summary>Legacy town NPC kept for older worlds; the tablet owns contracts.</summary>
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

    public override bool CanTownNPCSpawn(int numTownNPCs) => false;

    public override List<string> SetNPCNameList() => [];
    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));

    public override string GetChat() => OperatorSmallTalk.Pick(this, this.GetLocalizedValue("Chat.Terminal"));
}
