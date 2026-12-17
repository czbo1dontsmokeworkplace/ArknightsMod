using ArknightsMod.Content.Projectiles.Sniper.Fiammetta;
using ArknightsMod.Content.Projectiles.Sniper.Artillery;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Catapult;

public sealed class CatapultShell : GrenadeFlight
{
    protected override Color Edge => new(244,132,30);
    protected override void Explode(int damage)
    {
        int blast = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<CatapultExplosion>(), damage, Projectile.knockBack, Projectile.owner,
            MathHelper.Clamp(Projectile.ai[2], ArtilleryBlast.Radius, ArtilleryBlast.Radius * 2f));
        if (Main.projectile.IndexInRange(blast)) Main.projectile[blast].CritChance = Projectile.CritChance;
    }
}
