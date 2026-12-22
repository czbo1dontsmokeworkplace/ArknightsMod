using ArknightsMod.Common.UI.HeadBars;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

public sealed class EndfieldGauge : WeaponHeadBar
{
    // Only shared battle SP belongs above the player. SkillGauge draws the held ultimate.
    internal readonly record struct Ultimate(int Charge, int Max, int Cooldown, int Remaining, int Duration)
    {
        internal bool Ready => Max > 0 && Charge >= Max && Cooldown == 0 && Remaining == 0;
    }

    internal static Ultimate HeldUltimate(Player player)
    {
        switch (player.HeldItem.ModItem)
        {
            case Operators.OperatorWeapon weapon:
                return player.GetModPlayer<Operators.OperatorPlayer>().State(weapon.Kind).Meter;
            case AzureThunder.AzureThunder:
                return player.GetModPlayer<AzureThunder.ThunderPlayer>().Meter;
            case Arsenal.FieldBlade blade:
                return player.GetModPlayer<Arsenal.BladePlayer>().State(blade.Frost).Meter;
            case Tangtang.BrigandsCalling:
                return player.GetModPlayer<Tangtang.BrigandPlayer>().Meter;
            case Yvonne.ArtsTyrant:
                var y = player.GetModPlayer<Yvonne.ArtsTyrantPlayer>();
                return new(y.Charge, Yvonne.ArtsTyrantPlayer.ChargeLimit, y.UltimateRemaining,
                    y.Rapid, Yvonne.ArtsTyrantPlayer.RapidDuration);
            case Perlica.WildWanderer:
                var w = player.GetModPlayer<Perlica.WildWandererPlayer>();
                return new(w.Charge, Perlica.WildWandererPlayer.MaxCharge, w.UltimateCooldown,
                    w.UltimateTicks, Perlica.WildWandererPlayer.UltimateDuration);
            case Ardelia.StarryBeach:
                var s = player.GetModPlayer<Ardelia.StarryBeachPlayer>();
                return new(s.Charge, Ardelia.StarryBeachPlayer.MaxCharge, s.PartyCooldown,
                    s.PartyTicks, Ardelia.StarryBeachParty.Duration);
            default:
                return default;
        }
    }

    protected override bool TryGetBar(out HeadBarRequest request)
    {
        request = default;
        if (!EndfieldCombat.Equipped(Player)) return false;

        Color tint = Player.HeldItem.ModItem switch
        {
            Operators.OperatorWeapon weapon => weapon.Accent,
            Yvonne.ArtsTyrant => new Color(105, 230, 254),
            Perlica.WildWanderer => new Color(252, 221, 107),
            Arsenal.ForgeScathe => new Color(255, 99, 43),
            Arsenal.Khravengger => new Color(142, 195, 255),
            AzureThunder.AzureThunder => new Color(90, 255, 202),
            Tangtang.BrigandsCalling => new Color(33, 231, 188),
            _ => new Color(255, 161, 215)
        };
        request = new HeadBarRequest(EndfieldCombat.SP(Player) / (float)EndfieldCombat.MaxSP,
            new HeadBarStyle(new Color(20, 23, 31, 224), tint, Color.Lerp(tint, Color.White, .65f))
                { FillSmoothing = 1f, FadeInTicks = 4, FadeOutTicks = 8 });
        return true;
    }
}
