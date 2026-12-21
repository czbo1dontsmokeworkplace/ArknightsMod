using ArknightsMod.Content.Items.Weapons.Guard.Mousse;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Projectiles.Guard.ArtsFighter;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Mousse;

public sealed class MousseLightSlash : ArtsFighterSlash
{
    private bool playedOriginalContact;

    protected override int WeaponType => ModContent.ItemType<MousseGlove>();
    protected override Color SlashColor => new Color(214, 218, 226);
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.ai[2] == 1f) target.AddBuff(ModContent.BuffType<MousseScratch>(), 300);
        if (!playedOriginalContact && damageDone > 0 && Projectile.owner == Main.myPlayer)
        {
            playedOriginalContact = true;
            MousseOriginalAudio.TryPlay(Projectile.owner, target.Center, isSkillTwo: false);
        }
        OperatorStroke.Flash(target.Center, new Color(190, 199, 214), 22f);
    }
}
