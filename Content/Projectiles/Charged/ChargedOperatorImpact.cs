using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Charged;

public sealed class ChargedOperatorImpact : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private ChargedOperatorKind Kind => (ChargedOperatorKind)(int)Projectile.ai[0];
    private float Radius => Math.Clamp(Projectile.ai[1], 16, 150);
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2; Projectile.friendly = true; Projectile.tileCollide = false;
        Projectile.penetrate = -1; Projectile.timeLeft = 20; Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.timeLeft >= 17 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Vector2.DistanceSquared(targetHitbox.ClosestPointInRect(Projectile.Center), Projectile.Center) <= Radius * Radius;
    public override bool? CanHitNPC(NPC target) => Collision.CanHitLine(Projectile.Center, 1, 1, target.position, target.width, target.height) ? null : false;
    public override void AI()
    {
        Projectile.DamageType = ChargedOperatorRules.IsMelee(Kind) ? DamageClass.Melee : DamageClass.Ranged;
        if (Projectile.timeLeft == 20)
        {
            ChargedOperatorVfx.Burst(Projectile.Center, Kind, 20, Radius);
            if (Kind == ChargedOperatorKind.Firewatch && !Main.dedServ && ChargedOperatorVfx.Visible(Projectile.Center))
            {
                for (int i = 0; i < 28; i++)
                {
                    Vector2 v = (MathHelper.TwoPi * i / 28).ToRotationVector2() * Main.rand.NextFloat(4, 12);
                    Dust.NewDustPerfect(Projectile.Center + v, DustID.Torch, v, 0, default, 1.8f).noGravity = true;
                    if (i % 2 == 0) Dust.NewDustPerfect(Projectile.Center + v * 2, DustID.Smoke,
                        v * .45f - Vector2.UnitY * 3, 45, Color.DarkSlateGray, 2.2f).noGravity = true;
                }
            }
            if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item14 with { Volume = .32f, Pitch = .2f }, Projectile.Center);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float life = 1 - Projectile.timeLeft / 20f;
        Color color = ChargedOperatorRules.ColorFor(Kind);
        if (Kind == ChargedOperatorKind.Firewatch)
        {
            StrikeLight.Ring(Projectile.Center, Radius * MathF.Sqrt(life), 0, .54f, Color.Orange, 1 - life);
            StrikeLight.Star(Projectile.Center, Radius * (1 - life), .2f, ArtsPulse.Flame, 1 - life);
        }
        string body = Kind switch { ChargedOperatorKind.Melantha => "ImpactPetals", ChargedOperatorKind.Matoimaru => "CrystalVortex",
            ChargedOperatorKind.Franka => "ForwardFlame", ChargedOperatorKind.Andreana => "CrystalVortex", _ => "RuptureRing" };
        using (var bodyPass = new ChargedOperatorVfx.Pass(false))
            ChargedOperatorVfx.Sprite(body, Projectile.Center, new Vector2(Radius * 2 * (.35f + .65f * life)),
                Color.Lerp(new Color(18, 12, 28), color, .25f) * (1 - life) * .55f, Projectile.identity * .7f);
        using var pass = new ChargedOperatorVfx.Pass(true);
        ChargedOperatorVfx.Sprite(body, Projectile.Center, new Vector2(Radius * 2 * (.35f + .65f * life)), color * (1 - life) * .6f, Projectile.identity * .7f);
        ChargedOperatorVfx.Sprite("StarCore", Projectile.Center, new Vector2(Radius * .7f), Color.Lerp(color, Color.White, .25f) * (1 - life) * .5f);
        return false;
    }
}

// Firewatch staggers three vertical strikes. Nearl keeps the persistent Blazing Sun.
public sealed class ChargedOperatorField : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private int age;
    private int Slot => (int)Projectile.ai[2] % 3;
    private int Flight => 32 + Slot * 4;
    private int Launch => Slot * 9;
    private float Fall => Math.Clamp((age - Launch) / (float)Flight, 0f, 1f);
    // Constant acceleration from rest. The missile, exhaust and hit all share the marked column.
    private Vector2 Tip => Projectile.Center - Vector2.UnitY * (660f * (1f - Fall * Fall));
    private static Vector2 Axis => Vector2.UnitY;
    private ChargedOperatorKind Kind => (ChargedOperatorKind)(int)Projectile.ai[0];
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2; Projectile.friendly = true; Projectile.tileCollide = false;
        Projectile.penetrate = -1; Projectile.timeLeft = 3600; Projectile.netImportant = true;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = 60;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.ai[1] == 3 && age % 60 < 3 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Vector2.DistanceSquared(targetHitbox.ClosestPointInRect(Projectile.Center), Projectile.Center) < 120 * 120;
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.DefenseEffectiveness *= 0;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => OperatorStunNPC.TryApply(target, 30);
    public override void AI()
    {
        age++; Player owner = Main.player[Projectile.owner];
        Projectile.DamageType = Projectile.ai[1] == 3 ? DamageClass.Melee : DamageClass.Ranged;
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        if (Projectile.ai[1] == 2)
        {
            // The first mark is fixed on spawn. Later marks may follow the enemy until launch.
            int target = (int)Projectile.ai[2] / 3 - 1;
            if (age <= Launch && Main.npc.IndexInRange(target))
            {
                if (Main.npc[target].CanBeChasedBy())
                    Projectile.Center = Main.npc[target].Center;
                if (age == Launch && Projectile.owner == Main.myPlayer)
                {
                    Projectile.ai[2] = Slot; // Sync the final mark without a live target.
                    Projectile.netUpdate = true;
                }
            }
            if (age < Launch) return;
            if (!Main.dedServ && ChargedOperatorVfx.Visible(Tip))
            {
                Vector2 tail = Tip - Axis * 29f;
                Lighting.AddLight(tail, .75f, .49f, .14f);
                var smoke = Dust.NewDustPerfect(tail, DustID.Smoke, -Axis * 2 + Main.rand.NextVector2Circular(1.2f, 1.2f),
                    65, new Color(68, 78, 80), Main.rand.NextFloat(1.25f, 1.8f));
                smoke.noGravity = true;
                Dust.NewDustPerfect(tail, DustID.Torch, -Axis * 5, 0, default, 1.4f).noGravity = true;
            }
            if (age < Launch + Flight) return;
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<ChargedOperatorImpact>(), Projectile.damage, 6, Projectile.owner, (int)Kind, 130);
            Projectile.Kill();
            return;
        }
        if (owner.HeldItem.ModItem is not ChargedOperatorWeapon weapon || weapon.Kind != Kind ||
            (Projectile.owner == Main.myPlayer && ChargedOperatorPlayer.ActiveSkill(owner) != 3) || age > Projectile.ai[2])
        { Projectile.Kill(); return; }
        if (age % 30 == 1) ChargedOperatorVfx.Burst(Projectile.Center, Kind, 8, 100);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.ai[1] == 2)
        {
            StrikeLight.Ring(Projectile.Center, 68 - 38 * Fall, 0, .4f, new Color(106,251,161), .75f);
            if (age < Launch) return false;
            Vector2 tip = Tip, axis = Axis, normal = new(-axis.Y, axis.X);
            var stripe = new Color(159, 238, 187);
            ArtsPulse.Line(tip - axis * 31, tip, 10, new Color(34,57,56), 1, true);
            ArtsPulse.Line(tip - axis * 29, tip - axis * 4, 3, stripe, 1);
            for (int side = -1; side <= 1; side += 2)
                ArtsPulse.Line(tip - axis * 19, tip - axis * 37 + normal * side * 10, 5, new Color(33,66,66), 1, true);
            StrikeLight.Star(tip - axis * 34, 28, .2f, ArtsPulse.Flame, .92f);
            using var glow = new ChargedOperatorVfx.Pass(true);
            ChargedOperatorVfx.Line(tip - axis * 34, tip - axis * (68 + 61 * Fall), new Color(255,151,46) * .6f, 9);
            ChargedOperatorVfx.Line(tip - axis * 34, tip - axis * (60 + 35 * Fall), Color.LightYellow, 4);
            return false;
        }
        using var pass = new ChargedOperatorVfx.Pass(true);
        Color color = ChargedOperatorRules.ColorFor(Kind);
        ChargedOperatorVfx.Sprite("RuptureRing", Projectile.Center, new Vector2(240, 80), color * .3f);
        ChargedOperatorVfx.Sprite("StarCore", Projectile.Center - new Vector2(0, 42), new Vector2(48, 120), color * .65f, MathHelper.PiOver2);
        return false;
    }
}
