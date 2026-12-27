using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using System;

namespace ArknightsMod.Content.Projectiles;

internal enum Family : byte
{
    None, Frost, Flame, Water, Venom, Storm, Shade, Bloom, Stone, Gun, Blast, Arrow, Wind, Radiant, Device, Arcane, Steel
}

// Explicit opt-in. Never infer ownership from a weapon's folder, damage class or the player's current selection.
internal readonly record struct WeaponDust(Family Kind, int Variant)
{
    internal static WeaponDust From(Item item) => item?.ModItem?.Mod.Name != "ArknightsMod" ? default : item.ModItem.Name switch
    {
        "GnosisCryoStaff" => new(Family.Frost, 0),
        "AuroraAxe" => new(Family.Frost, 2),
        "ColdshotHunter" => new(Family.Frost, 3),
        "SnowhunterRepeater" => new(Family.Frost, 0),
        "RosaHarpoon" => new(Family.Frost, 1),
        "IfritFlamethrower" => new(Family.Flame, 0),
        "EyjafjallaStaff" => new(Family.Flame, 0),
        "SkyfireStaff" => new(Family.Flame, 1),
        "FirewhistleLauncher" => new(Family.Flame, 2),
        "AsbestosBlade" => new(Family.Flame, 3),
        "HoshigumaBlazingBlade" => new(Family.Flame, 0),
        "TalulahSword" => new(Family.Flame, 2),
        "BlazeGreatsword" => new(Family.Flame, 3),
        "ZimaFuryHammer" => new(Family.Flame, 0),
        "FiammettaHandCannon" => new(Family.Flame, 1),
        "UnderflowBlade" => new(Family.Water, 1),
        "UlpianusAnchor" => new(Family.Water, 3),
        "ChalterWatergun" => new(Family.Water, 0),
        "BrigidDisc" => new(Family.Water, 1),
        "GladiiaAbyssalLance" => new(Family.Water, 2),
        "WeedyNitrogenCannon" => new(Family.Water, 3),
        "PurestreamStaff" => new(Family.Water, 0),
        "CeylonStaff" => new(Family.Water, 1),
        "HaakDartPistol" => new(Family.Venom, 0),
        "CorroserumFlamethrower" => new(Family.Venom, 1),
        "AbsintheStaff" => new(Family.Venom, 2),
        "BluePoisonCrossbow" => new(Family.Venom, 3),
        "EthanYoyo" => new(Family.Venom, 0),
        "PuddingStaff" => new(Family.Storm, 2),
        "PassengerConductor" => new(Family.Storm, 3),
        "LeiziStaff" => new(Family.Storm, 0),
        "RockrockStaff" => new(Family.Storm, 1),
        "LiskarmPistol" => new(Family.Storm, 2),
        "BlitzPistol" => new(Family.Storm, 3),
        "GreyyBeacon" => new(Family.Storm, 1),
        "LeiziThunderbringerBlade" => new(Family.Storm, 2),
        "IndraFistBlades1218" => new(Family.Storm, 3),
        "VodfoxCursedDoll" => new(Family.Shade, 0),
        "NecrassScepter" => new(Family.Shade, 2),
        "NightmareStaff" => new(Family.Shade, 3),
        "EbenholzStaff" => new(Family.Shade, 0),
        "ShalemBlade" => new(Family.Shade, 1),
        "LapplandSwords" => new(Family.Shade, 2),
        "UtageKatana" => new(Family.Shade, 3),
        "HumusScythe" => new(Family.Shade, 0),
        "MidnightSword" => new(Family.Shade, 1),
        "LaPlumaScythe" => new(Family.Shade, 2),
        "SpecterBoneSaw" => new(Family.Shade, 3),
        "PhantomDaggers" => new(Family.Shade, 0),
        "HoneyberryStaff" => new(Family.Bloom, 0),
        "NowellStaff" => new(Family.Bloom, 1),
        "PerfumerStaff" => new(Family.Bloom, 2),
        "Mon3trCore" => new(Family.Bloom, 3),
        "TuyeStaff" => new(Family.Bloom, 0),
        "ChestnutStaff" => new(Family.Bloom, 1),
        "BreezeStaff" => new(Family.Bloom, 2),
        "MulberryStaff" => new(Family.Bloom, 3),
        "HibiscusStaff" => new(Family.Bloom, 0),
        "NightingaleStaff" => new(Family.Bloom, 1),
        "EyjafjallaAlterStaff" => new(Family.Bloom, 2),
        "WhisperainStaff" => new(Family.Bloom, 3),
        "PaprikaStaff" => new(Family.Bloom, 0),
        "MyrrhStaff" => new(Family.Bloom, 1),
        "AnselStaff" => new(Family.Bloom, 2),
        "PtilopsisStaff" => new(Family.Bloom, 3),
        "SilenceStaff" => new(Family.Bloom, 0),
        "LumenStaff" => new(Family.Bloom, 1),
        "PapyrusStaff" => new(Family.Bloom, 2),
        "HoshigumaShield" => new(Family.Stone, 3),
        "BubbleMaul" => new(Family.Stone, 0),
        "EunectesAxe" => new(Family.Stone, 1),
        "CementMaul" => new(Family.Stone, 2),
        "BisonShield" => new(Family.Stone, 3),
        "MudrockHammer" => new(Family.Stone, 0),
        "MatterhornBlade" => new(Family.Stone, 1),
        "CroissantHammer" => new(Family.Stone, 2),
        "LutonHammer" => new(Family.Stone, 3),
        "SanbyBlade" => new(Family.Stone, 0),
        "OddaHammer" => new(Family.Stone, 1),
        "PepeHammer" => new(Family.Stone, 2),
        "MountainGauntlets1218" => new(Family.Stone, 3),
        "QuartzGreatsword" => new(Family.Stone, 0),
        "HoedererGreatsword" => new(Family.Stone, 1),
        "FEaterGauntlets" => new(Family.Stone, 2),
        "CarnelianStaff" => new(Family.Stone, 3),
        "BeeswaxStaff" => new(Family.Stone, 0),
        "JessicaLiberatedGun" => new(Family.Gun, 3),
        "MechanistGun" => new(Family.Gun, 0),
        "PineconeNailgun" => new(Family.Gun, 3),
        "ExecutorShotgun" => new(Family.Gun, 0),
        "RayHunter" => new(Family.Gun, 1),
        "FirewatchRifle" => new(Family.Gun, 2),
        "AndreanaRifle" => new(Family.Gun, 3),
        "AmbrielRifle" => new(Family.Gun, 0),
        "FartoothRifle" => new(Family.Gun, 1),
        "EnforcerImpactGun" => new(Family.Gun, 2),
        "AphrissaProjector" => new(Family.Blast, 0),
        "AshlockLauncher" => new(Family.Blast, 0),
        "HornGrenadeLauncher" => new(Family.Blast, 1),
        "LeonhardtStaff" => new(Family.Blast, 2),
        "WulfenCharge" => new(Family.Blast, 3),
        "ContrailLauncher" => new(Family.Blast, 0),
        "CatapultLauncher" => new(Family.Blast, 1),
        "MeteoriteCannon" => new(Family.Blast, 2),
        "ToddifonsBallista" => new(Family.Blast, 3),
        "GreyThroatCrossbow" => new(Family.Arrow, 0),
        "MelaniteCrossbow" => new(Family.Arrow, 1),
        "ArchettoBow" => new(Family.Arrow, 2),
        "ProvenceCrossbow" => new(Family.Arrow, 3),
        "PlatinumBow" => new(Family.Arrow, 0),
        "NarantuyaDisc" => new(Family.Arrow, 1),
        "CaperDisc" => new(Family.Arrow, 2),
        "SnowsantCaptureNet" => new(Family.Arrow, 3),
        "CliffheartClimbingChain" => new(Family.Arrow, 0),
        "HoolheyakWindArts" => new(Family.Wind, 0),
        "HeavyrainBlade" => new(Family.Wind, 1),
        "WindChimesHeavyBlade" => new(Family.Wind, 0),
        "WanqingStandard" => new(Family.Wind, 1),
        "ElysiumStandard" => new(Family.Wind, 2),
        "JacintStandard" => new(Family.Wind, 3),
        "SaileachStandard" => new(Family.Wind, 0),
        "MyrtleStandard" => new(Family.Wind, 1),
        "GraniLance" => new(Family.Wind, 2),
        "WildManeLance" => new(Family.Wind, 3),
        "NearlRadiantSword" => new(Family.Radiant, 0),
        "MlynarWanderersSword" => new(Family.Radiant, 1),
        "TequilaLiberationBlade" => new(Family.Radiant, 2),
        "IreneSaber" => new(Family.Radiant, 3),
        "FaithMixer" => new(Family.Radiant, 1),
        "LinStaff" => new(Family.Radiant, 2),
        "TecnoPuppetController" => new(Family.Device, 0),
        "ClickStaff" => new(Family.Device, 0),
        "DorothyResonator" => new(Family.Device, 2),
        "RobinSnare" => new(Family.Device, 3),
        "MagallanController" => new(Family.Device, 0),
        "IndigoStaff" => new(Family.Arcane, 0),
        "MostimaStaff" => new(Family.Arcane, 1),
        "GitanoOrb" => new(Family.Arcane, 2),
        "HarmonieStaff" => new(Family.Arcane, 3),
        "BasslineBlade" => new(Family.Arcane, 0),
        "CzernyBlade" => new(Family.Arcane, 1),
        "TippiSprayer" => new(Family.Arcane, 3),
        "AngelinaGravityStaff" => new(Family.Arcane, 0),
        "AreneSword" => new(Family.Arcane, 1),
        "PhilaeBlade" => new(Family.Arcane, 2),
        "GracebNeuralAxe" => new(Family.Steel, 0),
        "YuBlade" => new(Family.Steel, 0),
        "HellagurOdachi" => new(Family.Steel, 1),
        "GavialChainsaw" => new(Family.Steel, 2),
        "BeehunterSprintFists1218" => new(Family.Steel, 3),
        "FrankaRapier" => new(Family.Steel, 0),
        "CutterBlades" => new(Family.Steel, 1),
        "BibeakSword" => new(Family.Steel, 2),
        "ChongyueFistSeal1218" => new(Family.Steel, 3),
        "RedDagger" => new(Family.Steel, 0),
        _ => default
    };

    private void Emit(Vector2 at, Vector2 v, int i, float size)
    {
        int type = Kind switch
        {
            Family.Flame or Family.Blast or Family.Gun => DustID.Torch,
            Family.Water or Family.Frost or Family.Bloom => 172,
            _ => 15
        };
        Dust.NewDustPerfect(at,type,v,100,default,size).noGravity=true;
    }

    internal void Release(Vector2 point, Vector2 axis, bool empowered)
    {
        int count = (empowered ? 8 : 4) + Variant;
        for (int i = 0; i < count; i++)
        {
            float t = (i + .5f) / count;
            Vector2 v = axis.RotatedBy((t - .5f) * (.55f + Variant * .22f));
            if (Kind is Family.Bloom or Family.Arcane or Family.Device)
            {
                Vector2 spoke = (t * MathHelper.TwoPi).ToRotationVector2();
                Emit(point + spoke * 14, -spoke * 1.4f, i, 1.05f);
            }
            else Emit(point, v * Main.rand.NextFloat(1, 4), i, 1f);
        }
    }

    internal void Hit(Vector2 point, Vector2 axis, bool crit)
    {
        int count = (crit ? 10 : 6) + Variant;
        if (Kind == Family.Blast) count += 5;
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Kind switch
            {
                Family.Gun or Family.Steel or Family.Arrow => axis.RotatedByRandom(.85),
                Family.Stone => (-Vector2.UnitY).RotatedByRandom(1.15),
                Family.Storm => axis.RotatedBy((i % 4) * MathHelper.PiOver2 + Main.rand.NextFloat(-.18f, .18f)),
                _ => axis.RotatedBy(MathHelper.TwoPi * i / count)
            };
            Emit(point, dir * Main.rand.NextFloat(1.1f, 4.2f), i, Main.rand.NextFloat(.8f, 1.3f));
        }
    }

    internal void Swing(Vector2 point, int direction) => Emit(point, new Vector2(direction, -.6f), Variant, 1f);

    internal void Travel(Projectile p)
    {
        if (Kind is Family.Steel or Family.Stone or Family.Gun or Family.Arrow) return;
        float speed = p.velocity.Length();
        if (speed < .5f || speed > 60 || p.numUpdates != 0 || (p.timeLeft + p.identity) % 3 != 0) return;
        Vector2 v = p.velocity / speed;
        Emit(p.Center, -v * .55f, p.timeLeft / 3, .85f);
    }
}

public sealed class WeaponDustItem : GlobalItem
{
    public override bool AppliesToEntity(Item item, bool lateInstantiation) =>
        lateInstantiation && WeaponDust.From(item).Kind != Family.None;

    public override void MeleeEffects(Item item, Player player, Rectangle hitbox)
    {
        if (Main.dedServ || !Main.rand.NextBool(3)) return;
        var style = WeaponDust.From(item);
        Vector2 point = Main.rand.NextVector2FromRectangle(hitbox);
        style.Swing(point, player.direction);
    }

    public override void OnHitNPC(Item item, Player player, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!Main.dedServ) WeaponDust.From(item).Hit(target.Center, player.DirectionTo(target.Center), hit.Crit);
    }

    public override bool? UseItem(Item item, Player player)
    {
        if (!Main.dedServ && player.itemAnimation == player.itemAnimationMax && item.noMelee)
        {
            Vector2 axis = player.whoAmI == Main.myPlayer ?
                (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction) :
                player.itemRotation.ToRotationVector2() * player.direction;
            WeaponDust.From(item).Release(player.MountedCenter + axis * 27, axis,
                player.GetModPlayer<global::ArknightsMod.Players.WeaponPlayer>().SkillActive);
        }
        return null;
    }
}

public sealed class WeaponDustShot : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private WeaponDust style;
    private int hits;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (Main.dedServ || projectile.hostile || !Main.player.IndexInRange(projectile.owner)) return;
        if (source is EntitySource_ItemUse use && use.Entity is Player user && user.whoAmI == projectile.owner)
            style = WeaponDust.From(use.Item);
        else if (source is EntitySource_Parent { Entity: Projectile parent } && parent.owner == projectile.owner)
            style = parent.GetGlobalProjectile<WeaponDustShot>().style;
    }

    public override void PostAI(Projectile projectile)
    {
        if (style.Kind != Family.None && projectile.friendly && projectile.damage > 0)
            style.Travel(projectile);
    }

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (style.Kind == Family.None || ++hits > 4) return;
        Vector2 axis = projectile.velocity.SafeNormalize(Vector2.UnitX * projectile.direction);
        style.Hit(target.Center, axis, hit.Crit);
    }
}
