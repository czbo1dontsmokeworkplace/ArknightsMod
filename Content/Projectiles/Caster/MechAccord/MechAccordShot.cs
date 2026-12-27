using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Content.Projectiles.Caster.Goldenglow;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.MechAccord;

public class MechAccordShot : ModProjectile
{
    // ai[0..1] store the immutable emitter, ai[2] packs the victim and visual variant.
    private int Flags => (int)Projectile.ai[2];
    private int Victim => Flags & 255;
    private UnitKind Kind => (UnitKind)((Flags >> 8) & 3);
    private int Mode => (Flags >> 10) & 7;
    private bool Blast => (Flags & 8192) != 0;
    internal float ArtsPenetration => (Flags & (1 << 18)) != 0 ? .15f : 0;
    private int Rank => (Flags >> 14) & 15;
    private Vector2 Start => new(Projectile.ai[0], Projectile.ai[1]);
    private int Delay => Kind == UnitKind.Goldenglow ? 0 : 6;
    private int Age => 26 - Projectile.timeLeft;
    public override string Texture => "Terraria/Images/Projectile_0";

    internal static void Launch(Player player, MechAccordStaffBase staff, Vector2 start, NPC target,
        int mode, float multiplier, bool unit, bool blast = false)
    {
        int type = staff.Kind != UnitKind.Goldenglow ? ModContent.ProjectileType<MechAccordShot>()
            : unit ? ModContent.ProjectileType<GoldenglowDroneHit>() : ModContent.ProjectileType<GoldenglowLightningStrike>();
        int rank = MechAccordStaffBase.Rank(player.GetModPlayer<WeaponPlayer>());
        int flags = target.whoAmI | (int)staff.Kind << 8 | mode << 10 | (blast ? 8192 : 0) | rank << 14;
        int damage = Math.Max(1, (int)MathF.Round(player.GetWeaponDamage(staff.Item) * multiplier));
        if (staff.Kind == UnitKind.Goldenglow && staff.EliteStage >= 2) flags |= 1 << 18;
        Projectile.NewProjectile(player.GetSource_ItemUse(staff.Item), target.Center,
            Vector2.Zero, type, damage, unit ? 0 : staff.Item.knockBack, player.whoAmI, start.X, start.Y, flags);
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2100;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 26;
    }

    public override void AI()
    {
        if (Age <= Delay && Victim < Main.maxNPCs && Main.npc[Victim].active)
            Projectile.Center = Main.npc[Victim].Center;
        if (Age == Delay && !Main.dedServ)
        {
            SoundStyle sound = Kind switch
            {
                UnitKind.Click => SoundID.Item12,
                UnitKind.Rockrock => SoundID.Item91,
                _ => new SoundStyle("ArknightsMod/Assets/Effects/Goldenglow/LightningStrikeHit")
            };
            SoundEngine.PlaySound(sound with { Volume = Blast ? .5f : .22f, Pitch = Blast ? -.32f : .12f,
                PitchVariance = .16f, MaxInstances = 3 }, Projectile.Center);
        }
    }

    public override bool? CanDamage() => Age == Delay ? null : false;
    public override bool? CanHitNPC(NPC target) => Blast || target.whoAmI == Victim ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Blast ? Vector2.DistanceSquared(Projectile.Center, targetHitbox.ClosestPointInRect(Projectile.Center)) <= 96 * 96
            : projHitbox.Intersects(targetHitbox);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.owner != Main.myPlayer || GoldenglowSlowNPC.IsBoss(target)) return;
        if (Kind == UnitKind.Goldenglow && Mode == 3)
            target.AddBuff(ModContent.BuffType<GoldenglowSlow>(), 30);
        if (Kind == UnitKind.Click && Mode == 2 && OperatorStunNPC.CanStun(target) &&
            Main.rand.Next(100) < (Rank < 3 ? 20 : Rank < 7 ? 23 : 27))
        {
            int duration = Rank < 6 ? 24 : Rank < 9 ? 42 : 60;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                target.AddBuff(ModContent.BuffType<StunDebuff>(), duration);
            else OperatorStunNPC.TryApply(target, duration);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Age < Delay) return false;
        return global::ArknightsMod.Content.Projectiles.ClassicWeaponSprite.Draw(Projectile,
            Terraria.ID.ProjectileID.IceBolt, lightColor);
    }
}
