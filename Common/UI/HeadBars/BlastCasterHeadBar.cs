using ArknightsMod.Content.Items.Weapons.BlastCasters;
using ArknightsMod.Content.Projectiles.BlastCasters;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Common.UI.HeadBars;

public sealed class BlastCasterHeadBar : WeaponHeadBar
{
    protected override bool TryGetBar(out HeadBarRequest request)
    {
        request = default;
        if (Player.HeldItem.ModItem is not BlastCasterWeapon weapon || weapon.EnergyCooldown <= 0)
            return false;
        Color tint = BlastCasterRules.Tint(weapon.Kind);
        request = new HeadBarRequest(weapon.EnergyCooldownProgress,
            new HeadBarStyle(new Color(20, 23, 31, 224), tint, Color.Lerp(tint, Color.White, .65f))
                { FillSmoothing = 1f, FadeInTicks = 1, FadeOutTicks = 1, SlidePixels = 0f });
        return true;
    }
}