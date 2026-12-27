using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.DataStructures;
using ArknightsMod.Content.Projectiles.Caster.Gitano;
using ArknightsMod.Content.Projectiles.Caster.Skyfire;
using ArknightsMod.Content.Projectiles.Caster.Leonhardt;

namespace ArknightsMod.Content.Projectiles.Caster.SpreadArts;

// ai[0] = 1 Gitano, 2 Leonhardt, 3 Skyfire. No flying projectile or contact hit.
public sealed class DelayedArts : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=2;
        Projectile.tileCollide=false;
        Projectile.timeLeft=30;
        Projectile.DamageType=DamageClass.Magic;
    }
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    internal static void Place(Player player,IEntitySource source,int kind,int damage,float kb)
    {
        Vector2 point=Vector2.Clamp(Main.MouseWorld,new Vector2(16),new Vector2(Main.maxTilesX*16-16,Main.maxTilesY*16-16));
        int id=Projectile.NewProjectile(source,point,Vector2.Zero,ModContent.ProjectileType<DelayedArts>(),
            damage,kb,player.whoAmI,kind);
        if(Main.projectile.IndexInRange(id))Main.projectile[id].CritChance=player.GetWeaponCrit(player.HeldItem);
    }
    // ai[2] is set only by the delayed normal cast. Independent skill bursts use their own damage.
    internal static int AfterfieldDamage(Projectile burst, float ratio)
        => Math.Max(1, (int)((burst.ai[2] > 0 ? burst.ai[2] : burst.damage) * ratio));

    public override void OnKill(int timeLeft)
    {
        if(timeLeft>0 || !Main.player[Projectile.owner].active) return;
        int kind=(int)Projectile.ai[0];
        if(!Main.dedServ && kind!=2)
            SoundEngine.PlaySound(kind==1?Terraria.ID.SoundID.Item27:Terraria.ID.SoundID.DD2_ExplosiveTrapExplode,Projectile.Center);
        if(Projectile.owner!=Main.myPlayer)return;
        int type=kind switch {1=>ModContent.ProjectileType<GitanoBurst>(),2=>ModContent.ProjectileType<LeonhardtDetonation>(),_=>ModContent.ProjectileType<SkyfireImpact>()};
        // The burst uses the shot damage. Only its afterfield keeps the old scaling and rounding.
        float fieldScale = kind switch { 1 => .7f, 2 => 1.65f, _ => 1.4f };
        int fieldBase = Math.Max(1, (int)(Projectile.damage * fieldScale));
        int id = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero, type,
            Projectile.damage, Projectile.knockBack, Projectile.owner, kind == 2 ? 1 : 0, ai2: fieldBase);
        if(Main.projectile.IndexInRange(id))Main.projectile[id].CritChance=Projectile.CritChance;
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
