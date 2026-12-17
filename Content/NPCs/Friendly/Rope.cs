using ArknightsMod.Content.Items;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

[AutoloadHead]
public sealed class Rope : ModNPC
{
    private const string HookShop = "GrapplingHooks";

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.ExtraFramesCount[Type] = 6;
        NPCID.Sets.AttackFrameCount[Type] = 1;
        NPCID.Sets.DangerDetectRange[Type] = 220;
        NPCID.Sets.AttackType[Type] = -1;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.lifeMax = 250;
        NPC.defense = 15;
        NPC.knockBackResist = .5f;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        AnimationType = NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs)
    {
        if (NPC.AnyNPCs(Type)) return false;
        foreach (Player player in Main.ActivePlayers)
            if (player.statLifeMax >= 140) return true;
        return false;
    }

    public override bool CanGoToStatue(bool toQueenStatue) => toQueenStatue;

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));

    public override string GetChat() => OperatorSmallTalk.Pick(this, this.GetLocalizedValue("Chat"));
    public override void SetChatButtons(ref string button, ref string button2) => button = this.GetLocalizedValue("ShopButton");
    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton) shop = HookShop;
    }

    public override void AddShops()
    {
        NPCShop shop = new(Type, HookShop);
        void Hook(int type, int gold, params Condition[] gates) =>
            shop.Add(new Item(type) { shopCustomPrice = Item.buyPrice(gold: gold) }, gates);

        shop.Add<RopeGrapplingManual>();
        Hook(ItemID.GrapplingHook, 2);
        Hook(ItemID.AmethystHook, 3);
        Hook(ItemID.TopazHook, 3);
        Hook(ItemID.SapphireHook, 4);
        Hook(ItemID.EmeraldHook, 5);
        Hook(ItemID.RubyHook, 6);
        Hook(ItemID.DiamondHook, 8, Condition.DownedEowOrBoc);
        Hook(ItemID.AmberHook, 8, Condition.DownedEowOrBoc);
        Hook(ItemID.SquirrelHook, 4);
        Hook(ItemID.WebSlinger, 5);
        Hook(ItemID.FishHook, 6);
        Hook(ItemID.SlimeHook, 6, Condition.DownedKingSlime);
        Hook(ItemID.IvyWhip, 10, Condition.DownedEowOrBoc);
        Hook(ItemID.BatHook, 10, Condition.DownedEowOrBoc);
        Hook(ItemID.CandyCaneHook, 10, Condition.DownedEowOrBoc);
        Hook(ItemID.SkeletronHand, 12, Condition.DownedSkeletron);
        Hook(ItemID.DualHook, 15, Condition.Hardmode);
        Hook(ItemID.QueenSlimeHook, 25, Condition.DownedQueenSlime);
        Hook(ItemID.IlluminantHook, 30, Condition.Hardmode);
        Hook(ItemID.WormHook, 30, Condition.Hardmode);
        Hook(ItemID.TendonHook, 30, Condition.Hardmode);
        Hook(ItemID.StaticHook, 30, Condition.DownedMechBossAll);
        Hook(ItemID.ThornHook, 30, Condition.DownedPlantera);
        Hook(ItemID.SpookyHook, 35, Condition.DownedMourningWood);
        Hook(ItemID.ChristmasHook, 35, Condition.DownedEverscream);
        Hook(ItemID.AntiGravityHook, 40, Condition.DownedMartians);
        Hook(ItemID.LunarHook, 50, Condition.DownedCultist);
        if (ModLoader.TryGetMod("CalamityMod", out var cal))
        {
            if (cal.TryFind<ModItem>("SerpentsBite", out var serpent)) Hook(serpent.Type, 20, Condition.Hardmode);
            if (cal.TryFind<ModItem>("BobbitHook", out var bobbit))
                Hook(bobbit.Type, 175, new Condition(this.GetLocalization("Polterghast"), OperatorVendor.Calamity(cal, "polterghast")));
        }
        if (ModContent.TryFind<ModItem>("Redemption/RopeHook", out var rope)) Hook(rope.Type, 3);
        NPCShopDatabase.NoPylons.Add(shop.FullName);
        shop.Register();
    }
}
