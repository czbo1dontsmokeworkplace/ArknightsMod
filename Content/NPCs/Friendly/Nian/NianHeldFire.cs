using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

internal sealed class NianHeldFire : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

    protected override void Draw(ref PlayerDrawSet draw)
    {
        Player player = draw.drawPlayer;
        Item held = player.HeldItem;
        if (draw.shadow != 0 || player.invis || player.dead ||
            player.itemAnimation <= 0 || held.noUseGraphic || !held.TryGetGlobalItem(out ForgeImprint imprint) ||
            imprint.Mode == ForgeKind.None) return;

        var texture = TextureAssets.Item[held.type].Value;
        for (int i = draw.DrawDataCache.Count - 1; i >= 0; i--)
        {
            DrawData weapon = draw.DrawDataCache[i];
            if (weapon.texture != texture) continue;
            Vector2 size = (weapon.sourceRect ?? texture.Bounds).Size();
            Vector2 center = weapon.position + ((size * .5f - weapon.origin) * weapon.scale).RotatedBy(weapon.rotation);
            float width = MathHelper.Clamp((size * weapon.scale).Length(), 34f, 85f);
            bool rapid = player.itemAnimationMax < 13;
            float power = rapid ? .29f : .47f;
            draw.DrawDataCache.Insert(i, NianKiln.Fire(center - new Vector2(0, width * .14f),
                new Vector2(width * .83f, width), imprint.Mode, power));
            Color edge = NianKiln.Tint(imprint.Mode);
            edge.A = 0;
            weapon.color = edge * power;
            weapon.shader = 0;
            weapon.position.Y -= 1.6f;
            draw.DrawDataCache.Insert(i + 1, weapon);
            break;
        }
    }
}
