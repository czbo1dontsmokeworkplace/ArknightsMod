using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

[AutoloadHead]
public sealed partial class NianForge : ModNPC
{
    internal const string Key = "Mods.ArknightsMod.NPCs.NianForge.";
    internal static string Say(string key, params object[] args) => Language.GetTextValue(Key + key, args);

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.ExtraFramesCount[Type] = 6;
        NPCID.Sets.AttackFrameCount[Type] = 1;
        NPCID.Sets.DangerDetectRange[Type] = 180;
        NPCID.Sets.AttackType[Type] = -1;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.damage = 16;
        NPC.defense = 28;
        NPC.lifeMax = 450;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.knockBackResist = .5f;
        AnimationType = NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int count) => NPC.downedPlantBoss && !NPC.AnyNPCs(Type);
    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;
    public override string GetChat() => OperatorSmallTalk.Pick(this, Say("Welcome"));

    public override void SetChatButtons(ref string button, ref string button2)
    {
        if (NPC.downedPlantBoss)
            button = Say("Inspect");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton && NPC.downedPlantBoss)
            NianForgePanel.Open(NPC);
    }
}
