using System;
using ArknightsMod.Content.Projectiles.Developer;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using Terraria.UI;
using Terraria.UI.Chat;

namespace ArknightsMod.Content.Items.Developer;

// MurasamaBloodLegendaryTooltip's per-glyph shimmer, re-themed as a phosphor sweep.
// The background is a finished sprite, not a stretched MagicPixel strip.
internal static class SR25Tooltip
{
    internal static void Draw(DrawableTooltipLine line)
    {
        float time = Main.GlobalTimeWrappedHourly;
        Vector2 size = line.Font.MeasureString(line.Text) * line.BaseScale;
        Texture2D panel = SR25Visuals.Art("TooltipPlate");
        Main.spriteBatch.Draw(panel, new Rectangle(line.X - 7, line.Y - 2, (int)MathF.Ceiling(size.X) + 14,
            (int)MathF.Ceiling(line.Font.LineSpacing * line.BaseScale.Y) + 4), Color.White);
        float sweep = time * 65 % (size.X + 64) - 32;
        float x = line.X;
        for (int i = 0; i < line.Text.Length; i++)
        {
            string glyph = line.Text[i].ToString();
            float advance = line.Font.MeasureString(glyph).X * line.BaseScale.X;
            float glint = MathHelper.Clamp(1 - Math.Abs(sweep - (x - line.X + advance * .5f)) / 30, 0, 1);
            float pulse = .5f + .5f * MathF.Sin(time * 2.8f - i * .32f);
            Color face = Color.Lerp(new Color(78, 196, 128), new Color(190, 255, 210), pulse);
            face = Color.Lerp(face, Color.White, glint * .85f);
            Vector2 position = new(x, line.Y + MathF.Sin(time * 2 + i * .3f) * .25f);
            Color glow = new Color(60, 255, 144, 0) * (.15f + glint * .35f);
            ChatManager.DrawColorCodedString(Main.spriteBatch, line.Font, glyph, position - Vector2.UnitX,
                glow, line.Rotation, line.Origin, line.BaseScale);
            ChatManager.DrawColorCodedString(Main.spriteBatch, line.Font, glyph, position + Vector2.UnitX,
                glow, line.Rotation, line.Origin, line.BaseScale);
            ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, line.Font, glyph, position, face,
                line.Rotation, line.Origin, line.BaseScale);
            x += advance;
        }
    }
}

// The game builds tooltips from a clone. Record the real hovered slot on that clone
// so an equipped rifle never changes the tooltip of a second rifle in the backpack.
internal sealed class SR25TooltipSlotSystem : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ) On_ItemSlot.MouseHover_ItemArray_int_int += MarkTooltipSlot;
    }

    public override void Unload()
    {
        if (!Main.dedServ) On_ItemSlot.MouseHover_ItemArray_int_int -= MarkTooltipSlot;
    }

    private static void MarkTooltipSlot(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig, Item[] inventory,
        int context, int slot)
    {
        Item previousHover = Main.HoverItem;
        orig(inventory, context, slot);
        if (ReferenceEquals(previousHover, Main.HoverItem) || Main.HoverItem?.ModItem is not SR25 tooltip) return;
        tooltip.ShowEquippedTooltip = !Main.gameMenu
            && context is ItemSlot.Context.EquipAccessory or ItemSlot.Context.ModdedAccessorySlot
            && IsFunctionalSlot(Main.LocalPlayer, inventory, slot);
    }

    private static bool IsFunctionalSlot(Player player, Item[] inventory, int slot)
    {
        if (ReferenceEquals(inventory, player.armor))
            return slot is >= 3 and <= 9 && player.IsItemSlotUnlockedAndUsable(slot);

        if (!ReferenceEquals(ModAccessorySlot.Player, player)
            || slot < 0 || slot >= player.GetModPlayer<ModAccessorySlotPlayer>().SlotCount)
            return false;

        var loader = LoaderManager.Get<AccessorySlotLoader>();
        return ReferenceEquals(inventory[slot], loader.Get(slot, player).FunctionalItem)
            && loader.ModdedIsSpecificItemSlotUnlockedAndUsable(slot, player, vanity: false);
    }
}
