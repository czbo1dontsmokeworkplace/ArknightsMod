using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Downpour/Sandstream motif: a single fast particle head with many short-lived
// droplets, a narrow mist wake, and a small diffusing burst on contact.
public sealed class IsharmlaWaterSlug : ModProjectile
{
    public const int WarningTicks = 32;
    private const int FlightTicks = 54;
    private const float TravelPerTick = 36f;
    private const float CollisionWidth = 13f;
    private static readonly Color Water = new(107, 204, 255);
    private static readonly Color Pearl = new(244, 253, 255);

    public override string Texture => "ArknightsMod/Assets/null";
    private int Age => (int)Projectile.ai[2];
    private int FlightAge => Age - WarningTicks;
    private Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX);
    private Isharmla Boss
    {
        get
        {
            int index = (int)Projectile.ai[0];
            return (uint)index < Main.maxNPCs && Main.npc[index] is { active: true, ModNPC: Isharmla boss }
                && boss.Encounter == (int)Projectile.ai[1] && boss.Transition == 0
                && boss.Stage != TideStage.Finale && boss.MissingPlayers == 0 ? boss : null;
        }
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1920;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 54;
        Projectile.hostile = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = 1;
        Projectile.timeLeft = WarningTicks + FlightTicks;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(IsharmlaDragon dragon, Vector2 origin, Vector2 aim, int damage)
    {
        if (!dragon.Authority || dragon.Boss is not Isharmla boss) return;
        Vector2 direction = (aim - origin).SafeNormalize(dragon.Direction.SafeNormalize(Vector2.UnitX));
        Projectile.NewProjectile(dragon.NPC.GetSource_FromAI(), origin, direction * TravelPerTick,
            ModContent.ProjectileType<IsharmlaWaterSlug>(), damage, 0f, Main.myPlayer, boss.NPC.whoAmI, boss.Encounter);
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }

        Projectile.ai[2]++;
        if (FlightAge > 0)
        {
            Projectile.Center += Projectile.velocity;
        }

        if (Main.dedServ) return;
        if (FlightAge == 1)
        {
            SoundEngine.PlaySound(SoundID.Item13 with { Volume = .75f, Pitch = -.13f }, Projectile.Center);
            IsharmlaWaterDebris.Splash(Projectile.Center - Projectile.velocity, false, .61f);
        }
        if (FlightAge <= 0) return;

        Lighting.AddLight(Projectile.Center, new Vector3(.24f, .62f, .91f));
        // Sample three points across the actual step to avoid visual holes at full speed.
        for (int i = 0; i < 3; i++)
        {
            Vector2 at = Projectile.Center - Projectile.velocity * (i / 3f);
            IsharmlaWaterDebris.NativeTrail(at, Projectile.velocity, i == 0 && FlightAge % 2 == 0, false, .73f, .93f);
            Vector2 offset = Main.rand.NextVector2Circular(4f, 4f);
            Dust sparkle = Dust.NewDustPerfect(at + offset, DustID.RainbowTorch,
                Projectile.velocity * Main.rand.NextFloat(.022f, .078f) + offset * .29f, 0,
                i == 0 ? Pearl : Water, Main.rand.NextFloat(.36f, .66f));
            sparkle.noGravity = true;
        }
    }

    public override bool? CanDamage() => Boss != null && FlightAge > 0 && FlightAge < FlightTicks ? null : false;

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        Vector2 target = new(targetHitbox.X, targetHitbox.Y), size = new(targetHitbox.Width, targetHitbox.Height);
        Vector2 previous = Projectile.Center - Projectile.velocity;
        float along = 0f;
        return Collision.CheckAABBvLineCollision(target, size, previous, Projectile.Center, CollisionWidth, ref along);
    }

    public override void OnKill(int timeLeft)
    {
        // An expired or encounter-cleaned projectile has no impact; a live one has
        // consumed its single hit. The blast is cosmetic, so it cannot hit twice.
        if (Main.dedServ || Boss == null || FlightAge <= 0 || FlightAge >= FlightTicks) return;
        Vector2 center = Projectile.Center;
        IsharmlaWaterDebris.Burst(center, 24);
        SoundEngine.PlaySound(SoundID.Item21 with { Volume = .39f, Pitch = .3f }, center);
        for (int i = 0; i < 12; i++)
        {
            Vector2 direction = (MathHelper.TwoPi * i / 12f + Main.rand.NextFloat(-.18f, .18f)).ToRotationVector2();
            Dust spray = Dust.NewDustPerfect(center + direction * 3f, DustID.RainbowTorch,
                direction * Main.rand.NextFloat(2.5f, 5.4f), 0, i % 3 == 0 ? Pearl : Water, Main.rand.NextFloat(.38f, .70f));
            spray.noGravity = i % 3 != 1;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Boss == null) return false;
        Vector2 point = Projectile.Center;
        if (FlightAge <= 0)
        {
            float power = IsharmlaRules.Smooth(Age / (float)WarningTicks);
            IsharmlaPresentation.DrawChargeLane(point, point + Axis * (TravelPerTick * (FlightTicks - 1)), Water, power, 13f, .77f);
            for (int i = 0; i < 8; i++)
            {
                float progress = (Age + i * 3) % 23 / 23f;
                float angle = i * 2.399963f + progress * 1.2f;
                Vector2 mote = point + angle.ToRotationVector2() * ((1f - progress) * (48 + power * 20));
                float brightness = power * MathF.Sin(progress * MathHelper.Pi);
                IsharmlaVisuals.Orb(mote, new Vector2(2.5f + progress * 3), Water * brightness);
            }
            IsharmlaVisuals.Orb(point, new Vector2(6f + power * 11f), Pearl * (.25f + .68f * power));
        }
        else
        {
            Vector2 side = Axis.RotatedBy(MathHelper.PiOver2);
            for (int i = 13; i >= 0; i--)
            {
                float trail = i / 13f;
                float extent = MathF.Min(112f, FlightAge * TravelPerTick);
                float drift = MathF.Sin(FlightAge * .75f + i * 5.1f) * trail * 10f;
                Vector2 at = point - Axis * (extent * trail) + side * drift;
                float opacity = (1f - trail) * (.95f - .22f * (i % 3));
                IsharmlaVisuals.Orb(at, new Vector2(3f + (1f - trail) * 7.3f), Water * (opacity * .62f));
                IsharmlaVisuals.Orb(at, new Vector2(2.0f + (1f - trail) * 2.7f), Pearl * opacity);
            }
        }
        return false;
    }
}

