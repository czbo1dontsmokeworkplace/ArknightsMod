using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace ArknightsMod.Content.Projectiles;

// Only operator weapons whose creation was traced to this collection.
internal enum Grip : byte { None, Swing, Stab, Throw, Shoot, Staff }
public sealed class OperatorGrip : GlobalItem
{
    internal static Grip Mode(Item item) => item?.ModItem?.Mod.Name != "ArknightsMod" ? Grip.None : item.ModItem.Name switch
    {
        "FrankaRapier" or
        "GracebNeuralAxe" or
        "LapplandSwords" or
        "IreneSaber" or
        "CutterBlades" or
        "MidnightSword" or
        "BibeakSword" or
        "OddaHammer" or
        "BeehunterSprintFists1218" or
        "UtageKatana" or
        "HumusScythe" or
        "TequilaLiberationBlade" or
        "IndraFistBlades1218" or
        "LaPlumaScythe" or
        "SpecterBoneSaw" or
        "WindChimesHeavyBlade" or
        "QuartzGreatsword" or
        "UlpianusAnchor" or
        "HellagurOdachi" or
        "TalulahSword" or
        "BlazeGreatsword" or
        "GavialChainsaw" or
        "ZimaFuryHammer" or
        "PepeHammer" or
        "MountainGauntlets1218" or
        "LeiziThunderbringerBlade" or
        "NearlRadiantSword" or
        "MlynarWanderersSword" or
        "HoedererGreatsword" or
        "ChongyueFistSeal1218" or
        "RedDagger" or
        "FEaterGauntlets" or
        "SnowsantCaptureNet" or
        "CliffheartClimbingChain" or
        "PhantomDaggers" or
        "HoshigumaShield" or
        "AuroraAxe" or
        "BubbleMaul" or
        "BasslineBlade" or
        "YuBlade" or
        "CementMaul" or
        "BisonShield" or
        "UnderflowBlade" or
        "ShalemBlade" or
        "AsbestosBlade" or
        "MatterhornBlade" or
        "PhilaeBlade" or
        "FaithMixer" or
        "HeavyrainBlade" or
        "HoshigumaBlazingBlade" or
        "CroissantHammer" or
        "LutonHammer" or
        "SanbyBlade" or
        "CzernyBlade" or
        "EunectesAxe" or
        "MudrockHammer" => Grip.Swing,
        "CatapultLauncher" or
        "PlatinumBow" or
        "ColdshotHunter" or
        "GreyyBeacon" or
        "BluePoisonCrossbow" or
        "GreyThroatCrossbow" or
        "FirewatchRifle" or
        "MeteoriteCannon" or
        "MelaniteCrossbow" or
        "AndreanaRifle" or
        "ToddifonsBallista" or
        "PineconeNailgun" or
        "ExecutorShotgun" or
        "SnowhunterRepeater" or
        "AmbrielRifle" or
        "ProvenceCrossbow" or
        "ChalterWatergun" or
        "RayHunter" or
        "ArchettoBow" or
        "FiammettaHandCannon" or
        "RosaHarpoon" or
        "FartoothRifle" or
        "CorroserumFlamethrower" or
        "IfritFlamethrower" or
        "AphrissaProjector" or
        "TippiSprayer" or
        "EnforcerImpactGun" or
        "ContrailLauncher" or
        "HaakDartPistol" or
        "WeedyNitrogenCannon" or
        "JessicaLiberatedGun" or
        "LiskarmPistol" or
        "MechanistGun" or
        "AshlockLauncher" or
        "FirewhistleLauncher" or
        "BlitzPistol" or
        "HornGrenadeLauncher" => Grip.Shoot,
        "BrigidDisc" or
        "CaperDisc" or
        "NarantuyaDisc" or
        "RobinSnare" or
        "WulfenCharge" or
        "EthanYoyo" or
        "DorothyResonator" => Grip.Throw,
        "GladiiaAbyssalLance" or
        "WildManeLance" or
        "WanqingStandard" or
        "ElysiumStandard" or
        "JacintStandard" or
        "MyrtleStandard" or
        "GraniLance" or
        "SaileachStandard" => Grip.Stab,
        "TecnoPuppetController" or
        "VodfoxCursedDoll" or
        "GnosisCryoStaff" or
        "MagallanController" or
        "AngelinaGravityStaff" or
        "CarnelianStaff" or
        "IndigoStaff" or
        "PuddingStaff" or
        "LeonhardtStaff" or
        "LeiziStaff" or
        "SkyfireStaff" or
        "LinStaff" or
        "NightmareStaff" or
        "ClickStaff" or
        "BeeswaxStaff" or
        "GitanoOrb" or
        "RockrockStaff" or
        "HarmonieStaff" or
        "AbsintheStaff" or
        "PassengerConductor" or
        "MostimaStaff" or
        "NecrassScepter" or
        "EyjafjallaStaff" or
        "HoolheyakWindArts" or
        "EbenholzStaff" or
        "HoneyberryStaff" or
        "NowellStaff" or
        "PerfumerStaff" or
        "Mon3trCore" or
        "TuyeStaff" or
        "ChestnutStaff" or
        "PurestreamStaff" or
        "BreezeStaff" or
        "MulberryStaff" or
        "HibiscusStaff" or
        "NightingaleStaff" or
        "EyjafjallaAlterStaff" or
        "WhisperainStaff" or
        "PaprikaStaff" or
        "MyrrhStaff" or
        "AnselStaff" or
        "PtilopsisStaff" or
        "SilenceStaff" or
        "LumenStaff" or
        "CeylonStaff" or
        "PapyrusStaff" => Grip.Staff,
        _ => Grip.None
    };

    public override bool AppliesToEntity(Item entity, bool lateInstantiation) => lateInstantiation && Mode(entity) != Grip.None;
    public override void SetDefaults(Item item)
    {
        Grip mode = Mode(item);
        if (mode == Grip.None) return;
        item.holdStyle = 0;
        item.noUseGraphic = false;
        item.useStyle = mode switch
        {
            Grip.Swing or Grip.Throw => ItemUseStyleID.Swing,
            Grip.Stab => ItemUseStyleID.Thrust,
            _ => ItemUseStyleID.Shoot
        };
        Item.staff[item.type] = mode == Grip.Staff;
    }

    // Item art may include transparent padding. Keep the vanilla use animation and move only the sprite pivot.
    public override void PreModifyItemDraw(Item item, ref PlayerDrawSet drawInfo, ref DrawData drawData,
        ref DrawData? coloredDrawData, ref DrawData? glowmaskDrawData)
    {
        (int x, int y, int degrees, float size) = item.ModItem.Name switch
        {
            "GracebNeuralAxe" => (9, 32, -45, 0f),
            "VodfoxCursedDoll" => (9, 38, 0, 0f),
            "MagallanController" => (15, 39, 45, 0f),
            "BeehunterSprintFists1218" or "IndraFistBlades1218" => (9, 20, -45, 0f),
            "SpecterBoneSaw" => (7, 65, 0, 0f),
            "QuartzGreatsword" => (11, 74, 0, 0f),
            "UlpianusAnchor" => (27, 13, -135, 0f),
            "BlazeGreatsword" => (24, 20, -46, 0f),
            "MountainGauntlets1218" => (8, 20, -45, 0f),
            "MlynarWanderersSword" => (48, 17, -166, .78f),
            "TequilaLiberationBlade" => (10, 136, 45, .46f),
            "LeiziThunderbringerBlade" => (13, 15, -135, .70f),
            "CarnelianStaff" => (5, 53, 0, 1f),
            "GraniLance" => (18, 63, -3, .90f),
            "WildManeLance" => (20, 82, 1, .81f),
            "ChongyueFistSeal1218" or "HoshigumaShield" or "BasslineBlade" or "YuBlade" or "BisonShield" or "UnderflowBlade" or "ShalemBlade" or "AsbestosBlade" or "MatterhornBlade" or "PhilaeBlade" or "HeavyrainBlade" or "HoshigumaBlazingBlade" or "SanbyBlade" or "CzernyBlade" => (13, 22, 0, 0f),
            "CaperDisc" => (8, 25, 0, 0f),
            "NarantuyaDisc" => (14, 18, -57, 0f),
            "LeiziStaff" => (21, 165, 45, 0f),
            "ClickStaff" => (25, 125, 45, 0f),
            "FEaterGauntlets" => (21, 53, 0, 0f),
            "SnowsantCaptureNet" => (5, 17, -47, 0f),
            "CliffheartClimbingChain" => (8, 27, 0, 0f),
            "GladiiaAbyssalLance" => (25, 14, -45, 0f),
            "WanqingStandard" => (51, 66, 83, 0f),
            "ElysiumStandard" => (17, 77, 47, 0f),
            "JacintStandard" => (43, 81, 51, 0f),
            "MyrtleStandard" => (8, 72, 49, 0f),
            "SaileachStandard" => (10, 79, 49, 0f),
            "HoneyberryStaff" or "NowellStaff" or "TuyeStaff" or "ChestnutStaff" or "PurestreamStaff" or "MulberryStaff" or "WhisperainStaff" or "PaprikaStaff" or "SilenceStaff" or "CeylonStaff" or "PapyrusStaff" => (3, 56, 0, 0f),
            "AuroraAxe" or "BubbleMaul" or "CementMaul" or "CroissantHammer" or "LutonHammer" or "MudrockHammer" => (17, 34, -33, 0f),
            "AshlockLauncher" or "FirewhistleLauncher" or "HornGrenadeLauncher" => (14, 12, -23, 0f),
            "EunectesAxe" => (14, 30, -135, 0f),
            _ => (0, 0, 0, 0f)
        };
        if (x == 0 && y == 0) return;
        Player player = drawInfo.drawPlayer;
        // Only the original static weapon body is used here. The engine still owns position, timing and facing.
        const string weapons = "ArknightsMod/Content/Items/Weapons/";
        const string blades = weapons + "Guard/Liberator/Art/";
        const string spears = "ArknightsMod/Content/Projectiles/Vanguard/Spears/";
        bool extended = item.ModItem.Name == "BlazeGreatsword" &&
            player.GetModPlayer<global::ArknightsMod.Content.Items.Weapons.Guard.Blaze.BlazeGreatswordPlayer>().ExtensionDeployed;
        string path = item.ModItem.Name switch
        {
            "MlynarWanderersSword" => blades + "MlynarBlade",
            "TequilaLiberationBlade" => blades + "TequilaBlade",
            "LeiziThunderbringerBlade" => blades + "LeiziBlade",
            "CarnelianStaff" => weapons + "Phalanx/CarnelianStaff_Held",
            "GraniLance" => spears + "GraniLongLance",
            "WildManeLance" => spears + "VignaLongLance",
            "BlazeGreatsword" when extended => weapons + "Guard/Blaze/BlazeExtendedChainsaw",
            _ => null
        };
        var body = path != null ? ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>(
            path, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value : null;
        Rectangle frame = body != null ? body.Bounds : drawData.sourceRect ?? drawData.texture.Bounds;
        if (extended)
        {
            int index = (drawData.sourceRect?.Y ?? 0) / 50;
            frame = new Rectangle(0, index % 3 * 54, 198, 54);
            (x, y, degrees, size) = (40, 12, -48, .68f);
        }
        Vector2 origin = new(player.direction == 1 ? x : frame.Width - x, player.gravDir == 1 ? y : frame.Height - y);
        float turn = MathHelper.ToRadians(degrees) * player.direction * player.gravDir;
        bool firearm = body != null && Mode(item) == Grip.Shoot;
        void Align(ref DrawData data)
        {
            if (body != null)
            {
                data.texture = body;
                data.sourceRect = frame;
                data.scale *= size;
                if (firearm) data.position += data.rotation.ToRotationVector2() * (10 * player.direction);
            }
            data.origin = origin;
            data.rotation += turn;
        }
        Align(ref drawData);
        if (coloredDrawData is DrawData color) { Align(ref color); coloredDrawData = color; }
        if (glowmaskDrawData is DrawData glow) { Align(ref glow); glowmaskDrawData = glow; }
    }

    public override void UseStyle(Item item, Player player, Rectangle heldItemFrame)
    {
        var grip = player.GetModPlayer<OperatorUse>();
        grip.Remember(item);
    }
}

public sealed class OperatorUse : ModPlayer
{
    private int itemType, facing;
    private ulong frame;
    private float rotation;
    private Vector2 offset;
    private readonly List<(Item item, ulong due, Action fire)> pending = new();

    internal void Remember(Item item)
    {
        itemType = item.type;
        facing = Player.direction;
        rotation = Player.itemRotation;
        offset = Player.itemLocation - Player.MountedCenter;
        frame = Main.GameUpdateCount;
    }

    // A release event is gameplay timing, independent of the character's pose.
    internal void Schedule(int ticks, Action fire)
    {
        if (ticks <= 0) { fire(); return; }
        pending.Add((Player.HeldItem, Main.GameUpdateCount + (ulong)ticks, fire));
    }

    public override void UpdateDead() => pending.Clear();
    public override void PostUpdate()
    {
        for (int i = pending.Count - 1; i >= 0; --i)
        {
            var cast = pending[i];
            bool cancel = Player.dead || Player.CCed || Player.noItems || cast.item != Player.HeldItem;
            if (!cancel && cast.due > Main.GameUpdateCount) continue;
            pending.RemoveAt(i);
            if (!cancel) cast.fire();
        }
    }

    internal void RestoreGrip()
    {
        if (OperatorGrip.Mode(Player.HeldItem) == Grip.None || Player.dead) return;
        Player.heldProj = -1;
        Player.SetCompositeArmFront(false, Player.CompositeArmStretchAmount.Full, 0);
        Player.SetCompositeArmBack(false, Player.CompositeArmStretchAmount.Full, 0);
        if (frame != Main.GameUpdateCount || Player.itemAnimation <= 0 || Player.HeldItem.type != itemType) return;
        Player.direction = facing;
        Player.itemRotation = rotation;
        Player.itemLocation = Player.MountedCenter + offset;
    }
}

public sealed class OperatorPoseSystem : ModSystem
{
    public override void PostUpdateProjectiles()
    {
        foreach (Player p in Main.ActivePlayers)
            if (OperatorGrip.Mode(p.HeldItem) != Grip.None) p.GetModPlayer<OperatorUse>().RestoreGrip();
    }
}


internal static class OperatorDust
{
    // Vanilla projectile 15 (Ball of Fire), 16 (Magic Missile), 27 (Water Bolt).
    internal static void Scatter(Vector2 center, int dust, int count)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; ++i)
        {
            var d = Dust.NewDustPerfect(center, dust, Main.rand.NextVector2Circular(3,3),100,default,Main.rand.NextFloat(1,1.65f));
            d.noGravity = true;
        }
    }
}

// Shared projectiles still own hit detection. Only the operator's item is drawn in the hand.
public sealed class OperatorContact : GlobalProjectile
{
    public override void PostAI(Projectile p)
    {
        if (Main.dedServ || p.numUpdates != 0 || p.ModProjectile?.Mod.Name != "ArknightsMod") return;
        if (p.ModProjectile.Name == "BeeswaxObelisk" && p.timeLeft % 3 == 0)
        {
            for (int y = -36; y <= 36; y += 12)
                OperatorDust.Scatter(p.Center + new Vector2(0, y), DustID.Sand, 1);
            return;
        }
        int dust = p.ModProjectile.Name switch
        {
            "FiammettaExplosion" or "FiammettaScorchMark" or "CatapultExplosion" or
            "HornBurst" or "HornFlare" or "UlpianusAnchorExplosion" or
            "HellagurBloodSlash" or "TalulahChannel" or "EthanCrossFlash" or
            "CrusherImpact" or "CrusherUpheaval" or "FistImpact1218" or
            "ToddiFuse1218" => 6,
            "ArcanaPulse" or "ArcanaRitual" or "FieldPulse" or
            "FistAura1218" or "PPFx" or "PPZone" or
            "HunterVolley1218" or "RangedFxPulse1218" or "RosaBind1218" or
            "RaySandZone1218" or "MostimaChronoWave" or "MostimaCrossBurst" or
            "MostimaDetonation" or "MostimaClockHit" or "MostimaTimeLock" or
            "NightmareBrand" or "EbenholzBurst" or "EbenholzOrbit" or
            "HarmonieBurst" or "HarmonieOrbit" or "HarmonieResonance" or
            "IndigoBurst" or "IndigoOrbit" or "IndigoTideSeal" or
            "NecrassGammaBlast" or "NecrassImpact" or "NecrassRitual" or
            "NecrassSleep" or "RedDeploymentAura" or "PhantomCurtain" or
            "EthanEcho" or "EthanOrbit" or "PlatinumMiracleWisp" => 15,
            "MedicHealingField" or "ChalterSlimePool" or "ChalterWaterField" or
            "HoolheyakSmallVortex" or "HoolheyakTravelingCyclone" => 172,
            _ => -1
        };
        if (dust < 0 || p.timeLeft % 4 != 0) return;
        Vector2 extent = new(Math.Min(140, p.width / 2), Math.Min(110, p.height / 2));
        for (int i = 0; i < 4; i++)
            OperatorDust.Scatter(p.Center + Main.rand.NextVector2Circular(extent.X, extent.Y), dust, 1);
    }


    public override bool PreDraw(Projectile projectile,ref Color lightColor)
    {
        if (projectile.ModProjectile?.Mod.Name != "ArknightsMod" || (uint)projectile.owner >= Main.maxPlayers) return true;
        if (projectile.ModProjectile.Name is not ("CatapultHoldout" or "MeteoriteHoldout" or "HumusSwing" or "HellagurOdachiSwing" or "UtageKatanaSwing" or "DefenderHoldout" or "CrossbowHoldout" or "LordThornsSwing" or
            "ReaperSwing" or "OperatorBladeSwing" or "VanguardSpearHoldout" or "VanguardLanceCharge" or "OperatorBladeAura")) return true;
        return OperatorGrip.Mode(Main.player[projectile.owner].HeldItem) == Grip.None;
    }
}
