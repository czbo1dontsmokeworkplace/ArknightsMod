using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaBlueSouls : ModProjectile
{
    private const int SeedRange = 1 << 20;
    private const float FlightSpeed = 2.5f;
    private int age;
    private Vector2 lastCenter;
    private int Variant => (int)Projectile.ai[2] % SeedRange;
    public override string Texture => "ArknightsMod/Content/NPCs/Enemy/Isharmla/Assets/TidalSoulShapes";

    internal static void Emit(Isharmla boss, Vector2 origin, Vector2 heading, int damage)
    {
        if (boss is not { Authority: true, Cleaning: false, Transition: 0 }) return;
        int seed = Main.rand.Next(1, SeedRange) + (int)boss.Stage * SeedRange;
        Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), origin, heading.SafeNormalize(Vector2.UnitX),
            ModContent.ProjectileType<IsharmlaBlueSouls>(), damage, 0f, Main.myPlayer,
            boss.NPC.whoAmI, boss.Encounter, seed);
    }

    private Isharmla Boss
    {
        get
        {
            int owner = (int)Projectile.ai[0];
            if (owner < 0 || owner >= Main.maxNPCs) return null;
            return Main.npc[owner] is { active: true, ModNPC: Isharmla boss }
                && boss.Encounter == (int)Projectile.ai[1] && (int)boss.Stage == (int)Projectile.ai[2] / SeedRange
                && !boss.Cleaning && boss.Transition == 0 ? boss : null;
        }
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 250;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 10;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    public override bool ShouldUpdatePosition() => false;
    public override void SendExtraAI(BinaryWriter writer) => writer.Write(age);
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        age = reader.ReadInt32();
        lastCenter = Projectile.Center;
    }

    private float Parameter(uint channel)
    {
        uint bits = unchecked((uint)Variant + channel * 0x9e3779b9u);
        bits ^= bits >> 16;
        bits = unchecked(bits * 0x7feb352du);
        bits ^= bits >> 15;
        return (bits & 0xffffu) / 65535f;
    }

    private static float Side(float t, float amp, float frequency, float phase)
    {
        float p = t * frequency + phase;
        float rise = MathHelper.Clamp(t / 24f, 0f, 1f);
        return (MathF.Sin(p) + .26f * MathF.Sin(p * 1.91f + phase)) * amp * rise * rise;
    }

    // Movement and the short muzzle guide sample the same seeded scatter.
    private Vector2 FlightStep(int tick, Vector2 forward, Vector2 normal)
    {
        float bend = Parameter(1);
        float amp = bend < .46f ? MathHelper.Lerp(20f, 74f, bend / .46f) : 3f + bend * 9f;
        float frequency = MathHelper.Lerp(.056f, .102f, Parameter(2));
        float phase = Parameter(3) * MathHelper.TwoPi;
        float side = Side(tick, amp, frequency, phase) - Side(tick - 1, amp, frequency, phase) + MathHelper.Lerp(-2.8f, 2.8f, Parameter(4));
        float speed = MathHelper.Lerp(11.4f, 19.9f, Parameter(5)) * (1f + .13f * MathF.Sin(tick * .051f + phase));
        return (forward * speed + normal * side) * FlightSpeed;
    }

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 10;
        lastCenter = Projectile.Center;
        age++;
        // Server and clients derive the same path without querying any target.
        Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 normal = new(-forward.Y, forward.X);
        Vector2 step = FlightStep(age, forward, normal);
        Projectile.Center += step;
        Projectile.rotation = step.ToRotation();
        if (Main.netMode != NetmodeID.MultiplayerClient && PastView(forward))
        {
            Projectile.Kill();
            return;
        }
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, new Vector3(.1f, .36f, .52f) * .57f);
            if (age > 4 && age % 5 == Variant % 5)
            {
                float noise = Main.rand.NextFloat(-1f, 1f);
                TidalParticles.Emit(TideParticle.Lumen, lastCenter + normal * noise * 8f, step * .14f + normal * noise,
                    new Vector2(8, 5), new Color(85, 191, 255) * .62f, 15, Projectile.rotation);
            }
        }
    }

    // The muzzle can start off screen. Never cull an incoming shot. Include
    // the sprite, afterimage and the last swept step in the exit margin.
    private bool PastView(Vector2 forward)
    {
        Vector2 at = Projectile.Center;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Vector2 halfScreen = new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
            Vector2 delta = at - (Main.screenPosition + halfScreen);
            if (Vector2.Dot(delta, forward) <= 0) return false;
            Vector2 extent = halfScreen / Vector2.Max(Main.GameViewMatrix.Zoom, new Vector2(.1f))
                + new Vector2(160f);
            return MathF.Abs(delta.X) > extent.X || MathF.Abs(delta.Y) > extent.Y;
        }

        // A server has no camera. Allow wide views around all living players
        // and extra travel for incoming shots, without crossing an entire world.
        foreach (Player player in Main.ActivePlayers)
        {
            if (!Isharmla.IsCombatTarget(player)) continue;
            Vector2 delta = at - player.Center;
            float range = Vector2.Dot(delta, forward) <= 0 ? 6144f : 4096f;
            if (delta.LengthSquared() < range * range) return false;
        }
        return true;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
        => IsharmlaFinale.OnBreathHit(Boss, target, info);

    public override bool? CanDamage() => age >= 9 && Boss != null ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float along = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            lastCenter, Projectile.Center, MathHelper.Lerp(13f, 19f, Parameter(8)), ref along);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (age < 1 || Boss is not { } boss) return false;
        if (boss.Stage == TideStage.Finale && age < 9 && Projectile.damage > 0)
        {
            Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 normal = new(-forward.Y, forward.X);
            Vector2 from = Projectile.Center;
            for (int i = 1; i <= 3; i++)
            {
                Vector2 to = from + FlightStep(age + i, forward, normal);
                IsharmlaVisuals.DrawReadableRail(from, to, IsharmlaVisuals.ShotBlue, .78f - .12f * i, 1.8f);
                from = to;
            }
        }
        float fade = MathHelper.Clamp(age / 8f, 0f, 1f);
        Texture2D atlas = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
        Rectangle frame = new(0, Variant % 6 * 48, 80, 48);
        Vector2 pivot = new(56, 24);
        float breathe = MathF.Sin(age * .21f + Parameter(6) * MathHelper.TwoPi);
        Vector2 size = new(MathHelper.Lerp(.78f, 1.14f, Parameter(7)), MathHelper.Lerp(.67f, 1.13f, Parameter(8)) * (1f + .12f * breathe));
        Vector2 p = Projectile.Center - Main.screenPosition;
        Vector2 step = Projectile.Center - lastCenter;
        Color rim = Color.Lerp(new Color(40, 135, 255, 0), new Color(39, 224, 255, 0), Parameter(9));
        SpriteEffects flip = (Variant & 1) == 0 ? SpriteEffects.None : SpriteEffects.FlipVertically;
        Main.EntitySpriteDraw(atlas, p - step * .72f, frame, rim * (.24f * fade), Projectile.rotation, pivot, size * 1.17f, flip);
        Main.EntitySpriteDraw(atlas, p, frame, new Color(5, 29, 77, 183) * (.88f * fade), Projectile.rotation, pivot, size * 1.12f, flip);
        Main.EntitySpriteDraw(atlas, p, frame, rim * (.69f * fade), Projectile.rotation, pivot, size, flip);
        Main.EntitySpriteDraw(atlas, p, frame, new Color(174, 238, 255, 0) * (.81f * fade), Projectile.rotation, pivot,
            new Vector2(size.X * .78f, size.Y * .67f), flip);
        return false;
    }
}
