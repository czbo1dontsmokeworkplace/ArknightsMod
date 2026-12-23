using System;
using System.Collections.Generic;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Vanguard.Fang;
using ArknightsMod.Content.Items.Weapons.Guard.Liberator;
using ArknightsMod.Content.Items.Weapons.Sniper.Kroos;
using ArknightsMod.Content.Items.Weapons.Defender.Beagle;
using ArknightsMod.Content.Items.Weapons.Guard.Melantha;
using ArknightsMod.Content.Items.Weapons.Defender.Cardigan;
using ArknightsMod.Content.Items.Weapons.Vanguard.Texas;
using ArknightsMod.Content.Items.Weapons.Supporter.Orchid;
using ArknightsMod.Content.Items.Weapons.Guard.Matoimaru;
using ArknightsMod.Content.Items.Weapons.Sniper.KroosAlter;
using ArknightsMod.Content.Items.Weapons.Defender.Vulcan;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Items.Weapons.Vanguard.Bagpipe;
using ArknightsMod.Content.Items.Weapons.Defender.Nian;

using ArknightsMod.Content.Items.Weapons.Caster.Haze;
using ArknightsMod.Content.Items.Weapons.Caster.Indigo;
using ArknightsMod.Content.Items.Weapons.Caster.Lava;
using ArknightsMod.Content.Items.Weapons.Caster.Mostima;
using ArknightsMod.Content.Items.Weapons.Caster.Necrass;
using ArknightsMod.Content.Items.Weapons.Caster.Steward;
using ArknightsMod.Content.Items.Weapons.Defender;
using ArknightsMod.Content.Items.Weapons.Guard.Astesia;
using ArknightsMod.Content.Items.Weapons.Guard.BladeRoutes;
using ArknightsMod.Content.Items.Weapons.Guard.Chen;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Items.Weapons.Guard.Entelechia;
using ArknightsMod.Content.Items.Weapons.Guard.Oblivionis;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Content.Items.Weapons.Guard.Skadi;
using ArknightsMod.Content.Items.Weapons.Guard.Surtr;
using ArknightsMod.Content.Items.Weapons.Guard.Utage;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.Items.Weapons.Medic.Closure;
using ArknightsMod.Content.Items.Weapons.Medic.ReedFlameShadow;
using ArknightsMod.Content.Items.Weapons.Medic.Warfarin;
using ArknightsMod.Content.Items.Weapons.Sniper.Adnachiel;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Sniper.Branches;
using ArknightsMod.Content.Items.Weapons.Sniper.Catapult;
using ArknightsMod.Content.Items.Weapons.Sniper.Fiammetta;
using ArknightsMod.Content.Items.Weapons.Sniper.Meteorite;
using ArknightsMod.Content.Items.Weapons.Sniper.Rosmontis;
using ArknightsMod.Content.Items.Weapons.Sniper.Typhon;
using ArknightsMod.Content.Items.Weapons.Sniper.Wisadel;
using ArknightsMod.Content.Items.Weapons.Specialist.Rope;
using ArknightsMod.Content.Items.Weapons.Specialist.TexasAlter;
using ArknightsMod.Content.Items.Weapons.Supporter.Deepcolor;
using ArknightsMod.Content.Items.Weapons.Supporter.Magallan;
using ArknightsMod.Content.Items.Weapons.Supporter.Tragodia;
using ArknightsMod.Content.Items.Weapons.Vanguard.Plume;
using ArknightsMod.Content.Items.Weapons.Vanguard.Vanilla;
using ArknightsMod.Content.Items.Weapons.Caster.Ebenholz;
using ArknightsMod.Content.Items.Weapons.Caster.Harmonie;
using ArknightsMod.Content.Items.Weapons.Guard.Hellagur;
using ArknightsMod.Content.Items.Weapons.Guard.Blaze;
using ArknightsMod.Content.Items.Weapons.Guard.Gavial;
using ArknightsMod.Content.Items.Weapons.Guard.Specter;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Content.Items.Weapons.Guard.Hongdou;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Items.Weapons.Vanguard.Grani;
using ArknightsMod.Content.Items.Weapons.Vanguard.WildMane;

namespace ArknightsMod.Content.OperatorSupport;

public enum OperatorAttack : byte { Blade, Bolt, Shield, Water, Heal, Summon }

public sealed record OperatorProfile(int Id, int WeaponType, int Stage, bool Defender,
    int Reach, OperatorAttack Attack, string NameKey)
{
    public int Identity { get; init; }
    public bool Male { get; init; }
    public string AppearancePath { get; init; }
    public string HeadTexturePath { get; init; }
    public string HeadItemName { get; init; }
    public string BodyItemName { get; init; }
    public string LegsItemName { get; init; }
}

public static class OperatorCatalog
{
    private const string Armor = "ArknightsMod/Content/Items/Armor/";
    private const string Names = "Mods.ArknightsMod.OperatorRoster.Operators.";
    private static Dictionary<int, OperatorProfile> profiles;

    // Never reorder or reuse IDs: loadouts store these values.
    private static Dictionary<int, OperatorProfile> Build()
    {
        var entries = new Dictionary<int, OperatorProfile>();
        void Add<T>(int id, string key, int stage, bool defender,
            int reach, OperatorAttack attack, string appearance, int identity = 0, bool male = false,
            string head = null, string portrait = null) where T : ModItem
        {
            string attire = appearance == null ? null : head == null ? key : head[..^4];
            entries.Add(id, new OperatorProfile(id, ModContent.ItemType<T>(), stage, defender, reach, attack, Names + key)
            {
                Identity = identity == 0 ? id : identity,
                AppearancePath = appearance == null ? null : Armor + appearance,
                HeadItemName = attire == null ? null : attire + "Head",
                BodyItemName = attire == null ? null : attire + "Body",
                LegsItemName = attire == null ? null : attire + "Legs",
                // The head equipment's inventory sprite includes the complete silhouette
                // and any separate features already composed in the item art (e.g. Exusiai's halo).
                HeadTexturePath = portrait ?? Armor + appearance[..(appearance.LastIndexOf('/') + 1)] + attire + "Head",
                Male = male
            });
        }
        // Explicitly requested operators without native outfit pieces use their own registered
        // weapon texture and a neutral field doll. Their original weapon and mechanics stay intact.
        void AddUncostumed<T>(int id, string key, int stage, int reach, OperatorAttack attack,
            bool male = false) where T : ModItem
            => Add<T>(id, key, stage, false, reach, attack, null, male: male,
                portrait: ModContent.GetInstance<T>().Texture);

        Add<FangSpear>(1, "Fang", 0, false, 54, OperatorAttack.Blade, "Vanguard/Fang/FangDefault");
        Add<KroosCrossbow>(2, "Kroos", 0, false, 385, OperatorAttack.Bolt, "Sniper/Kroos/KroosDefault");
        Add<BeagleWeapon>(3, "Beagle", 0, true, 43, OperatorAttack.Shield, "Defender/Beagle/BeagleDefault");
        Add<MelanthasSword>(4, "Melantha", 0, false, 55, OperatorAttack.Blade, "Guard/Melantha/MelanthaDefault");
        Add<CardiWeapon>(5, "Cardigan", 0, true, 46, OperatorAttack.Shield, "Defender/Cardigan/CardiganDefault");
        Add<ArtsBlade>(6, "Texas", 0, false, 56, OperatorAttack.Blade, "Vanguard/Texas/TexasDefault");
        Add<OrchidUmbrellla>(7, "Orchid", 0, false, 340, OperatorAttack.Bolt, "Supporter/Orchid/OrchidDefault");
        Add<MataimaruGlaive>(8, "Matoimaru", 1, false, 76, OperatorAttack.Blade, "Guard/Matoimaru/MatoimaruDefault");
        Add<KroosAlterCrossbow>(9, "KroosAlter", 1, false, 448, OperatorAttack.Bolt, "Sniper/KroosAlter/KroosAlterDefault", identity: 2, head: "KkdyAlterHead");
        Add<Vulcan_Weapon>(10, "Vulcan", 1, true, 54, OperatorAttack.Shield, "Defender/Vulcan/VulcanDefault");
        Add<ExusiaiVector>(11, "Exusiai", 1, false, 470, OperatorAttack.Bolt, "Sniper/Exusiai/ExusiaiDefault");
        Add<BagpipeSpear>(12, "Bagpipe", 2, false, 70, OperatorAttack.Blade, "Vanguard/Bagpipe/BagpipeDefault");
        Add<NianWeapon>(13, "Nian", 2, true, 65, OperatorAttack.Shield, "Defender/Nian/NianDefault");
        Add<HazeMagicBook>(14, "Haze", 1, false, 360, OperatorAttack.Bolt, "Caster/Haze/HazeDefault");
        Add<IndigoStaff>(15, "Indigo", 0, false, 390, OperatorAttack.Bolt, "Caster/Indigo/IndigoDefault");
        Add<Lava_Dagger>(16, "Lava", 0, false, 380, OperatorAttack.Bolt, "Caster/Lava/LavaDefault");
        Add<MostimaStaff>(17, "Mostima", 2, false, 440, OperatorAttack.Bolt, "Caster/Mostima/MostimaDefault");
        Add<NecrassScepter>(18, "Necrass", 2, false, 440, OperatorAttack.Bolt, "Caster/Necrass/NecrassDefault");
        Add<StewardStaff>(19, "Steward", 0, false, 370, OperatorAttack.Bolt, "Caster/Steward/StewardDefault", male: true);
        Add<MudrockHammer>(20, "Mudrock", 1, true, 70, OperatorAttack.Shield, "Defender/Mudrock/MudrockDefault");
        Add<AstraSword>(21, "Astesia", 1, false, 110, OperatorAttack.Blade, "Guard/Astesia/AstesiaDefault");
        Add<ChenSword_Item>(22, "Chen", 1, false, 100, OperatorAttack.Blade, "Guard/Chen/ChenDefault");
        Add<EntelechiaScythe>(23, "Entelechia", 1, false, 135, OperatorAttack.Blade, "Guard/Entelechia/EntelechiaDefault");
        Add<LaPlumaScythe>(24, "LaPluma", 2, false, 130, OperatorAttack.Blade, "Guard/LaPluma/LaPlumaDefault");
        Add<LapplandSwords>(25, "Lappland", 1, false, 270, OperatorAttack.Bolt, "Guard/Lappland/LapplandDefault");
        Add<MidnightSword>(26, "Midnight", 0, false, 200, OperatorAttack.Blade, "Guard/Midnight/MidnightDefault", male: true);
        Add<OblivionisSword>(27, "Oblivionis", 1, false, 340, OperatorAttack.Bolt, "Guard/Oblivionis/OblivionisDefault");
        Add<SkadisGreatsword>(28, "Skadi", 1, false, 65, OperatorAttack.Blade, "Guard/Skadi/SkadiDefault");
        Add<SurtrLaevatain>(29, "Surtr", 2, false, 165, OperatorAttack.Blade, "Guard/Surtr/SurtrDefault");
        Add<UlpianusAnchor>(30, "Ulpianus", 2, false, 95, OperatorAttack.Blade, "Guard/Ulpianus/UlpianusDefault", male: true);
        Add<UtageKatana>(31, "Utage", 1, false, 95, OperatorAttack.Blade, "Guard/Utage/UtageDefault");

        Add<AnselStaff>(32, "Ansel", 0, false, 430, OperatorAttack.Heal, "Medic/Ansel/AnselDefault", male: true);
        Add<HibiscusStaff>(33, "Hibiscus", 0, false, 430, OperatorAttack.Heal, "Medic/Hibiscus/HibiscusDefault");
        Add<ReedFlameShadowStaff>(34, "ReedFlameShadow", 2, false, 420, OperatorAttack.Bolt, "Medic/ReedFlameShadow/ReedFlameShadowDefault");
        Add<WarfarinStaff>(35, "Warfarin", 0, false, 430, OperatorAttack.Heal, "Medic/Warfarin/WarfarinDefault");

        Add<AdnachielCrossbow>(36, "Adnachiel", 0, false, 440, OperatorAttack.Bolt, "Sniper/Adnachiel/AdnachielDefault", male: true);
        Add<CatapultLauncher>(37, "Catapult", 0, false, 440, OperatorAttack.Bolt, "Sniper/Catapult/CatapultDefault");
        Add<FiammettaHandCannon>(38, "Fiammetta", 2, false, 520, OperatorAttack.Bolt, "Sniper/Fiammetta/FiammettaDefault");
        Add<MelaniteCrossbow>(39, "Melanite", 1, false, 480, OperatorAttack.Bolt, "Sniper/Melanite/MelaniteDefault");
        Add<ProvenceCrossbow>(40, "Provence", 2, false, 370, OperatorAttack.Bolt, "Sniper/Provence/ProvenceDefault");
        Add<RosmontisSwordShield>(41, "Rosmontis", 1, false, 425, OperatorAttack.Bolt, "Sniper/Rosmontis/RosmontisDefault");
        Add<TyphonBow>(42, "Typhon", 2, false, 520, OperatorAttack.Bolt, "Sniper/Typhon/TyphonDefault");
        Add<WisadelCannon>(43, "Wisadel", 2, false, 475, OperatorAttack.Bolt, "Sniper/Wisadel/WisadelDefault");
        Add<RopeClaw>(44, "Rope", 0, false, 235, OperatorAttack.Blade, "Specialist/Rope/RopeDefault");

        Add<DeepcolorSketch>(45, "Deepcolor", 1, false, 420, OperatorAttack.Summon, "Supporter/Deepcolor/DeepcolorDefault");
        Add<Tragodia>(46, "Tragodia", 2, false, 480, OperatorAttack.Bolt, "Supporter/Tragodia/TragodiaDefault", male: true);
        Add<PlumePike>(47, "Plume", 0, false, 64, OperatorAttack.Blade, "Vanguard/Plume/PlumeDefault");
        Add<VanillaAxe>(48, "Vanilla", 0, false, 62, OperatorAttack.Blade, "Vanguard/Vanilla/VanillaDefault");

        // Explicit exception: the original controller exists; no Magallan outfit is registered.
        Add<MagallanController>(49, "Magallan", 2, false, 490, OperatorAttack.Summon, null, portrait: "ArknightsMod/Content/Items/Weapons/Supporter/Magallan/MagallanController");
        Add<BlueberryDarkChocolate>(50, "TexasAlter", 2, false, 160, OperatorAttack.Blade,
            "Specialist/TexasAlter/TexalterDefault", identity: 6, head: "TexalterHead");

        AddUncostumed<HarmonieStaff>(51, "Harmonie", 1, 410, OperatorAttack.Bolt);
        AddUncostumed<EbenholzStaff>(52, "Ebenholz", 2, 500, OperatorAttack.Bolt, male: true);
        AddUncostumed<BeeswaxStaff>(53, "Beeswax", 1, 350, OperatorAttack.Bolt);
        AddUncostumed<CarnelianStaff>(54, "Carnelian", 1, 420, OperatorAttack.Bolt);
        AddUncostumed<LinStaff>(55, "Lin", 2, 440, OperatorAttack.Bolt);
        AddUncostumed<HongdouLance>(56, "Vigna", 0, 72, OperatorAttack.Blade);
        AddUncostumed<GraniLance>(57, "Grani", 1, 79, OperatorAttack.Blade);
        AddUncostumed<WildManeLance>(58, "WildMane", 1, 82, OperatorAttack.Blade);
        AddUncostumed<HellagurOdachi>(59, "Hellagur", 2, 95, OperatorAttack.Blade, male: true);
        AddUncostumed<PerfumerStaff>(60, "Perfumer", 0, 430, OperatorAttack.Heal);
        // Town NPCs have their own entities and services. These profiles use the same
        // item-based recruitment path as other FieldOperators and never replace either NPC.
        Add<Mon3trCore>(61, "Kaltsit", 2, false, 460, OperatorAttack.Heal, "Medic/Kaltsit/KaltsitDefault");
        Add<ClosureScanGun>(62, "Closure", 0, false, 465, OperatorAttack.Bolt, null,
            portrait: "ArknightsMod/Content/NPCs/Friendly/Closure_Head");
        AddUncostumed<AmbrielRifle>(63, "Ambriel", 0, 570, OperatorAttack.Bolt);
        AddUncostumed<AndreanaRifle>(64, "Andreana", 1, 570, OperatorAttack.Bolt);
        AddUncostumed<FirewatchRifle>(65, "Firewatch", 2, 610, OperatorAttack.Bolt);
        AddUncostumed<MeteoriteCannon>(66, "Meteorite", 2, 480, OperatorAttack.Bolt);
        AddUncostumed<BlazeGreatsword>(67, "Blaze", 1, 92, OperatorAttack.Blade);
        AddUncostumed<SpecterBoneSaw>(68, "Specter", 1, 75, OperatorAttack.Blade);
        AddUncostumed<GavialChainsaw>(69, "GavialAlter", 2, 94, OperatorAttack.Blade);
        AddUncostumed<CorroserumFlamethrower>(70, "Corroserum", 1, BlastCasterRules.FlameReach(BlastCasterKind.Corroserum), OperatorAttack.Bolt, male: true);
        AddUncostumed<IfritFlamethrower>(71, "Ifrit", 2, BlastCasterRules.FlameReach(BlastCasterKind.Ifrit), OperatorAttack.Bolt);
        AddUncostumed<AphrissaProjector>(72, "Aphrissa", 2, BlastCasterRules.FlameReach(BlastCasterKind.Aphrissa), OperatorAttack.Bolt);
        Add<FartoothRifle>(73, "Fartooth", 2, false, 900, OperatorAttack.Bolt, "Sniper/Fartooth/FartoothDefault");
        Add<MlynarWanderersSword>(74, "Mlynar", 2, false, 144, OperatorAttack.Blade, "Guard/Mlynar/MlynarDefault", male: true);
        Add<global::ArknightsMod.Content.Weapons1219.DorothyResonator>(75, "Dorothy", 2, false, 425,
            OperatorAttack.Bolt, "Specialist/Dorothy/DorothyDefault");
        return entries;
    }

    public static IReadOnlyDictionary<int, OperatorProfile> Profiles => profiles ??= Build();
    public static bool TryGet(int id, out OperatorProfile profile) => Profiles.TryGetValue(id, out profile);
    // Keep historical IDs for save recovery and the separate advanced roster.
    // A weapon portrait alone cannot supply a normal terminal's field model.
    private static Dictionary<int, OperatorProfile> insertable;
    private static Dictionary<int, OperatorProfile> BuildInsertable()
    {
        var result = new Dictionary<int, OperatorProfile>();
        foreach (var profile in Profiles.Values)
        {
            if (profile.WeaponType <= 0 || profile.AppearancePath == null ||
                profile.HeadItemName == null || profile.BodyItemName == null || profile.LegsItemName == null ||
                ItemLoader.GetItem(profile.WeaponType) is not ModItem weapon) continue;
            var mod = weapon.Mod;
            if (!mod.TryFind<ModItem>(profile.HeadItemName, out var head) ||
                !mod.TryFind<ModItem>(profile.BodyItemName, out var body) ||
                !mod.TryFind<ModItem>(profile.LegsItemName, out var legs) ||
                head.Item.headSlot < 0 || body.Item.bodySlot < 0 || legs.Item.legSlot < 0) continue;
            // Use each item's declared texture, including custom names such as MudrockGreaves.
            if (!Main.dedServ && (!ModContent.HasAsset(profile.HeadTexturePath) ||
                !ModContent.HasAsset(head.Texture + "_Head") ||
                !ModContent.HasAsset(body.Texture + "_Body") ||
                !ModContent.HasAsset(legs.Texture + "_Legs"))) continue;
            result.TryAdd(profile.WeaponType, profile);
        }
        return result;
    }

    public static bool TryFromWeapon(int weaponType, out OperatorProfile profile)
    {
        profile = null;
        return weaponType > 0 && (insertable ??= BuildInsertable()).TryGetValue(weaponType, out profile);
    }

    internal static bool TryLoadPortrait(OperatorProfile profile, out Texture2D texture)
    {
        texture = null;
        if (Main.dedServ || profile == null) return false;
        if (profile.HeadItemName == null)
        {
            // Some native weapons intentionally point at a vanilla texture. Resolve through the
            // registered item renderer, which handles both Terraria and mod asset namespaces.
            Main.instance.LoadItem(profile.WeaponType);
            texture = Terraria.GameContent.TextureAssets.Item[profile.WeaponType].Value;
            return texture != null;
        }
        if (!ModContent.RequestIfExists<Texture2D>(profile.HeadTexturePath, out var asset, AssetRequestMode.ImmediateLoad))
            return false;
        texture = asset.Value;
        return texture != null;
    }

    public static bool DrawPortrait(SpriteBatch spriteBatch, int id, Rectangle destination, Color color)
    {
        if (!TryGet(id, out var profile) || !TryLoadPortrait(profile, out var texture))
            return false;

        Rectangle fitted = FitPortrait(texture.Width, texture.Height, destination);
        spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value,
            new Rectangle(destination.X - 1, destination.Y - 1, destination.Width + 2, destination.Height + 2),
            new Color(26, 36, 48) * (color.A / 255f));
        spriteBatch.Draw(texture, fitted, null, color);
        return true;
    }

    internal static Rectangle FitPortrait(int width, int height, Rectangle destination)
    {
        const int padding = 1;
        float scale = Math.Min(Math.Max(1, destination.Width - padding * 2) / (float)width,
            Math.Max(1, destination.Height - padding * 2) / (float)height);
        int fittedWidth = Math.Max(1, (int)MathF.Round(width * scale));
        int fittedHeight = Math.Max(1, (int)MathF.Round(height * scale));
        return new Rectangle(destination.X + (destination.Width - fittedWidth) / 2,
            destination.Y + (destination.Height - fittedHeight) / 2, fittedWidth, fittedHeight);
    }

    public static int Identity(int id) => TryGet(id, out var profile) ? profile.Identity : id;
    public static string Appearance(int id) => TryGet(id, out var profile) ? profile.AppearancePath : null;

    // The protocol pocket captures the original world's progression. Subworld generation
    // resets ordinary global boss flags; don't downgrade the owner's existing squad there.
    internal static int DeploymentStage => global::ArknightsMod.Content.Contracts.ContractRun.Active
        ? global::ArknightsMod.Content.Contracts.ContractRun.Stage
        : NPC.downedMoonlord ? 3 : NPC.downedPlantBoss ? 2 : Main.hardMode ? 1 : 0;

    public static bool IsStageUnlocked(OperatorProfile profile) =>
        profile != null && profile.Stage >= 0 && profile.Stage <= DeploymentStage;

    internal static void Reset()
    {
        profiles = null;
        insertable = null;
    }
}

public sealed class OperatorRosterLifecycle : ModSystem
{
    public override void Unload() => OperatorCatalog.Reset();
}



