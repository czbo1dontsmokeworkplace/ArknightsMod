using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaBoomerang : ModProjectile
{
    public const int CoastEnd = 47, BurstTime = 72, ShardDuration = 91;
    internal const float ShardSpeed = 10.8f * 1.2f;
    private static readonly Vector2 CurveKernel = ComputeCurveKernel();
    private const float RimWidth = 1.4f;
    private int clock, encounter;
    private bool ready;
    internal int Clock => clock;
    internal int HeadIndex => (int)Projectile.ai[0];
    internal int PatternSerial => (int)Projectile.ai[1];
    private int BurstPlan => (int)Projectile.ai[2];
    private float Hand => BurstPlan < 0 ? -1f : 1f;

    public override string Texture => Isharmla.Root + "TideRay";

    private IsharmlaDragon Dragon => HeadIndex >= 0 && HeadIndex < Main.maxNPCs &&
        Main.npc[HeadIndex].active && Main.npc[HeadIndex].ModNPC is IsharmlaDragon head &&
        head.Encounter == encounter && head.Pattern == 8 && head.Serial == PatternSerial && head.Dying == 0 &&
        head.Boss is { Transition: 0 } boss && boss.Stage is not (TideStage.Finale or TideStage.LastSong) ? head : null;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 320;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 42;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.timeLeft = BurstTime + 40;
    }

    internal static bool Spawn(IsharmlaDragon head, Isharmla boss, Vector2 origin, Vector2 initial, int hand, int wave, int slot, int damage)
    {
        // Synchronize one immutable pattern; both the warning and shard release use it.
        int packed = hand * (1 + wave * 10 + slot);
        int index = Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), origin, initial, ModContent.ProjectileType<IsharmlaBoomerang>(),
            damage, 0f, Main.myPlayer, head.NPC.whoAmI, head.Serial, packed);
        if (index >= Main.maxProjectiles || Main.projectile[index].ModProjectile is not IsharmlaBoomerang rotor) return false;
        rotor.encounter = head.Encounter;
        rotor.ready = true;
        rotor.Projectile.netUpdate = true;
        return true;
    }

    private static Vector2 ComputeCurveKernel()
    {
        Vector2 displacement = Vector2.Zero, velocity = Vector2.UnitX;
        for (int i = 1; i <= CoastEnd; i++)
        {
            velocity = CurveVelocity(velocity, i, 1f);
            displacement += velocity;
        }
        return displacement;
    }

    internal static Vector2 LaunchTo(Vector2 from, Vector2 stop, int hand)
        => (stop - from).RotatedBy(-CurveKernel.ToRotation() * hand) / CurveKernel.Length();

    private static Vector2 CurveVelocity(Vector2 v, int age, float hand)
        => age <= CoastEnd ? v.RotatedBy(hand * (.027f + age * .00046f)) * .962f : Vector2.Zero;

    internal static int ShardCount(int plan) => 5 + (Math.Abs(plan) - 1 + 3) % 3;
    internal static Vector2 Spoke(int plan, int index)
        => ((Math.Abs(plan) - 1) * 2.39996323f + MathHelper.TwoPi * index / ShardCount(plan)).ToRotationVector2();
    public override bool? CanDamage() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(encounter);
        writer.Write((byte)Math.Clamp(clock, 0, 255));
        writer.Write(ready);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        encounter = reader.ReadInt32();
        clock = reader.ReadByte();
        ready = reader.ReadBoolean();
    }

    public override void AI()
    {
        if (!ready) return;
        IsharmlaDragon head = Dragon;
        if (head == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        clock++;
        Projectile.velocity = CurveVelocity(Projectile.velocity, clock, Hand);
        if (!Main.dedServ && clock < CoastEnd)
            IsharmlaNativeWake.Shot(Projectile.Center, Projectile.velocity, clock, Projectile.identity, dense: true);
        if (clock == CoastEnd + 1 && head.Authority) Projectile.netUpdate = true;
        if (!Main.dedServ && clock % 5 == 0)
        {
            TidalParticles.Emit(TideParticle.Prism, Projectile.Center - Projectile.velocity * 1.15f,
                -Projectile.velocity * .08f, new Vector2(4f, 7f), IsharmlaVisuals.Crest, 17);
        }
        if (clock == BurstTime)
        {
            if (!Main.dedServ) TidalParticles.Burst(Projectile.Center, 10);
            if (head.Authority && head.Boss is { } boss)
                for (int i = 0; i < ShardCount(BurstPlan); i++)
                {
                    Vector2 direction = Spoke(BurstPlan, i);
                    boss.SpawnShot(TideShot.Harpoon, Projectile.Center + direction * 10f, direction * ShardSpeed,
                        Projectile.damage, 3, duration: ShardDuration);
                }
        }
        // Only the live AI above may burst. Pattern/phase cleanup and early kills never emit shards.
        if (clock >= BurstTime && head.Authority) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!ready || clock >= BurstTime || Dragon == null) return false;
        DrawRotor(Projectile.Center, Projectile.velocity, clock, Hand, BurstPlan);
        return false;
    }

    internal static void DrawRotor(Vector2 at, Vector2 velocity, int clock, float hand, int plan)
    {
        SpriteBatch batch = Main.spriteBatch;
        Texture2D scale = IsharmlaVisuals.Art("TideRay");
        float fade = IsharmlaRules.Smooth(clock / 9f);
        float windup = IsharmlaRules.Smooth((clock - CoastEnd) / 13f);
        float spin = hand * (.095f * clock + .00089f * clock * clock);
        Color tint = Color.Lerp(IsharmlaVisuals.ShotBlue, IsharmlaVisuals.ShotIce, .49f + .42f * windup);
        Vector2 origin = scale.Size() * .5f;
        Vector2 size = new Vector2(.79f, .91f) * (.88f + .12f * fade);
        IsharmlaVisuals.Orb(at, new Vector2(32f + windup * 14f), tint * (fade * (.24f + .22f * windup)));
        if (windup > 0)
            for (int i = 0; i < ShardCount(plan); i++)
            {
                Vector2 ray = Spoke(plan, i);
                IsharmlaVisuals.DrawReadableRail(at + ray * 24f, at + ray * MathHelper.Lerp(115f, 244f, windup),
                    new Color(153, 229, 255), windup * .86f, RimWidth);
            }

        // Only the physical scale spins; the locked warning spokes do not.
        Vector2 screen = at - Main.screenPosition;
        for (int i = 3; i >= 1; i--)
            batch.Draw(scale, screen - velocity * (i * 1.8f), null,
                tint * (fade * (.17f - i * .025f)), spin - hand * i * .28f, origin, size, SpriteEffects.None, 0);
        IsharmlaVisuals.DrawShotRim(scale, scale.Bounds, screen, origin, spin, size, fade);
        batch.Draw(scale, screen, null, Color.White * fade, spin, origin, size, SpriteEffects.None, 0);
    }
}
