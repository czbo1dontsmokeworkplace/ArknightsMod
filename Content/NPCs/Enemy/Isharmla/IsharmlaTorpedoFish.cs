using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Skyfin Bombers-inspired swim and impact; no gas, irradiation, or terrain modification.
public sealed class IsharmlaTorpedoFish : ModProjectile
{
    private const int Warning = 28, Arming = 8, HitTicks = 5, FadeTicks = 23;
    private const float BlastRadius = 74f, HullRadius = 13f;
    private static readonly Color Ink = new(18, 50, 97);
    private static readonly Color Surf = new(105, 204, 255);
    private static readonly Color Foam = new(223, 248, 255);
    private Vector2 origin;
    private int age, travel;
    private int Impact => Warning + travel;
    private int Detonate => Impact + Arming;
    private Vector2 Destination => origin + Projectile.velocity;
    internal float RetirementOpacity => age < Detonate ? MathHelper.Clamp(age / 12f, 0f, 1f) :
        (1f - MathHelper.Clamp((age - Detonate) / (float)FadeTicks, 0f, 1f)) *
        (1f - MathHelper.Clamp((age - Detonate) / (float)FadeTicks, 0f, 1f));
    private Isharmla Boss
    {
        get
        {
            int id = (int)Projectile.ai[0];
            return id >= 0 && id < Main.maxNPCs &&
                Main.npc[id] is { active: true, ModNPC: Isharmla boss } &&
                boss.Encounter == (int)Projectile.ai[1] && !boss.Cleaning &&
                boss.Transition == 0 && boss.Stage != TideStage.Finale ? boss : null;
        }
    }

    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1450;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 28;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 160;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(Isharmla boss, Vector2 origin, Vector2 target, int damage)
    {
        Vector2 offset = target - origin;
        if (!boss.Authority || boss.Cleaning || !float.IsFinite(offset.X + offset.Y)) return;
        Vector2 course = offset.SafeNormalize(Vector2.UnitY) * Math.Clamp(offset.Length(), 235f, 1120f);
        Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), origin, course,
            ModContent.ProjectileType<IsharmlaTorpedoFish>(), Math.Max(1, damage), 0f, Main.myPlayer,
            boss.NPC.whoAmI, boss.Encounter);
    }

    public override void OnSpawn(IEntitySource source)
    {
        origin = Projectile.Center;
        travel = Math.Clamp((int)Math.Ceiling(Projectile.velocity.Length() / 28f), 10, 40);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(origin.X);
        writer.Write(origin.Y);
        writer.Write((byte)travel);
        writer.Write((byte)age);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        origin = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        travel = reader.ReadByte();
        age = reader.ReadByte();
    }

    public override bool ShouldUpdatePosition() => false;

    private Vector2 Path(float progress)
    {
        float t = MathHelper.Clamp(progress, 0f, 1f);
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitY);
        Vector2 normal = new(-axis.Y, axis.X);
        if (normal.Y > 0f) normal = -normal;
        // A stable bow with no steering after the lane has been marked.
        return origin + Projectile.velocity * t + normal * Math.Min(86f, Projectile.velocity.Length() * .12f)
            * (4f * t * (1f - t));
    }

    private Vector2 AtAge(int clock)
    {
        float t = MathHelper.Clamp((clock - Warning) / (float)Math.Max(1, travel), 0f, 1f);
        return Path(t * (.58f + .42f * t));
    }

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        age++;
        Projectile.Center = AtAge(age);
        if (!Main.dedServ)
        {
            if (age == Warning)
                SoundEngine.PlaySound(SoundID.Item21 with { Volume = .56f, Pitch = .28f }, origin);
            if (age >= Warning && age < Impact)
            {
                Vector2 v = Projectile.Center - AtAge(age - 1);
                IsharmlaWaterDebris.NativeTrail(Projectile.Center - v.SafeNormalize(Vector2.UnitY) * 21f, v,
                    age % 4 == 0, false, 1.06f, 1f);
            }
            if (age == Detonate)
            {
                SoundEngine.PlaySound(SoundID.Item14 with { Volume = .59f, Pitch = -.27f }, Projectile.Center);
                IsharmlaWaterDebris.Burst(Projectile.Center, 53);
                IsharmlaWaterDebris.Splash(Projectile.Center, false, 1.16f);
                IsharmlaVapor.Emit(Projectile.Center, new Vector2(0f, -.55f), new Vector2(129f, 68f), .47f, 23);
            }
        }
        if (age >= Detonate + FadeTicks) Projectile.Kill();
    }

    public override bool? CanDamage() => Boss != null && (age > Warning && age <= Impact ||
        age >= Detonate && age < Detonate + HitTicks) ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (age > Warning && age <= Impact)
        {
            float distance = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                AtAge(age - 1), Projectile.Center, HullRadius * 2, ref distance);
        }
        if (age < Detonate || age >= Detonate + HitTicks) return false;
        var nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(nearest, Projectile.Center) <= BlastRadius * BlastRadius;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Boss == null) return false;
        if (age <= Warning)
        {
            float reveal = MathHelper.Clamp(age / 10f, 0f, 1f);
            for (int i = 0; i < 25; i++)
            {
                float t = (i / 25f + age * .009f) % 1f;
                Vector2 point = Path(t);
                IsharmlaVisuals.Orb(point, new Vector2(10, 10), Ink * (.82f * reveal));
                IsharmlaVisuals.Orb(point, new Vector2(6, 6), Surf * (.88f * reveal));
                IsharmlaVisuals.Orb(point, new Vector2(2.5f), Foam * (.92f * reveal));
            }
        }
        if (age < Impact) DrawFish();
        if (age < Detonate)
        {
            float intensity = age < Impact ? MathHelper.Lerp(.22f, .64f, MathHelper.Clamp(age / 20f, 0f, 1f))
                : MathHelper.Lerp(.72f, 1f, (age - Impact) / (float)Arming);
            DrawBlastRim(Destination, BlastRadius, intensity, age * .012f);
        }
        else DrawBurst(Destination, age - Detonate);
        return false;
    }

    private void DrawFish()
    {
        Main.instance.LoadNPC(NPCID.FlyingFish);
        Texture2D fish = TextureAssets.Npc[NPCID.FlyingFish].Value;
        int frames = Math.Max(1, Main.npcFrameCount[NPCID.FlyingFish]);
        int frameHeight = fish.Height / frames;
        var frame = new Rectangle(0, age / 4 % frames * frameHeight, fish.Width, frameHeight);
        Vector2 heading = AtAge(Math.Max(Warning + 2, age + 1)) - AtAge(age - 1);
        if (heading.LengthSquared() < .1f) heading = Projectile.velocity;
        bool right = heading.X >= 0;
        float rotation = heading.ToRotation() - (right ? 0f : MathHelper.Pi);
        SpriteEffects flip = right ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 handle = new Vector2(frame.Width, frame.Height) * .5f;
        float materialize = MathHelper.Clamp(age / 12f, 0f, 1f);
        if (age >= Warning)
            for (int i = 4; i >= 1; i--)
                Main.EntitySpriteDraw(fish, AtAge(age - i) - Main.screenPosition, frame, Surf * (.30f - i * .053f),
                    rotation, handle, 1.35f, flip);
        Vector2 at = Projectile.Center;
        IsharmlaVisuals.Orb(at, new Vector2(38f, 24f), Surf * (.46f * materialize));
        for (int i = 0; i < 4; i++)
            Main.EntitySpriteDraw(fish, at - Main.screenPosition + (i * MathHelper.PiOver2).ToRotationVector2() * 1.7f,
                frame, Ink * materialize, rotation, handle, 1.35f, flip);
        Main.EntitySpriteDraw(fish, at - Main.screenPosition, frame, new Color(190, 230, 255) * materialize,
            rotation, handle, 1.35f, flip);
    }

    private static void DrawBlastRim(Vector2 center, float size, float strength, float phase)
    {
        for (int i = 0; i < 32; i++)
        {
            Vector2 p = center + (i / 32f * MathHelper.TwoPi + phase).ToRotationVector2() * size;
            IsharmlaVisuals.Orb(p, new Vector2(12f), Ink * (.93f * strength));
            IsharmlaVisuals.Orb(p, new Vector2(8f), Surf * (.87f * strength));
            IsharmlaVisuals.Orb(p, new Vector2(4f), Foam * strength);
        }
    }

    private static void DrawBurst(Vector2 center, int tick)
    {
        float t = MathHelper.Clamp(tick / (float)FadeTicks, 0f, 1f);
        float fade = (1f - t) * (1f - t);
        IsharmlaVisuals.Orb(center, new Vector2(122f, 102f) * (.5f + 1.1f * t), Surf * (.66f * fade));
        IsharmlaVisuals.Orb(center, new Vector2(68f, 52f) * (.55f + t), Foam * (.91f * fade));
        DrawBlastRim(center, BlastRadius + Math.Max(0, tick - HitTicks) * 1.1f, fade, tick * .041f);
        for (int i = 0; i < 23; i++)
        {
            Vector2 axis = (i * MathHelper.TwoPi / 23f).ToRotationVector2();
            float reach = (i % 4) * 14f + 74f;
            Vector2 p = center + axis * reach * MathHelper.Lerp(.34f, 1.16f, t);
            IsharmlaVisuals.Orb(p, new Vector2(12f - t * 7f), (i % 3 == 0 ? Foam : Surf) * fade);
        }
    }
}
