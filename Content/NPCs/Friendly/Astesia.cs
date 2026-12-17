using ArknightsMod.Content.Astrology;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

[AutoloadHead]
public sealed class Astesia : ModNPC
{
    public override void SetStaticDefaults() {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.ExtraFramesCount[Type] = 6;
        NPCID.Sets.AttackFrameCount[Type] = 1;
        NPCID.Sets.DangerDetectRange[Type] = 220;
        NPCID.Sets.AttackType[Type] = -1;
    }

    public override void SetDefaults() {
        NPC.townNPC = NPC.friendly = true;
        NPC.width = 18; NPC.height = 40; NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.lifeMax = 350; NPC.defense = 15; NPC.knockBackResist = .5f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
        AnimationType = NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => Main.hardMode && !NPC.AnyNPCs(Type);
    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));

    public override string GetChat() => OperatorSmallTalk.Pick(this, this.GetLocalizedValue("Chat"));
    public override void SetChatButtons(ref string button, ref string button2) => button = this.GetLocalizedValue("ChartButton");
    public override void OnChatButtonClicked(bool firstButton, ref string shop) {
        if (!firstButton || Main.dedServ) return;
        if (Main.dayTime) {
            Main.npcChatText = this.GetLocalizedValue("WaitForNight");
            return;
        }
        AstesiaChart.Open(NPC.whoAmI);
    }
}
