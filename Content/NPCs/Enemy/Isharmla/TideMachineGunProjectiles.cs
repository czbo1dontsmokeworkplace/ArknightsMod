using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class TidePressureRound : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 18;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = 8; Projectile.height = 8;
        Projectile.friendly = Projectile.tileCollide = Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.extraUpdates = 1;
        Projectile.timeLeft = 72;
    }

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, .06f, .18f, .32f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        TideSeaSearingArt.Round(Projectile);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < (Projectile.numHits > 0 ? 18 : 10); i++)
        {
            Dust mote = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(5, 5),
                DustID.GemSapphire, Main.rand.NextVector2Circular(4, 4), 100, TideSeaSearingArt.Crest, Main.rand.NextFloat(.65f, 1.1f));
            mote.noGravity = true;
        }
        SoundEngine.PlaySound(SoundID.Item10 with { Volume = .18f, Pitch = -.15f }, Projectile.Center);
    }
}

public sealed class TideBileDroplet : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12; Projectile.timeLeft = 43;
        Projectile.friendly = Projectile.tileCollide = Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void AI()
    {
        Projectile.velocity.X *= .991f;
        Projectile.velocity.Y += .24f;
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, .04f, .17f, .28f);
        Vector2 back = -Projectile.velocity * Main.rand.NextFloat(.008f, .025f);
        TideSeaSearingParticles.Spark(Projectile.Center, back, .035f, TideSeaSearingArt.Ocean * .85f);
        TideSeaSearingParticles.Spark(Projectile.Center - Projectile.velocity * .28f, back, .022f, TideSeaSearingArt.Foam * .70f);
        if (Main.rand.NextBool(16))
            TideSeaSearingParticles.Water(Projectile.Bottom + Main.rand.NextVector2Circular(4f, 2f),
                new Vector2(Main.rand.NextFloat(-.8f, .8f), Main.rand.NextFloat(1.2f, 3f)), Main.rand.Next(24, 40),
                Main.rand.NextFloat(.28f, .48f), Color.Lerp(TideSeaSearingArt.Ocean, TideSeaSearingArt.Crest, Main.rand.NextFloat(.15f, .65f)));
    }

    public override bool PreDraw(ref Color lightColor) => false;

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ) TideSeaSearingArt.Splash(Projectile.Center, Projectile.velocity);
    }
}

public sealed class TideNukeWarhead : ModProjectile
{
    internal const int LeadIn = 20;
    internal const int FallTicks = 25;
    internal const int ImpactAge = LeadIn + FallTicks;
    internal const float StartHeight = 620f;
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 36; Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged; Projectile.penetrate = -1;
        Projectile.timeLeft = ImpactAge + 1; Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    internal static float Descent(int age)
    {
        float u = MathHelper.Clamp((age - LeadIn) / (float)FallTicks, 0f, 1f);
        return u * (.35f + .65f * u);
    }

    private int Age => ImpactAge + 1 - Projectile.timeLeft;
    private Vector2 Body => Projectile.Center - Vector2.UnitY * (StartHeight * (1f - Descent(Age)));

    public override void AI()
    {
        if (Main.dedServ) return;
        if (Age < LeadIn)
        {
            if (Age % 9 == 0)
                TideSeaSearingParticles.Wave(Projectile.Center, .10f, .42f + .35f * Age / LeadIn, 20, TideSeaSearingArt.Crest);
            return;
        }
        Vector2 body = Body;
        Lighting.AddLight(body, .20f, .47f, .75f);
        for (int i = 0; i < 2; i++)
        {
            Dust dust = Dust.NewDustPerfect(body - Vector2.UnitY * Main.rand.NextFloat(12f, 34f) + Main.rand.NextVector2Circular(6, 6),
                Main.rand.NextBool(3) ? DustID.IceTorch : DustID.GemSapphire,
                -Vector2.UnitY * Main.rand.NextFloat(1.2f, 4.6f) + Main.rand.NextVector2Circular(.8f, .8f),
                100, Color.Lerp(TideSeaSearingArt.Ocean, TideSeaSearingArt.Crest, Main.rand.NextFloat()), Main.rand.NextFloat(.7f, 1.2f));
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Age < LeadIn) TideSeaSearingArt.Marker(Projectile.Center, Age / (float)LeadIn, Main.GlobalTimeWrappedHourly);
        else TideSeaSearingArt.Warhead(Projectile, Age, Descent(Age), StartHeight);
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        // Single spawn path, exclusively the firing client / single player. No tile callback or server duplicate.
        if (Projectile.owner != Main.myPlayer) return;
        int index = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<TideNukeSurge>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
        if (Main.projectile.IndexInRange(index))
            Main.projectile[index].CritChance = Projectile.CritChance;
    }
}

public sealed class TideNukeSurge : ModProjectile
{
    internal const int Lifetime = 103;
    internal const int DamageTicks = 22;
    internal const float MaxRadius = 560f;
    public override string Texture => "ArknightsMod/Assets/null";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = (int)MaxRadius * 2;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.netImportant = Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
    }

    public override bool ShouldUpdatePosition() => false;
    private int Age => Lifetime - Projectile.timeLeft;
    public override bool? CanDamage() => Age <= DamageTicks ? null : false;
    internal static float Radius(int age) => MathHelper.Lerp(58f, MaxRadius, MathHelper.SmoothStep(0f, 1f, age / (float)DamageTicks));

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 c = Projectile.Center;
        Vector2 nearest = new(Math.Clamp(c.X, targetHitbox.Left, targetHitbox.Right),
                              Math.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));
        float r = Radius(Age);
        return Vector2.DistanceSquared(c, nearest) <= r * r;
    }

    public override void AI()
    {
        if (Main.dedServ) return;
        int age = Age;
        Vector2 center = Projectile.Center;
        float workingAge = TideSeaSearingArt.BlastLayers(age, Lifetime).W;
        Lighting.AddLight(center, Color.Lerp(TideSeaSearingArt.Crest, TideSeaSearingArt.Ocean,
            MathHelper.Clamp(workingAge / 80f, 0f, 1f)).ToVector3() * 1.4f);
        if (age == 0)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .90f, Pitch = -.57f }, center);
            SoundEngine.PlaySound(SoundID.Item62 with { Volume = .76f, Pitch = -.32f }, center);
            float proximity = MathHelper.Clamp(1f - Vector2.Distance(Main.LocalPlayer.Center, center) / 1500f, 0f, 1f);
            if (proximity > 0f) IsharmlaVisuals.Shake(9f * proximity);
            TideSeaSearingParticles.Wave(center, .5f, 5.7f, 44, TideSeaSearingArt.Foam * .65f);
            for (int i = 0; i < 82; i++)
            {
                Vector2 radial = Main.rand.NextVector2Unit();
                Vector2 at = center + radial * Main.rand.NextFloat(18f, 90f);
                Dust dust = Dust.NewDustPerfect(at, Main.rand.NextBool(3) ? DustID.Smoke : DustID.GemSapphire,
                    radial * Main.rand.NextFloat(4f, 18f), 135,
                    Color.Lerp(TideSeaSearingArt.Ocean, TideSeaSearingArt.Foam, Main.rand.NextFloat()), Main.rand.NextFloat(.85f, 1.8f));
                dust.noGravity = true;
            }
        }
        if (age % 7 == 0)
        {
            float radius = workingAge < 45f ? 560f : 670f;
            for (int i = 0; i < (workingAge < 45f ? 18 : 11); i++)
            {
                Vector2 offset = Main.rand.NextVector2CircularEdge(radius, radius * Main.rand.NextFloat(.45f, 1f));
                Vector2 rate = workingAge < 50f ? offset.SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(2.2f, 7.5f)
                    : -Vector2.UnitY.RotatedByRandom(.65f) * Main.rand.NextFloat(.8f, 3.6f);
                Dust dust = Dust.NewDustPerfect(center + offset * Main.rand.NextFloat(.12f, .9f),
                    Main.rand.NextBool(3) ? DustID.Smoke : DustID.GemSapphire, rate, 140,
                    Color.Lerp(TideSeaSearingArt.Ocean, TideSeaSearingArt.Crest, Main.rand.NextFloat()), Main.rand.NextFloat(.8f, 1.8f));
                dust.noGravity = true;
            }
        }
        // RR drizzles fallout during collapse. These are purely visual texture particles, not attack projectiles.
        if (workingAge > 45f && age < Lifetime - 12 && age % 10 == 0)
            for (int i = 0; i < 5; i++)
            {
                Vector2 at = center + new Vector2(Main.rand.NextFloat(-530f, 530f), Main.rand.NextFloat(-465f, -335f));
                TideSeaSearingParticles.Water(at, new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), Main.rand.NextFloat(10f, 15f)),
                    Main.rand.Next(27, 38), Main.rand.NextFloat(.38f, .62f), i < 3 ? TideSeaSearingArt.Crest : TideSeaSearingArt.Ocean);
            }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        TideSeaSearingArt.Blast(Projectile.Center, Age, Lifetime, MaxRadius, Main.GlobalTimeWrappedHourly);
        return false;
    }
}

