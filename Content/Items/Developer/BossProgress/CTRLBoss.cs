using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Developer.BossProgress;

public sealed class CTRLBoss : ModItem
{
    public override string Texture => "Terraria/Images/Item_" + ItemID.SuspiciousLookingEye;

    public override void SetDefaults()
    {
        Item.width = 44;
        Item.height = 48;
        Item.useTime = Item.useAnimation = 12;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.noMelee = true;
        Item.rare = ItemRarityID.Cyan;
    }

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player) =>
        player.whoAmI == Main.myPlayer && !Main.mapFullscreen && !Main.blockMouse &&
        !player.mouseInterface && !BossPanel.Hovering && !Main.playerInventory && player.talkNPC == -1;

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
            BossPanel.Toggle(player.altFunctionUse == 2);
        return true;
    }

    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        Texture2D texture = TextureAssets.Item[Type].Value;
        float pulse = 0.7f + 0.3f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4.4f);
        Color outlineColor = new Color(230, 70, 70, 0);
        float distance = 2f + pulse * 1.6f;

        for (int i = 0; i < 8; i++)
        {
            Vector2 offset = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * distance;
            spriteBatch.Draw(texture, position + offset, frame, outlineColor * (0.5f * pulse), 0f, origin, scale, SpriteEffects.None, 0f);
        }
        return true;
    }
}
