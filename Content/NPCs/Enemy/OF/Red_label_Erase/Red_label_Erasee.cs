using ArknightsMod.Systems;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Red_label_Erase;

/// <summary>红标根除者：0～10 移动，10 待机，11～29 射击，30～35 近战。</summary>
public class Red_label_Erasee : RedLabelEnemy
{
    // 类名末尾多一个 e，资源名必须显式对应现有贴图。
    public override string Texture => "ArknightsMod/Content/NPCs/Enemy/OF/Red_label_Erase/Red_label_Erase";
    protected override int FrameCount => 36;
    protected override int IdleStart => 10;
    protected override int IdleFrames => 1;
    protected override int MoveStart => 0;
    protected override int MoveFrames => 11;
    protected override int ShootStart => 11;
    protected override int ShootFrames => 19;
    protected override int ShootReleaseFrame => 12; // 贴图第 23 帧出现枪口火光。
    protected override Vector2 MuzzleOffset => new(30f, 0f);
    protected override float ShootRange => 30f * 16f;
    protected override float ShotSpeed => 10f;
    protected override int ShotDamage => 6;
    protected override int ShotProjectileType => ModContent.ProjectileType<RedLabelEraseeProjectile>();
    protected override int ShotCooldown => 60;
    protected override int MeleeStart => 30;
    protected override int MeleeFrames => 6;
    protected override int MeleeHitStart => 2; // 第 32 帧挥刀开始。
    protected override int MeleeHitEnd => 5; // 第 35 帧收势，不再伤害。
    protected override int MeleeReach => 40;
    protected override int MeleeCooldown => 30;

    private const float NaturalSpawnWeight = 0.05f;
    public override void SetDefaults() {
	    NPC.width = Player.defaultWidth;
	    NPC.height = Player.defaultHeight;
	    NPC.damage = 30;
	    NPC.defense = 6;
	    NPC.lifeMax = 100;
	    NPC.HitSound = SoundID.NPCHit2;
	    NPC.DeathSound = SoundID.NPCDeath1;
	    NPC.value = 32000;
	    NPC.knockBackResist = 0.3f;
	    NPC.aiStyle = -1; // 使用下方自定义 AI，重力和物块碰撞仍交给原版。
	    AnimationType = -1;
	    NPC.npcSlots = 5;
	    NPC.friendly = false;
	    NPC.noGravity = false;
	    if (Main.expertMode) {
		    NPC.lifeMax *= 2;
		    NPC.damage *= 2;
		    NPC.defense *= 2;
	    }

	    if (Main.masterMode) {
		    NPC.lifeMax *= 3;
		    NPC.damage *= 3;
		    NPC.defense *= 3;
	    }
	    var genreNPC = NPC.GetGlobalNPC<DamageCategoryNPC>();
	    genreNPC.artsResistance = 0.25f;
    }
    public override float SpawnChance(NPCSpawnInfo spawnInfo) {
	    bool anyBossDowned =  NPC.downedPlantBoss;
	    if (!anyBossDowned) return 0f;

	    return (SpawnCondition.OverworldDaySlime.Chance + SpawnCondition.OverworldNightMonster.Chance)
	           * NaturalSpawnWeight;
    }
}
