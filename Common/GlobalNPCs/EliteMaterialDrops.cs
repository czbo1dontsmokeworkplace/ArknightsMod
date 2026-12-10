using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.NPCs.Enemy.Chapter6;
using ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;
using ArknightsMod.Content.NPCs.Enemy.OF.Apostle;
using ArknightsMod.Content.NPCs.Enemy.OF.Mudstone_Colossus;
using ArknightsMod.Content.NPCs.Enemy.OF.Red_Label_Penetration;
using ArknightsMod.Content.NPCs.Enemy.OF.Red_label_Erase;
using ArknightsMod.Content.NPCs.Enemy.Rioter;
using ArknightsMod.Content.NPCs.Enemy.ThroughChapter4;
using ArknightsMod.Content.NPCs.Enemy.ThroughChapter4.RaptorDrone;
using ArknightsMod.Content.NPCs.Enemy.TillChapter7;
using ArknightsMod.Content.NPCs.Friendly;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace ArknightsMod.Common.GlobalNPCs;

public sealed class EliteMaterialDrops : GlobalNPC
{
    public override void ModifyNPCLoot(NPC npc, NPCLoot loot) {
        // Only individually killable enemies with no existing item reward. Arena runs keep their own reward rules.
        int material = npc.ModNPC switch {
            Caster => ModContent.ItemType<Diketon>(),
            SnowHound => ModContent.ItemType<SugarSubstitute>(),
            SnowCaster => ModContent.ItemType<Diketon>(),
            SnowSniper => ModContent.ItemType<OrironShard>(),
            Oneiros => ModContent.ItemType<Ester>(),
            FieryOriginiumSlugNPC => ModContent.ItemType<Orirock>(),
            Rioter => ModContent.ItemType<Oriron>(),
            ArtsMasterA1 => ModContent.ItemType<Device>(),
            ArtsMasterA2 => ModContent.ItemType<Polyketon>(),
            LightShield => ModContent.ItemType<Oriron>(),
            ShieldGuard => ModContent.ItemType<OrirockCube>(),
            MortarGunner => ModContent.ItemType<IntegratedDevice>(),
            Seniorcaster => ModContent.ItemType<LoxicKohl>(),
            ReunionHost => ModContent.ItemType<CoagulatingGel>(),
            ReunionCrusher => ModContent.ItemType<OrironCluster>(),
            ReunionCaster => ModContent.ItemType<Aketon>(),
            ReunionBallista => ModContent.ItemType<IntegratedDevice>(),
            DoubleSword => ModContent.ItemType<Grindstone>(),
            CannotOriginiutant => ModContent.ItemType<CoagulativeNodule>(),
            RaptorDrone => ModContent.ItemType<OptimizedDevice>(),
            InsaneZombieL => ModContent.ItemType<PolymerizedGel>(),
            Red_Label_Penetration => ModContent.ItemType<RefinedSolvent>(),
            Red_label_Erasee => ModContent.ItemType<IncandescentAlloyBlock>(),
            Mudstone_Colossus => ModContent.ItemType<OrirockConcentration>(),
            Apostle => ModContent.ItemType<NucleicCrystalSinter>(),
            _ => 0
        };
        if (material > 0) loot.Add(ItemDropRule.Common(material, 8));
    }
}

