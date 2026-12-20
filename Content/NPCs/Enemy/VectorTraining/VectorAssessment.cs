using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed class VectorAssessment : ModSystem
{
    internal static bool Downed;
    public override void ClearWorld() => Downed = false;
    public override void SaveWorldData(TagCompound tag) { if (Downed) tag["RosmontisTrial"] = true; }
    public override void LoadWorldData(TagCompound tag) => Downed = tag.ContainsKey("RosmontisTrial");
    public override void NetSend(BinaryWriter writer) => writer.Write(Downed);
    public override void NetReceive(BinaryReader reader) => Downed = reader.ReadBoolean();

    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("BossChecklist", out var checklist))
            checklist.Call("LogBoss", Mod, nameof(RosmontisTrial), 12.75f, (Func<bool>)(() => Downed),
                new List<int> { ModContent.NPCType<RosmontisTrial>() },
                new Dictionary<string, object> {
                    ["spawnItems"] = new List<int> { ModContent.ItemType<VectorLicense>() },
                    ["spawnInfo"] = Language.GetText("Mods.ArknightsMod.NPCs.RosmontisTrial.BossChecklistIntegration.SpawnInfo")
                });
    }
}

public sealed class VectorLicense : ModItem
{
    public override string Texture => "Terraria/Images/Item_" + ItemID.GPS;
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 13;
    }
    public override void SetDefaults()
    {
        Item.width = Item.height = 30;
        Item.rare = ItemRarityID.Yellow;
        Item.maxStack = 1;
        Item.consumable = false;
        Item.useTime = Item.useAnimation = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
    }
    public override bool CanUseItem(Player player) => NPC.downedPlantBoss &&
        !NPC.AnyNPCs(ModContent.NPCType<RosmontisTrial>()) && TrialGround.TrySpawn(player, out _);

    public override bool? UseItem(Player player)
    {
        if (!CanUseItem(player)) return false;
        if (player.whoAmI == Main.myPlayer)
        {
            SoundEngine.PlaySound(SoundID.Item29, player.Center);
            int type = ModContent.NPCType<RosmontisTrial>();
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
            else NPC.SpawnOnPlayer(player.whoAmI, type);
        }
        return true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.HallowedBar, 8)
        .AddIngredient(ItemID.ChlorophyteBar, 6).AddIngredient(ItemID.Wire, 10)
        .AddTile(TileID.MythrilAnvil).AddCondition(Condition.DownedPlantera).Register();
}

// All coordinates refer to the top of the supporting tile, never the NPC centre.
internal static class TrialGround
{
    internal static bool Find(float x, float start, float end, out Vector2 floor)
    {
        floor = default;
        int col = (int)(x / 16f);
        if (col < 12 || col >= Main.maxTilesX - 12) return false;
        int max = Math.Min(Main.maxTilesY - 12, (int)(end / 16));
        for (int row = Math.Max(12, (int)(start / 16)); row <= max; row++)
        {
            Tile t = Main.tile[col, row];
            if (!t.HasUnactuatedTile) continue;
            int type = t.TileType;
            if (Main.tileSolidTop[type] ? t.TileFrameY != 0 : !Main.tileSolid[type]) continue;
            float y = row * 16 + (t.IsHalfBlock ? 8 : 0);
            if (t.TopSlope) y += t.Slope == SlopeType.SlopeDownRight ? x % 16 : 16 - x % 16;
            if (y < start || y > end) continue;
            floor = new(x, y);
            return true;
        }
        return false;
    }

    internal static bool TrySpawn(Player p, out Vector2 floor)
    {
        for (int i = 0; i < 22; i++)
        {
            float x = p.Center.X + (i % 2 == 0 ? p.direction : -p.direction) * (432 - i / 2 * 24);
            if (Find(x, p.Bottom.Y - 90, p.Bottom.Y + 670, out floor) &&
                !Collision.SolidCollision(floor - new Vector2(46, 208), 92, 206)) return true;
        }
        floor = default;
        return false;
    }
}
