using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed partial class HibiscusPharmacist
{
    protected override void BuildPages()
    {
        NPCShop materials = new(Type, "Materials");
        NPCShop potions = new(Type, "Potions");
        static Item Stock(int type, int silver, int copper = 0) =>
            new(type) { shopCustomPrice = Item.buyPrice(silver: silver, copper: copper) };
        materials.Add(Stock(ItemID.Bottle, 0, 25))
            .Add(Stock(ItemID.BottledWater, 0, 50))
            .Add(Stock(ItemID.Daybloom, 1))
            .Add(Stock(ItemID.Blinkroot, 1))
            .Add(Stock(ItemID.Moonglow, 2))
            .Add(Stock(ItemID.Waterleaf, 2))
            .Add(Stock(ItemID.Shiverthorn, 2))
            .Add(Stock(ItemID.Deathweed, 2), Condition.DownedEowOrBoc)
            .Add(Stock(ItemID.Fireblossom, 3), Condition.DownedSkeletron);
        RegisterPage(materials);

        // Reserve all forty slots for usable potions, including the last buyback slot.
        void Potion(int type, int silver, params Condition[] conditions) =>
            potions.Add(Stock(type, silver), conditions);
        Potion(ItemID.RegenerationPotion, 10);
        Potion(ItemID.SwiftnessPotion, 10);
        Potion(ItemID.IronskinPotion, 12);
        Potion(ItemID.ArcheryPotion, 15);
        Potion(ItemID.MagicPowerPotion, 18);
        Potion(ItemID.ManaRegenerationPotion, 18);
        Potion(ItemID.SummoningPotion, 25, Condition.DownedEowOrBoc);
        Potion(ItemID.ThornsPotion, 15);
        Potion(ItemID.TitanPotion, 15);
        Potion(ItemID.HeartreachPotion, 20);
        Potion(ItemID.WrathPotion, 45, Condition.Hardmode);
        Potion(ItemID.RagePotion, 45, Condition.Hardmode);
        Potion(ItemID.EndurancePotion, 45, Condition.DownedMechBossAny);
        Potion(ItemID.LifeforcePotion, 50, Condition.Hardmode);
        Potion(ItemID.AmmoReservationPotion, 30, Condition.DownedSkeletron);
        Potion(ItemID.InfernoPotion, 40, Condition.DownedSkeletron);
        Potion(ItemID.WarmthPotion, 15);
        Potion(ItemID.SpelunkerPotion, 25, Condition.DownedEowOrBoc);
        Potion(ItemID.MiningPotion, 15);
        Potion(ItemID.BuilderPotion, 15);
        Potion(ItemID.TrapsightPotion, 15);
        Potion(ItemID.HunterPotion, 15);
        Potion(ItemID.NightOwlPotion, 10);
        Potion(ItemID.ShinePotion, 10);
        Potion(ItemID.GillsPotion, 12);
        Potion(ItemID.FlipperPotion, 12);
        Potion(ItemID.WaterWalkingPotion, 15);
        Potion(ItemID.FeatherfallPotion, 15);
        Potion(ItemID.GravitationPotion, 25, Condition.DownedEowOrBoc);
        Potion(ItemID.ObsidianSkinPotion, 25, Condition.DownedSkeletron);
        Potion(ItemID.BiomeSightPotion, 20);
        Potion(ItemID.BattlePotion, 20);
        Potion(ItemID.CalmingPotion, 20);
        Potion(ItemID.FishingPotion, 15);
        Potion(ItemID.SonarPotion, 15);
        Potion(ItemID.CratePotion, 25);
        Potion(ItemID.RecallPotion, 5);
        Potion(ItemID.WormholePotion, 10);
        Potion(ItemID.GreaterHealingPotion, 50, Condition.Hardmode);
        Potion(ItemID.SuperHealingPotion, 150, Condition.DownedMoonLord);
        RegisterPage(potions);

        void Optional(NPCShop page, Mod mod, string name, int silver, Func<bool> gate = null)
        {
            if (!mod.TryFind<ModItem>(name, out var potion)) return;
            Item item = Stock(potion.Type, silver);
            if (!item.consumable) return;
            item.shopCustomPrice = Math.Max(item.value, Item.buyPrice(silver: silver));
            if (gate == null) page.Add(item);
            else page.Add(item, new Condition(this.GetLocalization("ProgressGate"), gate));
        }

        if (ModLoader.TryGetMod("CalamityMod", out var cal))
        {
            NPCShop page = new(Type, "Calamity");
            var slime = Calamity(cal, "slime god");
            var aureus = Calamity(cal, "astrum aureus");
            Optional(page, cal, "BoundingPotion", 15);
            Optional(page, cal, "CalciumPotion", 15);
            Optional(page, cal, "SulphurskinPotion", 20);
            Optional(page, cal, "ShadowPotion", 25, () => NPC.downedBoss2);
            Optional(page, cal, "PotionofOmniscience", 45, () => NPC.downedBoss3);
            Optional(page, cal, "ZenPotion", 40, slime);
            Optional(page, cal, "ZergPotion", 40, slime);
            Optional(page, cal, "SoaringPotion", 45, () => Main.hardMode);
            Optional(page, cal, "PhotosynthesisPotion", 45, () => Main.hardMode);
            Optional(page, cal, "FlaskOfCrumbling", 50, () => Main.hardMode);
            Optional(page, cal, "FlaskOfBrimstone", 55, Calamity(cal, "calamitas clone"));
            Optional(page, cal, "GravityNormalizerPotion", 60, aureus);
            Optional(page, cal, "AstralInjection", 60, aureus);
            Optional(page, cal, "FlaskOfHolyFlames", 90, () => NPC.downedMoonlord);
            Optional(page, cal, "SupremeHealingPotion", 300, Calamity(cal, "providence"));
            Optional(page, cal, "CeaselessHungerPotion", 100, Calamity(cal, "ceaseless void"));
            Optional(page, cal, "SupremeManaPotion", 100, Calamity(cal, "polterghast"));
            Optional(page, cal, "OmegaHealingPotion", 500, Calamity(cal, "devourer of gods"));
            RegisterPage(page);
        }
        if (ModLoader.TryGetMod("Redemption", out var rede))
        {
            NPCShop page = new(Type, "Redemption");
            var laboratory = Redemption(rede, "downedJanitor");
            Optional(page, rede, "VendettaPotion", 20);
            Optional(page, rede, "RevivalPotion", 1000, Redemption(rede, "downedThorn"));
            Optional(page, rede, "CharismaPotion", 4000, () => NPC.downedBoss3);
            Optional(page, rede, "VigourousPotion", 400, () => Main.hardMode);
            Optional(page, rede, "RadiationPill", 60, () => Main.hardMode);
            Optional(page, rede, "BileFlask", 50, laboratory);
            Optional(page, rede, "NitroglycerineFlask", 50, laboratory);
            Optional(page, rede, "SkirmishPotion", 50, laboratory);
            Optional(page, rede, "HydraCorrosionPotion", 60, laboratory);
            Optional(page, rede, "Panacea", 1500, laboratory);
            RegisterPage(page);
        }
    }
}
