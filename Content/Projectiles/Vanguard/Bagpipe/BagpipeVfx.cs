using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Vanguard;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Vanguard.Bagpipe;

internal static class BagpipeVfx
{
    internal static readonly Color Fire = new(255, 214, 110);
    internal static readonly Color Core = new(255, 250, 225);
    internal static readonly Color Flame = new(255, 120, 50);
    internal static readonly Color Brass = new(225, 180, 80);

    internal static void Thrust(Vector2 tip, Vector2 dir, int skill, int shot = 0)
    {
        if (Main.dedServ) return;
        float rot = dir.ToRotation();
        float strength = skill == 3 ? 1.2f + shot * .15f : 1f;
        Color core = skill == 1 ? Fire : Core;
        OperatorReworkVfx.Spawn(RfxKind.Bloom, tip + dir * 5, dir * 1.8f, new Vector2(40, 20) * strength, core * .85f, 6, rot);
        OperatorReworkVfx.Spawn(RfxKind.Star, tip, Vector2.Zero, new Vector2(7, 23) * strength, Core * .8f, 5, rot);
        Steam(tip, dir, skill == 3 ? 6 : 4, strength);
        Lighting.AddLight(tip, Fire.ToVector3() * .7f);
    }

    private static void Steam(Vector2 point, Vector2 dir, int count, float strength)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = dir.RotatedByRandom(.75f) * Main.rand.NextFloat(1.6f, 4.5f) - Vector2.UnitY * .55f;
            float width = Main.rand.NextFloat(17, 28) * strength;
            // BloomCircle stores its mask in RGB. The additive pass leaves black texels invisible.
            OperatorReworkVfx.Spawn(RfxKind.Bloom, point + Main.rand.NextVector2Circular(4, 4), velocity,
                new Vector2(width * 1.3f, width), new Color(190, 218, 229) * .48f, Main.rand.Next(18, 28),
                velocity.ToRotation(), .87f, 1.042f, fadeIn: true, delay: i % 3);
        }
    }

    internal static void Impact(Vector2 point, Vector2 dir, bool strong = false)
    {
        if (Main.dedServ) return;
        OperatorReworkVfx.Spawn(RfxKind.Star, point, Vector2.Zero, new Vector2(12, 44), Fire, 8, Main.rand.NextFloat(-.3f, .3f), 1, 1.03f);
        OperatorReworkVfx.Spawn(RfxKind.Bloom, point, Vector2.Zero, new Vector2(strong ? 58 : 40), Core * .8f, 7);
        for (int i = 0; i < 3; i++)
            OperatorReworkVfx.Spawn(RfxKind.Shard, point, new Vector2(-dir.X * Main.rand.NextFloat(1, 3), -Main.rand.NextFloat(2.5f, 4.5f)),
                new Vector2(3, 6), Brass, Main.rand.Next(26, 36), Main.rand.NextFloat(6.28f), .98f, 1, Main.rand.NextFloat(-.35f, .35f), .28f);
        for (int i = 0; i < 4; i++)
        {
            Dust d = Dust.NewDustPerfect(point, DustID.Torch, dir.RotatedByRandom(.9f) * Main.rand.NextFloat(2, 5), 80, default, 1.1f);
            d.noGravity = true;
        }
        Steam(point, dir, strong ? 6 : 3, strong ? 1.4f : .82f);
        Lighting.AddLight(point, Fire.ToVector3() * .5f);
    }
    // S2 extra shot / S3 follow-up shots, fired from Bagpipe toward the struck enemy.
    internal static void Echo(Player owner, Vector2 target, int delay)
    {
        if (Main.dedServ) return;
        Vector2 dir = (target - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction);
        if (global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(owner.whoAmI) is { } cast)
        {
            // Overlapping follow-ups land within a few ticks. Use a short tracer
            // instead of stacking another pair of white blooms at the same contact.
            cast.Followup(target);
            return;
        }
        Vector2 tip = owner.MountedCenter + dir * 58;
        bool s3 = delay != 4;
        int shot = delay >= 12 ? 2 : 1;
        Thrust(tip, dir, s3 ? 3 : 2, shot);
        Impact(target, dir);
        SoundEngine.PlaySound(SoundID.Item40 with { Volume = .35f, Pitch = .2f + shot * .08f, MaxInstances = 4 }, tip);
        if (shot == 2)
            Steam(tip, dir, 5, 1.7f);
    }
    internal static void SkillStart(Player player, int skillIndex)
    {
        if (Main.dedServ) return;
        Vector2 c = player.MountedCenter;
        if (skillIndex == 2)
        {
            // Burst Fire charge-up: an orange halo.
            OperatorReworkVfx.Spawn(RfxKind.Ring, c, Vector2.Zero, new Vector2(52), new Color(255, 150, 60), 14, 0, 1, 1.1f);
            OperatorReworkVfx.Spawn(RfxKind.Ring, c, Vector2.Zero, new Vector2(34), Fire, 10, 0, 1, 1.12f, delay: 3);
            OperatorReworkVfx.Spawn(RfxKind.Bloom, c, Vector2.Zero, new Vector2(110), new Color(255, 140, 60) * .55f, 12);
        }
        else if (skillIndex == 0)
            for (int i = 0; i < 12; i++) FlameTongue(player, 1.4f);
    }
    // Orange-red flame tongues licking upward around her body while S1 is active.
    internal static void FlameTongue(Player player, float strength = 1)
    {
        Vector2 at = player.Bottom + new Vector2(Main.rand.NextFloat(-12, 12), -Main.rand.NextFloat(2, 40));
        float a = -MathHelper.PiOver2 + Main.rand.NextFloat(-.35f, .35f);
        OperatorReworkVfx.Spawn(RfxKind.Tear, at, a.ToRotationVector2() * Main.rand.NextFloat(1.2f, 2.6f) * strength,
            new Vector2(Main.rand.NextFloat(6, 10), Main.rand.NextFloat(16, 26)) * strength,
            Color.Lerp(Flame, Fire, Main.rand.NextFloat(.4f)) * .85f, Main.rand.Next(14, 22), a, .96f, .97f, fadeIn: true);
    }
    internal static void Tick(Player player)
    {
        if (Main.dedServ) return;
        WeaponPlayer skills = player.GetModPlayer<WeaponPlayer>();
        if (skills.SkillActive && skills.Skill == 0)
        {
            if (Main.rand.NextBool(2)) FlameTongue(player);
            if (Main.rand.NextBool(5))
            {
                Dust d = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Torch, 0, -1.5f, 80, default, 1.2f);
                d.noGravity = true;
            }
            Lighting.AddLight(player.Center, Flame.ToVector3() * .35f);
        }
    }
}

// Damage carrier that replaces the vanilla grenade explosion for Bagpipe only (same damage budget, small radius).
public sealed class BagpipeGunBurst : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 80; Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.penetrate = -1; Projectile.timeLeft = 3;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        // The owner's contact already drew the burst at the actual strike point.
        if (Main.dedServ || Projectile.owner == Main.myPlayer || Projectile.localAI[0]++ != 0f) return;
        BagpipeVfx.Impact(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), Projectile.ai[0] > 0f);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}
