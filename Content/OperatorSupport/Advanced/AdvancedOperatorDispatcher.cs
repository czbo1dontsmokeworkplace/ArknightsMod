using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Material;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

// Bits identify fixed operators, never inventory slots. Keep this order stable in saves.
[Autoload(false)]
public sealed class AdvancedOperatorDispatcher : OperatorDispatcher
{
    internal const int Wisadel = 43, Rosmontis = 41, Tragodia = 46, Closure = 62,
        Ebenholz = 52, Oblivionis = 27, TexasAlter = 50;
    internal const int Entelechia = 23, Fiammetta = 38, Chen = 22, Gavial = 69,
        Reed = 34, Necrass = 18, Carnelian = 54, Typhon = 42, Bagpipe = 12,
        Ulpianus = 30, Lin = 55, Nian = 13, Blaze = 67, Mudrock = 20;
    internal const int MaxActive = 5;
    internal static readonly int[] Roster = [
        Wisadel, Rosmontis, Tragodia, Closure, Ebenholz, Oblivionis, TexasAlter,
        Entelechia, Fiammetta, Chen, Gavial, Reed, Necrass, Carnelian,
        Typhon, Bagpipe, Ulpianus, Lin, Nian, Blaze, Mudrock
    ];
    private int selected = 7; // First three operators.
    internal bool Enabled(int index) => (uint)index < Roster.Length && (selected & (1 << index)) != 0;
    internal int Count => System.Numerics.BitOperations.PopCount((uint)selected);

    internal bool Toggle(int index)
    {
        if ((uint)index >= Roster.Length || !Enabled(index) && Count >= MaxActive) return false;
        selected ^= 1 << index;
        if (!Enabled(index)) Withdraw(Roster[index]);
        return true;
    }

    internal void ClearSelection()
    {
        selected = 0;
        Withdraw();
    }

    // This also runs when the inventory has paused the simulation.
    private void Withdraw(int id = 0)
    {
        if (!OperatorWeaponRuntime.Available) return;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is FieldOperator actor && actor.Terminal == this &&
                (id == 0 || actor.OperatorId == id))
                p.Kill();
    }

    private void Restore(int bits)
    {
        selected = 0;
        for (int i = 0; i < Roster.Length && Count < MaxActive; i++)
            if ((bits & (1 << i)) != 0) selected |= 1 << i;
    }

    // https://github.com/Kengxxiao/ArknightsGameData/blob/master/zh_CN/gamedata/excel/character_table.json
    // phases[2].attributesKeyFrames[-1].data.atk (Lv 90, before trust, potential and modules).
    // The idle body is measured feet to crown in the existing mesh's source pixels.
    // Exclude raised weapons and scenery. The portrait is a crop of the existing card.
    internal readonly record struct OperatorData(int Attack, float Height, Rectangle Portrait);
    internal static OperatorData Data(int id) => id switch
    {
        Wisadel     => new(687,  390, new( 90,  19, 111, 111)),
        Rosmontis   => new(688,  385, new( 89,  36, 102, 102)),
        Tragodia    => new(490,  413, new( 32,   4, 112, 112)),
        Closure     => new(480,  368, new( 78,   1, 110, 110)),
        Ebenholz    => new(1400, 434, new( 49,   7, 120, 120)),
        Oblivionis  => new(725,  349, new( 13,   1, 124, 124)),
        TexasAlter  => new(569,  377, new( 79,   5, 119, 119)),
        Entelechia  => new(700,  380, new( 78,  61,  92,  92)),
        Fiammetta   => new(861,  402, new( 46,   4, 122, 122)),
        Chen        => new(610,  385, new( 51,   1, 112, 112)),
        Gavial      => new(766,  397, new( 26,   1, 115, 115)),
        Reed        => new(550,  428, new( 84,   1,  91,  91)),
        Necrass     => new(633,  439, new(109,   4, 116, 116)),
        Carnelian   => new(846,  412, new( 12,   1, 125, 125)),
        Typhon      => new(1045, 430, new( 73,  13, 119, 119)),
        Bagpipe     => new(586,  361, new( 71,  56, 107, 107)),
        Ulpianus    => new(1569, 425, new( 77,   4, 119, 119)),
        Lin         => new(849,  381, new( 49,   6, 117, 117)),
        Nian        => new(619,  377, new( 93,   1,  94,  94)),
        Blaze       => new(765,  414, new( 56,   1, 108, 108)),
        Mudrock     => new(882,  451, new( 42,   1, 127, 127)),
        _ => throw new System.ArgumentOutOfRangeException(nameof(id))
    };

    internal static string ArtName(int id) => id switch
    {
        Wisadel => nameof(Wisadel),
        Rosmontis => nameof(Rosmontis),
        Tragodia => nameof(Tragodia),
        Closure => nameof(Closure),
        Ebenholz => nameof(Ebenholz),
        Oblivionis => nameof(Oblivionis),
        TexasAlter => nameof(TexasAlter),
        Entelechia => nameof(Entelechia),
        Fiammetta => nameof(Fiammetta),
        Chen => nameof(Chen),
        Gavial => nameof(Gavial),
        Reed => nameof(Reed),
        Necrass => nameof(Necrass),
        Carnelian => nameof(Carnelian),
        Typhon => nameof(Typhon),
        Bagpipe => nameof(Bagpipe),
        Ulpianus => nameof(Ulpianus),
        Lin => nameof(Lin),
        Nian => nameof(Nian),
        Blaze => nameof(Blaze),
        Mudrock => nameof(Mudrock),
        _ => null
    };
    internal const string Art = "ArknightsMod/Assets/Advanced/";
    internal static void Card(int id, Rectangle box, Color tint)
    {
        var art = ModContent.Request<Texture2D>(Art + ArtName(id) + "Card", AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(art, OperatorCatalog.FitPortrait(art.Width, art.Height, box), null, tint);
    }

    public override string Texture => Art + "Terminal";
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.accessory = false;
        Item.DamageType = DamageClass.Summon;
        Item.sentry = true;
        Item.damage = Data(Wisadel).Attack;
        Item.noMelee = Item.noUseGraphic = true;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useAnimation = Item.useTime = 12;
        Item.width = 46;
        Item.height = 42;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 28);
    }

    // A drag release is the only use. Never generate a second shot via ItemCheck.
    public override bool CanUseItem(Player player) => false;
    public override bool CanEquipAccessory(Player player, int slot, bool modded) => false;
    public override void UpdateAccessory(Player player, bool hideVisual) { }
    public override bool CanReforge() => false;
    public override bool AllowPrefix(int pre) => false;

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        // A single damage number would be misleading for a roster of 21 weapons.
        tooltips.RemoveAll(line => line.Mod == "Terraria" &&
            line.Name is "Damage" or "CritChance" or "Speed" or "Knockback");
    }

    public override void SaveData(TagCompound tag)
    {
        tag["selected"] = selected;
    }
    public override void LoadData(TagCompound tag)
    {
        Restore(tag.ContainsKey("selected") ? tag.GetInt("selected") : 7);
    }
    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(selected);
    }
    public override void NetReceive(BinaryReader reader)
    {
        Restore(reader.ReadInt32());
    }

    // Standalone recipe: never consume a tactical terminal containing the player's weapons.
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<CarbonBrick>(4).AddIngredient<IntegratedDevice>(2)
        .AddIngredient(ItemID.HallowedBar, 12).AddTile(TileID.MythrilAnvil).Register();
}
