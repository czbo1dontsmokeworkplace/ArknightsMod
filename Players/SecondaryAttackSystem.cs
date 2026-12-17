using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Players;

// Only alternate attacks. Switching, detonation, recall and charge-release controls
// continue to own their edges. Let Terraria handle reach, UI, cooldown and re-use.
public sealed class SecondaryAttackSystem : ModSystem
{
    public override void PostSetupContent()
    {
        foreach (ModItem item in Mod.GetContent<ModItem>())
        {
            if (item.Name is "HeavensDeluge" or "ShawAxe" or "EthanYoyo" or "RopeClaw"
                or "StarryBeach" or "WildWanderer" or "ArtsTyrant" or "AstraSword"
                or "SurtrLaevatain" or "SilverAshWeapon" or "FrostleafAxe"
                or "ThornsWeapon" or "MidnightSword" or "LapplandSwords" or "TyphonBow"
                or "_12FWand" or "GitanoOrb" or "Lava_Dagger" or "LeonhardtStaff" or "MostimaStaff"
                or "SkyfireStaff" or "NecrassScepter" or "AreneSword"
                || item is Content.Items.Weapons.Sniper.CrossbowWeaponBase)
                ItemID.Sets.ItemsThatAllowRepeatedRightClick[item.Type] = true;
        }
    }
}
