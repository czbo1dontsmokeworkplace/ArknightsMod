using ArknightsMod.Systems;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Red_Label_Penetration;

/// <summary>红标渗透者：0～7 待机，8～15 移动，16～27 射击，贴身仍使用射击。</summary>
public class Red_Label_Penetration : RedLabelEnemy
{
    protected override int FrameCount => 28;
    protected override int IdleStart => 0;
    protected override int IdleFrames => 8;
    protected override int MoveStart => 8;
    protected override int MoveFrames => 8;
    protected override int ShootStart => 16;
    protected override int ShootFrames => 12;
    protected override int ShootReleaseFrame => 4; // 贴图第 20 帧，武器已伸向前方。
    protected override Vector2 MuzzleOffset => new(24f, -10f);
    protected override float ShootRange => 30f * 16f;
    protected override float ShotSpeed => 10f;
    protected override int ShotDamage => 6;
    protected override int ShotProjectileType => ModContent.ProjectileType<RedLabelPenetrationProjectile>();
    protected override int ShotCooldown => 60;

    private const float NaturalSpawnWeight = 0.05f;
    public override void SetDefaults() {
	    NPC.width = Player.defaultWidth;
	    NPC.height = Player.defaultHeight;
	    NPC.damage = 8;
	    NPC.defense = 10;
	    NPC.lifeMax = 120;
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
