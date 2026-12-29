using ArknightsMod.Content.Projectiles.Phalanx;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Phalanx;

public abstract class PhalanxStaff : VerticalStaffBase
{
    public abstract int Tier { get; }
    public override string Texture => "Terraria/Images/Item_" + new[] { ItemID.AmberStaff, ItemID.RubyStaff, ItemID.AmethystStaff }[Tier];
    internal virtual string HeldTexture => Texture;
    public override void SetDefaults()
    {
        Item.width = 42; Item.height = 58;
        Item.DamageType = DamageClass.Magic;
        Item.mana = 8 + Tier * 3;
        Item.useTime = Item.useAnimation = PhalanxCycle.ChargeDuration;
        ApplyVerticalStaffPose();
        Item.channel = Item.noUseGraphic = Item.noMelee = Item.autoReuse = true;
        Item.knockBack = 4f;
        Item.rare = new[] { ItemRarityID.Orange, ItemRarityID.Pink, ItemRarityID.Red }[Tier];
        Item.value = Item.sellPrice(gold: 2 + Tier * 5);
        Item.shoot = ModContent.ProjectileType<PhalanxWave>();
    }
    // PhalanxFocus draws these staves even at rest. Channeled staves use HoldUp only during use.
    public override void HoldItemFrame(Player player)
    {
        player.bodyFrame.Y = player.bodyFrame.Height * 2;
    }

    // The always-present focus owns the continuous 90-frame charge, including while idle.
    // Keeping the normal use pipeline disabled also prevents double mana payments.
    public override bool CanUseItem(Player player) => false;
    public override bool AltFunctionUse(Player player) => false;

}

public sealed class BeeswaxStaff : PhalanxStaff
{
    public override int Tier => 0;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 607;
    }
    public override void AddRecipes() => CreateRecipe()
     .AddIngredient<global::ArknightsMod.Content.Items.Material.OptimizedDevice>(1)
     .AddIngredient<global::ArknightsMod.Content.Items.Material.OrironCluster>(2).AddIngredient(ItemID.AmberStaff)
        .AddIngredient(ItemID.Amber, 6).AddIngredient(ItemID.SandBlock, 80).AddIngredient(ItemID.Bone, 30)
        .AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>()).Register();
}

public sealed class CarnelianStaff : PhalanxStaff
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Phalanx/CarnelianStaff";
    internal override string HeldTexture => "ArknightsMod/Content/Items/Weapons/Phalanx/CarnelianStaff_Held";
    protected override Microsoft.Xna.Framework.Vector2 VerticalStaffTip => new(57.5f / 58f, .5f / 58f);
    protected override float VerticalStaffRotation => .12f;
    protected override Microsoft.Xna.Framework.Vector2 VerticalStaffOffset => new(12f, 0f);
    public override void HoldItemFrame(Player player)
    {
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full,
            -Microsoft.Xna.Framework.MathHelper.PiOver2 * player.direction);
    }
    public override int Tier => 1;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 2467;
    }
    public override void AddRecipes() => CreateRecipe()
     .AddIngredient<global::ArknightsMod.Content.Items.Material.BipolarNanoflake>(1)
     .AddIngredient<global::ArknightsMod.Content.Items.Material.OptimizedDevice>(2).AddIngredient<BeeswaxStaff>()
        .AddIngredient(ItemID.HallowedBar, 12).AddIngredient(ItemID.SoulofMight, 8).AddIngredient(ItemID.Ruby, 8)
        .AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>()).Register();
}

public sealed class LinStaff : PhalanxStaff
{
    public override int Tier => 2;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 4797;
    }
    public override void AddRecipes() => CreateRecipe()
     .AddIngredient<global::ArknightsMod.Content.Items.Material.D32Steel>(1)
     .AddIngredient<global::ArknightsMod.Content.Items.Material.CuttingFluidSolution>(2).AddIngredient<BeeswaxStaff>()
        .AddIngredient(ItemID.FragmentNebula, 12).AddIngredient(ItemID.Glass, 100).AddIngredient(ItemID.CrystalShard, 25)
        .AddTile(ModContent.TileType<global::ArknightsMod.Content.Tiles.Infrastructure.FactoryTile>()).Register();
}
