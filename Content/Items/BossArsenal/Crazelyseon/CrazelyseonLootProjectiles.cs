using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

internal static class CrazelyseonLootFx
{
    internal static readonly Color Ink = new(25, 15, 42), DeepViolet = new(82, 49, 124), Lilac = new(192, 151, 249);

    internal static NPC Target(Vector2 position, float range, Player owner = null, bool lineOfSight = true)
    {
        bool Valid(NPC target) => target.CanBeChasedBy() &&
            Vector2.DistanceSquared(position, target.Center) <= range * range &&
            (!lineOfSight || Collision.CanHitLine(position, 1, 1, target.Center, 1, 1));
        if (owner != null && owner.HasMinionAttackTargetNPC)
        {
            NPC preferred = Main.npc[owner.MinionAttackTargetNPC];
            if (Valid(preferred)) return preferred;
        }
        NPC best = null;
        float dist = range * range;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC next = Main.npc[i];
            if (!next.active || Vector2.DistanceSquared(position, next.Center) >= dist || !Valid(next)) continue;
            dist = Vector2.DistanceSquared(position, next.Center);
            best = next;
        }
        return best;
    }

    internal static void Line(Vector2 a, Vector2 b, Color tint, float width)
    {
        if (width <= 0f || tint.A == 0) return;
        Vector2 diff = b - a;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Main.spriteBatch.Draw(pixel, a - Main.screenPosition, new Rectangle(0, 0, 1, 1), tint,
            diff.ToRotation(), new Vector2(0f, .5f), new Vector2(diff.Length() + .4f, width), SpriteEffects.None, 0f);
    }

    internal static void OldTrail(Projectile p, float width)
    {
        Vector2 previous = p.Center;
        for (int i = 0; i < p.oldPos.Length; i++)
        {
            if (p.oldPos[i] == Vector2.Zero) break;
            Vector2 next = p.oldPos[i] + p.Size * .5f;
            float fade = 1f - i / (float)p.oldPos.Length;
            if ((previous - next).LengthSquared() < 2500f)
                Line(previous, next, DeepViolet * (.75f * fade), width * fade);
            previous = next;
        }
    }


}

public abstract class CrazelyseonLootOrb : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override bool ShouldUpdatePosition() => false;
    protected void Defaults(int size, int lifespan, DamageClass kind)
    {
        Projectile.width = Projectile.height = size;
        Projectile.DamageType = kind;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = lifespan;
    }
    protected void FireShard(Vector2 direction, float damageScale, bool summon)
    {
        if (Main.myPlayer != Projectile.owner) return;
        int type = summon ? ModContent.ProjectileType<CrazelyseonSummonShard>() : ModContent.ProjectileType<CrazelyseonSpellShard>();
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, direction, type,
            Math.Max(1, (int)(Projectile.damage * damageScale)), Projectile.knockBack, Projectile.owner);
    }
}

public sealed class CrazelyseonBoundVortex : CrazelyseonLootOrb
{
    public override void SetStaticDefaults()
    {
        Main.projPet[Type] = true;
        ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        ProjectileID.Sets.MinionSacrificable[Type] = true;
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }
    public override void SetDefaults()
    {
        Defaults(40, 2, DamageClass.Summon);
        Projectile.minion = true;
        Projectile.minionSlots = 1;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead)
        {
            Projectile.Kill(); return;
        }
        if (owner.HasBuff(ModContent.BuffType<CrazelyseonVortexBlessing>())) Projectile.timeLeft = 2;
        int serial = Projectile.minionPos;
        float age = ++Projectile.localAI[0];
        float theta = age * .048f + serial * 2.39996f;
        Projectile.Center = owner.MountedCenter + theta.ToRotationVector2() * new Vector2(31f, 24f) + new Vector2(0f, -10f);
        // Stagger two fans so multiple minions do not fire on the same frame.
        int phase = ((int)age + serial * 7) % 32;
        if (Main.myPlayer != Projectile.owner || (phase != 0 && phase != 9)) return;
        NPC target = CrazelyseonLootFx.Target(Projectile.Center, 620f, owner);
        if (target == null) return;
        Vector2 axis = (target.Center - Projectile.Center).SafeNormalize(theta.ToRotationVector2());
        int count = phase == 0 ? 3 : 2;
        int budget = Math.Max(0, 60 - owner.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonSummonShard>()]);
        for (int i = 0; i < Math.Min(count, budget); i++)
        {
            float offset = (i - (count - 1) * .5f) * .82f;
            FireShard(axis.RotatedBy(offset) * (phase == 0 ? 7f : 9f), .43f, true);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        float t = Projectile.localAI[0];
        float tilt = -.38f + .24f * MathF.Sin(t * .045f + Projectile.identity);
        CrazelyseonGnawingRRVisualSystem.Glow(Projectile.Center, tilt, 69f, 25f, new Color(114, 62, 223));
        CrazelyseonGnawingRRVisualSystem.Disk(Projectile.Center, 53f, tilt, (int)t + Projectile.identity, .97f, false);
        for (int i = 0; i < 3; i++)
        {
            Vector2 ray = (t * .115f + i * MathHelper.TwoPi / 3).ToRotationVector2();
            Vector2 p = Projectile.Center + (ray * new Vector2(29f, 13f)).RotatedBy(tilt);
            CrazelyseonGnawingRRVisualSystem.Glow(p, tilt, 13f, 6f, new Color(216, 151, 255));
        }
        return false;
    }
}

public abstract class CrazelyseonHomingShard : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    protected abstract DamageClass Kind { get; }
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 15;
        Projectile.timeLeft = 125;
        Projectile.friendly = Projectile.tileCollide = true;
        Projectile.DamageType = Kind;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.penetrate = 1;
        Projectile.ignoreWater = true;
    }
    public override bool? CanDamage() => Projectile.timeLeft > 119 ? false : null;
    public override void AI()
    {
        if (Projectile.timeLeft > 120)
        {
            Projectile.tileCollide = false;
            return;
        }
        Projectile.tileCollide = true;
        if (++Projectile.localAI[0] % 5 == 1)
        {
            Player owner = Kind == DamageClass.Summon ? Main.player[Projectile.owner] : null;
            NPC target = CrazelyseonLootFx.Target(Projectile.Center, 560f, owner);
            Projectile.localAI[1] = target != null ? target.whoAmI + 1f : 0f;
        }
        int index = (int)Projectile.localAI[1] - 1;
        if ((uint)index < (uint)Main.maxNPCs && Main.npc[index].active)
        {
            Vector2 goal = (Main.npc[index].Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 12f;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, goal, .115f);
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        CrazelyseonLootFx.OldTrail(Projectile, 5f);
        CrazelyseonGnawingRRVisualSystem.Glow(Projectile.Center, Projectile.velocity.ToRotation(), 40f, 12f,
            Kind == DamageClass.Summon ? new Color(129, 40, 231) : new Color(107, 71, 245));
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 p = Projectile.Center;
        CrazelyseonLootFx.Line(p - dir * 7f, p + dir * 9f, CrazelyseonLootFx.DeepViolet, 7f);
        CrazelyseonLootFx.Line(p - dir * 6f, p + dir * 8f, CrazelyseonLootFx.Ink, 3.8f);
        CrazelyseonLootFx.Line(p + dir * 5f, p + dir * 10f, CrazelyseonLootFx.Lilac * .9f, 2f);
        return false;
    }
}

public sealed class CrazelyseonSpellShard : CrazelyseonHomingShard
{
    protected override DamageClass Kind => DamageClass.Magic;
}

public sealed class CrazelyseonSummonShard : CrazelyseonHomingShard
{
    protected override DamageClass Kind => DamageClass.Summon;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ProjectileID.Sets.MinionShot[Type] = true;
    }
}
