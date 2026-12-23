using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

/// <summary>Depth Cells' shark, pulse and water drops, independent of Calamity and RR.</summary>
public sealed class IsharmlaDepthCells : ModProjectile
{
    private const int Warning = 40, Plunge = 22, Splash = 25, DropletLife = 54;
    private const float DropHeight = 530f;
    private const int Shark = 0, Spray = 1;
    private static readonly Color Cyan = new(119, 218, 245), Pearl = new(229, 251, 255);
    private static readonly Color Ink = new(25, 64, 105);
    private int Age;
    private int Form => (int)Projectile.ai[2];
    private Isharmla Boss
    {
        get
        {
            int index = (int)Projectile.ai[0];
            return index >= 0 && index < Main.maxNPCs &&
                Main.npc[index] is { active: true, ModNPC: Isharmla boss } &&
                boss.Encounter == (int)Projectile.ai[1] && !boss.Cleaning &&
                boss.Transition == 0 && boss.Stage != TideStage.Finale ? boss : null;
        }
    }

    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 660;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = Warning + Plunge + Splash + 10;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(Isharmla boss, Vector2 target, int damage)
    {
        if (!boss.Authority || boss.Cleaning || !float.IsFinite(target.X + target.Y)) return;
        Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), target, Vector2.Zero,
            ModContent.ProjectileType<IsharmlaDepthCells>(), Math.Max(1, damage), 0f, Main.myPlayer,
            boss.NPC.whoAmI, boss.Encounter, Shark);
    }

    public override bool ShouldUpdatePosition() => Form == Spray;
    public override bool? CanDamage() => Boss != null && Form == Spray && Age >= 3 && Age < DropletLife - 6 ? null : false;
    public override void SendExtraAI(BinaryWriter writer) => writer.Write((byte)Math.Min(Age, 255));
    public override void ReceiveExtraAI(BinaryReader reader) => Age = reader.ReadByte();

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        Age++;
        if (Form == Spray)
        {
            Projectile.velocity.X *= .987f;
            Projectile.velocity.Y = Math.Min(13f, Projectile.velocity.Y + .31f);
            if (!Main.dedServ && Age < DropletLife - 6 && Age % 3 == 0)
                IsharmlaWaterDebris.NativeTrail(Projectile.Center, Projectile.velocity, Age % 9 == 0, false, .75f, .92f);
            if (Age >= DropletLife) Projectile.Kill();
            return;
        }

        if (!Main.dedServ && Age >= Warning && Age < Warning + Plunge)
        {
            Vector2 point = SharkPosition(Age);
            IsharmlaWaterDebris.NativeTrail(point - Vector2.UnitY * 27f, Vector2.UnitY * 16f,
                Age % 4 == 0, false, 1.2f, .96f);
            if (Age % 3 == 0)
                IsharmlaVapor.Emit(point - Vector2.UnitY * 23f, -Vector2.UnitY * .7f,
                    new Vector2(37, 19), .32f, 23);
        }
        if (Age == Warning + Plunge)
        {
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.NPCDeath13 with { Volume = .54f, Pitch = -.06f }, Projectile.Center);
                IsharmlaWaterDebris.Burst(Projectile.Center, 48);
                IsharmlaVapor.Emit(Projectile.Center, -Vector2.UnitY * .50f, new Vector2(118, 43), .46f, 28);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient) ReleaseDrops();
        }
        if (Age >= Warning + Plunge + Splash) Projectile.Kill();
    }

    private void ReleaseDrops()
    {
        // SHPC throws a fan of water drops upwards; give equal, readable lanes rather than random overlaps.
        const int count = 10;
        for (int i = 0; i < count; i++)
        {
            float lane = (i - (count - 1) * .5f) / ((count - 1) * .5f);
            Vector2 velocity = (-Vector2.UnitY).RotatedBy(lane * 1.23f) * (8.2f + Math.Abs(lane) * 2.7f + i % 2 * .7f);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + new Vector2(lane * 9f, 0f),
                velocity, Type, Math.Max(1, (int)(Projectile.damage * .70f)), 0f, Main.myPlayer,
                Projectile.ai[0], Projectile.ai[1], Spray);
        }
    }

    private Vector2 SharkPosition(int age)
    {
        float t = MathHelper.Clamp((age - Warning) / (float)Plunge, 0f, 1f);
        return Projectile.Center - Vector2.UnitY * (DropHeight * (1f - t * (.56f + .44f * t)));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Boss == null) return false;
        if (Form == Spray)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitY);
            float fade = MathHelper.Clamp((DropletLife - Age) / 9f, 0f, 1f);
            DrawDrop(Projectile.Center, direction, fade);
            return false;
        }

        if (Age < Warning + Plunge)
        {
            DrawWarning(Projectile.Center);
            if (Age >= Warning) DrawShark();
        }
        else DrawSplash(Projectile.Center, Age - Warning - Plunge);
        return false;
    }

    private void DrawWarning(Vector2 center)
    {
        float prominence = MathHelper.Clamp(Age / 12f, 0f, 1f);
        if (Age >= Warning) prominence *= MathHelper.Lerp(1f, .38f, (Age - Warning) / (float)Plunge);
        // Two soft banks of moving spray mark the locked plunge path, including its offscreen entry.
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 18; i++)
            {
                float phase = (i * .061f + Age * .013f) % 1f;
                Vector2 at = center + new Vector2(side * (18f + 3f * MathF.Sin(i * 1.7f + Age * .22f)), -DropHeight * (1f - phase));
                IsharmlaVisuals.Orb(at, new Vector2(8f, 30f), Ink * (.54f * prominence * phase));
                IsharmlaVisuals.DrawWarningSprite(IsharmlaVisuals.Glow, at - Main.screenPosition, null,
                    Pearl, .68f * prominence * phase, 0, new Vector2(32), new Vector2(4f, 17f) / 25f);
            }
        for (int i = 0; i < 15; i++)
        {
            float angle = i / 15f * MathHelper.TwoPi + Age * .018f;
            Vector2 at = center + angle.ToRotationVector2() * new Vector2(32f, 17f);
            IsharmlaVisuals.Orb(at, new Vector2(15f, 12f), Ink * (.87f * prominence));
            IsharmlaVisuals.Orb(at, new Vector2(8f, 6f), Cyan * prominence);
            IsharmlaVisuals.Orb(at, new Vector2(3f), Pearl * prominence);
        }
    }

    private void DrawShark()
    {
        Main.instance.LoadNPC(NPCID.Shark);
        Texture2D shark = TextureAssets.Npc[NPCID.Shark].Value;
        int frames = Math.Max(1, Main.npcFrameCount[NPCID.Shark]);
        int frameHeight = shark.Height / frames;
        var frame = new Rectangle(0, ((Age - Warning) / 5 % frames) * frameHeight, shark.Width, frameHeight);
        Vector2 origin = new Vector2(frame.Width, frame.Height) * .5f;
        const float rotation = -MathHelper.PiOver2;
        for (int i = 4; i >= 1; i--)
            Main.EntitySpriteDraw(shark, SharkPosition(Math.Max(Warning, Age - i * 2)) - Main.screenPosition,
                frame, Cyan * (.24f - i * .046f), rotation, origin, 1.13f, SpriteEffects.None);
        Vector2 point = SharkPosition(Age), screen = point - Main.screenPosition;
        IsharmlaVisuals.Orb(point, new Vector2(75, 101), Cyan * .32f);
        for (int i = 0; i < 4; i++)
            Main.EntitySpriteDraw(shark, screen + (i * MathHelper.PiOver2).ToRotationVector2() * 1.5f,
                frame, Ink, rotation, origin, 1.13f, SpriteEffects.None);
        Main.EntitySpriteDraw(shark, screen, frame, Color.Lerp(Cyan, Color.White, .76f),
            rotation, origin, 1.13f, SpriteEffects.None);
    }

    private static void DrawSplash(Vector2 center, int age)
    {
        float t = MathHelper.Clamp(age / (float)Splash, 0f, 1f);
        float fade = (1f - t) * (1f - t);
        IsharmlaVisuals.Orb(center, new Vector2(82, 38) * (1f + t), Cyan * (fade * .55f));
        IsharmlaVisuals.Orb(center, new Vector2(49, 20), Pearl * (fade * .86f));
        for (int i = 0; i < 30; i++)
        {
            float angle = (i + (i % 4) * .21f) * MathHelper.TwoPi / 30f;
            Vector2 axis = angle.ToRotationVector2();
            Vector2 point = center + axis * new Vector2(12f + 95f * t, 9f + 52f * t);
            IsharmlaVisuals.Orb(point, new Vector2(9f + i % 3 * 3, 7f), Cyan * (fade * .86f));
            IsharmlaVisuals.Orb(point, new Vector2(5f, 4f), Pearl * fade);
        }
    }

    private static void DrawDrop(Vector2 center, Vector2 direction, float fade)
    {
        for (int i = 5; i >= 0; i--)
        {
            Vector2 at = center - direction * (i * 3.4f);
            float strength = fade * (1f - i * .14f);
            float size = 1f - i * .12f;
            IsharmlaVisuals.Orb(at, new Vector2(17f) * size, Ink * strength);
            IsharmlaVisuals.Orb(at, new Vector2(11f) * size, Cyan * strength);
            IsharmlaVisuals.Orb(at + new Vector2(-1f, -2f), new Vector2(6f) * size, Pearl * strength);
        }
    }
}
