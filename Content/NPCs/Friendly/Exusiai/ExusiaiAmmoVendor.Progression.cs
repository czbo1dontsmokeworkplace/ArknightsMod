using Terraria;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed partial class ExusiaiAmmoVendor
{
    private enum Unlock {
        Base, Evil, Skeletron, Hardmode, AnyMech, AllMechs, Plantera, Golem, Martians, Duke, MoonLord,
        Cryogen, Plaguebringer, Providence, Devourer, Thorn, Janitor, Volt
    }

    private static bool Progress(Unlock phase) => phase switch {
        Unlock.Base=>true,Unlock.Evil=>NPC.downedBoss2,Unlock.Skeletron=>NPC.downedBoss3,
        Unlock.Hardmode=>Main.hardMode,Unlock.AnyMech=>NPC.downedMechBossAny,Unlock.AllMechs=>NPC.downedMechBoss1&&NPC.downedMechBoss2&&NPC.downedMechBoss3,
        Unlock.Plantera=>NPC.downedPlantBoss,Unlock.Golem=>NPC.downedGolemBoss,Unlock.Martians=>NPC.downedMartians,
        Unlock.Duke=>NPC.downedFishron,Unlock.MoonLord=>NPC.downedMoonlord,_=>false
    };
}
