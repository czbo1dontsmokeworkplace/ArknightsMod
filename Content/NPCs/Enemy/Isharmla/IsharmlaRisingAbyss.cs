using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

/// <summary>Original rising deep-current barrage. Its lane and collision sample the same sine path.</summary>
public sealed class IsharmlaRisingAbyss : ModProjectile
{
    private const int Lanes = 11, Windup = 32, SwimTime = 110;
    private const float Interval = 126f, HitWidth = 21f;
    private static readonly Color Deep = new(27, 53, 113), Blue = new(76, 171, 255), Cyan = new(129, 221, 252);
    private static readonly Color Pearl = new(221, 249, 255);
    private Vector2 basePoint;
    private int age;
    private int Lane => (int)Projectile.ai[2] % Lanes - Lanes / 2;
    private int Row => (int)Projectile.ai[2] / Lanes % 4;
    private bool Last => (int)Projectile.ai[2] >= Lanes * 4;
    private int Reveal => Row * 17 + Math.Abs(Lane + Row % 2) % 3 * 4;
    private int Swim => age - Reveal - Windup;
    private float Rise => 670f + 76f * Row + Math.Abs(Lane) % 3 * 23f;
    private Isharmla Boss
    {
        get
        {
            int i = (int)Projectile.ai[0];
            return i >= 0 && i < Main.maxNPCs &&
                Main.npc[i] is { active: true, ModNPC: Isharmla b } && b.Encounter == (int)Projectile.ai[1]
                && !b.Cleaning && b.Transition == 0 ? b : null;
        }
    }

    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 26;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 210;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(Isharmla boss, Vector2 target, int damage, bool final = false)
    {
        if (!boss.Authority || boss.Cleaning || !float.IsFinite(target.X + target.Y)) return;
        int gap = Math.Abs((boss.Encounter + boss.Serial) % 5) - 2;
        int rows = final ? 4 : 3;
        for (int row = 0; row < rows; row++)
        {
            // Two adjacent lanes are omitted in every wave; one is shared across all waves.
            int slash = row % 2 == 0 ? -1 : 1;
            for (int lane = -Lanes / 2; lane <= Lanes / 2; lane++)
            {
                if (lane == gap || lane == gap + slash) continue;
                float x = target.X + lane * Interval + (row % 2 == 0 ? -13f : 13f);
                int packed = lane + Lanes / 2 + row * Lanes + (final ? 4 * Lanes : 0);
                Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), new Vector2(x, target.Y),
                    Vector2.Zero, ModContent.ProjectileType<IsharmlaRisingAbyss>(), Math.Max(1, damage), 0f,
                    Main.myPlayer, boss.NPC.whoAmI, boss.Encounter, packed);
            }
        }
    }

    public override void OnSpawn(IEntitySource source) => basePoint = Projectile.Center;
    public override bool ShouldUpdatePosition() => false;
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(basePoint.X);
        writer.Write(basePoint.Y);
        writer.Write((byte)age);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        basePoint = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        age = reader.ReadByte();
    }

    private float Lift(float t)
    {
        const float accelerate = 26f;
        float start = 12f, speed = Last ? 27.2f : 25.4f;
        float riseTime = MathHelper.Clamp(t, 0f, accelerate);
        return riseTime * (start + (speed - start) * riseTime / (2f * accelerate))
            + Math.Max(0f, t - accelerate) * speed;
    }

    private Vector2 Current(float time)
    {
        float up = Lift(time);
        float phase = up * .0105f + Row * 1.37f + Lane * .24f;
        // Restrict the lateral envelope so that an absent lane remains a genuine dodge gap.
        float x = MathF.Sin(phase) * (Last ? 44f : 38f) + MathF.Sin(phase * 2.03f + Row) * 6f;
        return basePoint + new Vector2(x, Rise - up);
    }

    private float Crossing
    {
        get
        {
            float topSpeed = Last ? 27.2f : 25.4f;
            return 26f + (Rise - 13f * (12f + topSpeed)) / topSpeed;
        }
    }

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        age++;
        Projectile.Center = Current(Swim);
        if (!Main.dedServ && Swim > 0 && Swim < SwimTime - 9)
        {
            Vector2 motion = Projectile.Center - Current(Swim - 1);
            if (Swim == (int)Crossing - 11 && Lane == -Lanes / 2)
                SoundEngine.PlaySound(SoundID.Item21 with { Volume = .45f, Pitch = -.24f }, basePoint);
            if ((age + Lane) % 4 == 0)
                IsharmlaWaterDebris.NativeTrail(Projectile.Center - motion.SafeNormalize(-Vector2.UnitY) * 21f,
                    motion, (age + Lane) % 12 == 0, false, .78f, .87f);
        }
        if (Swim >= SwimTime) Projectile.Kill();
    }

    public override bool? CanDamage() => Boss != null && Swim > 3 && Swim < SwimTime - 9 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Swim <= 3 || Swim >= SwimTime - 9) return false;
        float distance = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Current(Swim - 1.8f), Projectile.Center, HitWidth, ref distance);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Boss == null || age < Reveal) return false;
        float cross = Crossing;
        if (Swim < cross - 6f)
        {
            float strength = MathHelper.Clamp((age - Reveal) / 12f, 0f, 1f);
            float onset = 1f - MathHelper.Clamp((Swim - cross + 16f) / 10f, 0f, 1f);
            DrawForewash(cross, strength * onset);
        }
        if (Swim >= 0) DrawCurrent();
        return false;
    }

    private void DrawForewash(float cross, float intensity)
    {
        for (int i = 0; i < 8; i++)
        {
            float phase = (i / 8f + (age - Reveal) * .017f) % 1f;
            Vector2 p = Current(cross - 9.5f + 12f * phase);
            float energy = MathF.Sin(phase * MathHelper.Pi) * intensity;
            IsharmlaVisuals.Orb(p, new Vector2(9, 17), Deep * (.82f * energy));
            IsharmlaVisuals.Orb(p, new Vector2(5, 11), Cyan * (.76f * energy));
            IsharmlaVisuals.Orb(p, new Vector2(2.2f, 5), Pearl * (.86f * energy));
        }
    }

    private void DrawCurrent()
    {
        float fade = MathHelper.Clamp(Swim / 5f, 0f, 1f) * MathHelper.Clamp((SwimTime - Swim) / 12f, 0f, 1f);
        Texture2D glow = IsharmlaVisuals.Glow;
        SpriteBatch batch = Main.spriteBatch;
        Vector2 center = Projectile.Center;
        Color tint = Row % 2 == 0 ? Cyan : Blue;
        // Only the luminous, pressure-packed head is damaging. The long porous wake is cosmetic.
        for (int i = 11; i >= 0; i--)
        {
            float t = Swim - i * .39f;
            if (t < 0) continue;
            float frac = i / 11f, shine = fade * (1f - frac) * (1f - frac * .39f);
            Vector2 point = Current(t);
            Vector2 tangent = (Current(t + .5f) - Current(t - .5f)).SafeNormalize(-Vector2.UnitY);
            float angle = tangent.ToRotation();
            Vector2 uvCenter = new Vector2(32f);
            Vector2 screen = point - Main.screenPosition;
            float width = 10f + 5f * MathF.Sin(frac * MathHelper.Pi);
            batch.Draw(glow, screen, null, Deep * (.9f * shine), angle, uvCenter,
                new Vector2(17f, width) / 25f, SpriteEffects.None, 0f);
            batch.Draw(glow, screen, null, tint * (.84f * shine), angle, uvCenter,
                new Vector2(12f, width * .74f) / 25f, SpriteEffects.None, 0f);
            if (i < 7)
                batch.Draw(glow, screen, null, Pearl * (.87f * shine), angle, uvCenter,
                    new Vector2(9f, width * .34f) / 25f, SpriteEffects.None, 0f);
        }

        for (int i = 0; i < 5; i++)
        {
            float t = Swim - (i + 1f) * .75f;
            if (t <= 0) continue;
            Vector2 point = Current(t);
            float width = MathF.Sin((Swim + i * 2.4f) * .43f) * (8f + i * 3f);
            IsharmlaVisuals.Orb(point + new Vector2(width, 0f), new Vector2(3.7f - i * .4f),
                Cyan * (fade * (.48f - i * .071f)));
        }
        IsharmlaVisuals.Orb(center, new Vector2(15f, 19f), tint * (.72f * fade));
        IsharmlaVisuals.Orb(center - new Vector2(0, 3), new Vector2(5f, 8f), Pearl * fade);
    }
}
