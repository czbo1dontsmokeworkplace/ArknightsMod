using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaUnholyWave : ModProjectile
{
    public const int ChargeTicks = 54;
    private const int FlightTicks = 65;
    // RR Unholy Essence starts at 24 px per subupdate, does two updates per tick, and
    // multiplies by 1.03 before each move. Preserve 40% of its starting real tick
    // travel, without inheriting its steep acceleration during a hostile attack.
    private const float Speed = .4f * 24f * (1.03f + 1.03f * 1.03f);
    private const float HalfSpan = 96f;
    private static readonly Color Crest = new(130, 222, 255);
    private static readonly Color WhiteGold = new(255, 244, 198);

    public override string Texture => "ArknightsMod/Content/NPCs/Enemy/Isharmla/Assets/UnholyTideFront";

    private int Age => (int)Projectile.ai[2];
    private int FlightAge => Age - ChargeTicks;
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

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 224;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = ChargeTicks + FlightTicks;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(Isharmla boss, Vector2 origin, Vector2 aim, int damage)
    {
        if (!boss.Authority) return;
        Vector2 direction = (aim - origin).SafeNormalize(Vector2.UnitX * boss.NPC.direction);
        Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), origin, direction, ModContent.ProjectileType<IsharmlaUnholyWave>(),
            damage, 0f, Main.myPlayer, boss.NPC.whoAmI, boss.Encounter);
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
            Projectile.Center += Axis * Speed;
        if (Main.dedServ) return;

        Lighting.AddLight(Projectile.Center, new Vector3(.22f, .57f, .80f) * (Age < ChargeTicks ? Age / (float)ChargeTicks : .8f));
        if (FlightAge > 0 && FlightAge % 2 == 0)
        {
            float side = Main.rand.NextFloat(-.95f, .95f);
            Vector2 crest = CrestPoint(side);
            Dust mote = Dust.NewDustPerfect(crest, DustID.Electric,
                -Axis * Main.rand.NextFloat(2f, 5f) + Axis.RotatedBy(MathHelper.PiOver2) * side * 1.7f,
                0, side > 0f ? Crest : WhiteGold, .55f);
            mote.noGravity = true;
            mote.fadeIn = .7f;
        }
    }

    public override bool? CanDamage() => FlightAge > 0 && FlightAge <= FlightTicks - 8 && Boss != null ? null : false;

    private Vector2 CrestPoint(float side) => Projectile.Center
        + Axis * (33f - 52f * MathF.Pow(Math.Abs(side), 1.6f))
        + Axis.RotatedBy(MathHelper.PiOver2) * HalfSpan * side;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        Vector2 target = new(targetHitbox.X, targetHitbox.Y), size = new(targetHitbox.Width, targetHitbox.Height);
        Vector2 previousStep = Axis * Speed;
        for (int i = 0; i <= 12; i++)
        {
            float side = -.9f + 1.8f * i / 12f;
            Vector2 point = CrestPoint(side);
            float distance = 0;
            // Sweep each sample through its previous position; no tunneling or hits in the faint wake.
            if (Collision.CheckAABBvLineCollision(target, size, point - previousStep, point, 15f, ref distance))
                return true;
        }
        return false;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Boss == null) return false;
        Vector2 center = Projectile.Center;
        if (Age < ChargeTicks)
        {
            float charge = IsharmlaRules.Smooth(Age / (float)ChargeTicks);
            float flash = .7f + .3f * MathF.Sin(Age * .26f);
            IsharmlaPresentation.DrawChargeLane(center, center + Axis * (Speed * (FlightTicks - 8) + 33f), Crest,
                charge, HalfSpan, .8f);
            IsharmlaVisuals.DrawField(center, new Vector2(104 + 36 * charge), -Age * .028f, Crest * (.45f * charge),
                "Halo", 1f, lightOnly: true);
            IsharmlaVisuals.Orb(center, new Vector2(14 + charge * 24), WhiteGold * (charge * flash));
            for (int i = 0; i < 8; i++)
            {
                float t = ((Age + i * 6) % 30) / 30f;
                float angle = i * 2.399963f + .5f * t;
                float radius = (108f - 22f * charge) * (1f - t) + 6f;
                Vector2 mote = center + angle.ToRotationVector2() * radius;
                float glow = charge * MathF.Sin(t * MathHelper.Pi);
                IsharmlaVisuals.Orb(mote, new Vector2(4f + 3f * t), Crest * (.7f * glow));
                IsharmlaVisuals.Orb(mote, new Vector2(2.2f), WhiteGold * (.86f * glow));
            }
            return false;
        }

        float fade = FlightAge <= FlightTicks - 8 ? 1f : (FlightTicks - FlightAge) / 8f;
        fade = MathHelper.Clamp(fade, 0f, 1f);
        float launch = 1f - IsharmlaRules.Smooth(FlightAge / 8f);
        IsharmlaVisuals.DrawField(center - Axis * 28, new Vector2(100f, 182f), Axis.ToRotation(),
            Crest * ((.36f + .35f * launch) * fade), "PressureMuzzle", 1f, lightOnly: true);
        Texture2D front = TextureAssets.Projectile[Type].Value;
        Main.spriteBatch.Draw(front, center - Main.screenPosition, null, Color.White * fade, Axis.ToRotation(),
            front.Size() * .5f, 1f, SpriteEffects.None, 0f);
        return false;
    }
}

