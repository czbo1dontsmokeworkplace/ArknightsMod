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

public sealed class LeviathanForm : ModProjectile
{
    private const float Scale = .19f, Reach = 1500f;
    private const int Gather = 54, Fire = 90, Recovery = 150, Parts = 12;
    private const int RamTicks = 15, OpenTicks = 6, HoldTicks = 3, CloseTicks = 14;
    private const int BiteTicks = OpenTicks + HoldTicks + CloseTicks;
    private const float RestJaw = -.035f;
    private readonly Vector2[] spine = new Vector2[Parts + 1];
    private readonly float[] heading = new float[Parts + 1];
    private readonly bool[] flip = new bool[Parts + 1];
    private ref float Angle => ref Projectile.ai[0];
    private ref float Phase => ref Projectile.ai[1];
    private ref float Dash => ref Projectile.ai[2];
    internal bool Ramming => Dash > 0;
    internal float RamPower => MathHelper.Clamp((RamTicks - Dash + 1) / 5f, 0, 1);
    internal bool Ready => Phase == 0 && !Ramming;
    internal bool Casting => Phase > 0;
    internal bool Opening => bite < OpenTicks;
    private bool Firing => Phase > Gather;
    private Vector2 Axis => Angle.ToRotationVector2();
    private Vector2 Head => Projectile.Center - Axis * recoil;
    private Vector2 Mouth => Head + IsharmlaRules.DragonReflection(
        IsharmlaRules.DragonMuzzleOffset, flip[0]).RotatedBy(Angle) * Scale;
    private float jaw = RestJaw, startJaw, recoil, startRecoil, turnSpeed;
    private int bite = BiteTicks, fangDamage;
    private float fangKnockback;
    private int sync;
    public override string Texture => Isharmla.Root + "Head";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 66;
        Projectile.friendly = Projectile.ignoreWater = Projectile.netImportant = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 3;
        Projectile.DamageType = DamageClass.Generic;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 9;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void OnSpawn(IEntitySource source)
    {
        Player owner = Main.player[Projectile.owner];
        owner.GetModPlayer<LeviathanPlayer>().Enter(this);
        for (int i = 0; i <= Parts; i++)
        {
            heading[i] = Angle;
            flip[i] = Axis.X < 0;
            spine[i] = owner.Center - Axis * i * 28;
        }
        SoundEngine.PlaySound(SoundID.Item29, owner.Center);
    }

    internal void Ram()
    {
        Dash = RamTicks;
        Projectile.netUpdate = true;
    }
    internal void Charge()
    {
        Phase = 1;
        Projectile.netUpdate = true;
    }
    internal void Volley(int damage, float kb)
    {
        fangDamage = damage / 2;
        fangKnockback = kb;
        startJaw = jaw;
        startRecoil = recoil;
        bite = 0;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)bite);
        writer.Write(startJaw);
        writer.Write(startRecoil);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        bite = reader.ReadByte();
        startJaw = reader.ReadSingle();
        startRecoil = reader.ReadSingle();
    }

    private void UpdateJaw()
    {
        if (Casting)
        {
            bite = BiteTicks;
            float charge = IsharmlaRules.Smooth(Phase / Gather);
            jaw = MathHelper.Lerp(jaw, MathHelper.Lerp(RestJaw, .49f, charge), .12f);
            recoil = MathHelper.Lerp(recoil, Firing ? 5f : 0f, .12f);
        }
        else if (bite < BiteTicks)
        {
            // A held volley starts the next stroke from the partly closed jaw.
            bite++;
            float open = IsharmlaRules.Smooth((float)bite / OpenTicks);
            float close = IsharmlaRules.Smooth((bite - OpenTicks - HoldTicks) / (float)CloseTicks);
            jaw = MathHelper.Lerp(MathHelper.Lerp(startJaw, .33f, open), RestJaw, close);
            float kick = IsharmlaRules.Smooth((bite - OpenTicks) / (float)HoldTicks);
            recoil = MathHelper.Lerp(MathHelper.Lerp(startRecoil, 0, open), 5f, kick) * (1 - close);
            if (bite != OpenTicks) return;
            SoundEngine.PlaySound(SoundID.Item21, Mouth);
            if (Projectile.owner != Main.myPlayer) return;
            for (int i = -2; i <= 2; i++)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Mouth, Axis.RotatedBy(i * .115f) * 19f,
                    ModContent.ProjectileType<LeviathanFang>(), fangDamage, fangKnockback, Projectile.owner);
        }
        else
        {
            jaw = MathHelper.Lerp(jaw, RestJaw, .095f);
            recoil *= .9f;
        }
    }

    private void Steer(Vector2 target)
    {
        float error = target.LengthSquared() > 16 ? MathHelper.WrapAngle(target.ToRotation() - Angle) : 0f;
        float limit = Ramming ? .145f : Firing ? .031f : Casting ? .067f : .105f;
        float wanted = MathHelper.Clamp(error * .19f, -limit, limit);
        // Ramp into a turn and brake near the aim direction, even while shooting.
        turnSpeed = MathHelper.Lerp(turnSpeed, wanted, .28f);
        Angle = MathHelper.WrapAngle(Angle + turnSpeed);
    }

    public override void AI()
    {
        Player p = Main.player[Projectile.owner];
        if (p.GetModPlayer<LeviathanPlayer>().Form != this)
        {
            Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 3;
        Projectile.Center = p.Center;
        if (Projectile.owner == Main.myPlayer)
        {
            Vector2 target = Ramming ? p.velocity : Main.MouseWorld - p.Center;
            Steer(target);
            if (++sync >= 5) { Projectile.netUpdate = true; sync = 0; }
        }
        flip[0] = IsharmlaRules.MirrorDragon(Axis, flip[0]);
        if (Dash > 0) Dash--;
        if (Phase == 1) SoundEngine.PlaySound(SoundID.Item15, Mouth);
        if (Phase == Gather) SoundEngine.PlaySound(SoundID.Item122, Mouth);
        if (Phase > 0)
        {
            Phase++;
            if (Phase > Gather + Fire) Phase = -Recovery;
        }
        else if (Phase < 0 && ++Phase == 0)
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = .4f }, Mouth);
        UpdateJaw();
        if (Main.dedServ) return;
        IsharmlaVisuals.DragonWake(p.Center, p.velocity, 18, Projectile.identity, Ramming);
        Lighting.AddLight(Mouth, new Vector3(.16f, .47f, .68f) * (Casting ? 2 : 1));
        if (Casting && !Firing)
        {
            Vector2 offset = Main.rand.NextVector2CircularEdge(58, 58);
            Dust.NewDustPerfect(Mouth + offset, DustID.BlueCrystalShard, -offset * .12f, 0, default, 1.2f).noGravity = true;
        }
        if (Ramming)
            Dust.NewDustPerfect(p.Center + Main.rand.NextVector2Circular(24, 24), DustID.Water,
                -p.velocity * .24f, 0, default, 2).noGravity = true;
        spine[0] = Head;
        heading[0] = Angle;
        for (int i = 1; i <= Parts; i++)
        {
            int art = ArtIndex(i);
            float gap = i == 1 ? 144 : (IsharmlaRules.SegmentSpan(art - 1) + IsharmlaRules.SegmentSpan(art)) * .5f - 72;
            // Propagate curvature instead of pulling toward the previous position.
            // When the head backs into the tail a positional chain folds over itself.
            Vector2 tangent = heading[i - 1].ToRotationVector2();
            float drift = tangent.X * p.velocity.Y - tangent.Y * p.velocity.X;
            float bend = MathHelper.Clamp(drift * .012f, -.14f, .14f);
            float wave = MathF.Sin((float)Main.GlobalTimeWrappedHourly * 3f - i * .55f) * .035f;
            float goal = heading[i - 1] + bend + wave;
            float turn = MathHelper.WrapAngle(goal - heading[i]) * (i == 1 ? .36f : .24f);
            heading[i] = MathHelper.WrapAngle(heading[i] + MathHelper.Clamp(turn, -.16f, .16f));
            Vector2 forward = heading[i].ToRotationVector2();
            spine[i] = spine[i - 1] - forward * (gap * Scale);
            flip[i] = IsharmlaRules.MirrorDragon(forward, flip[i]);
        }
    }

    public override bool? CanDamage() => Ramming || Firing ||
        Main.player[Projectile.owner].velocity.LengthSquared() > LeviathanPlayer.SwimSpeed * LeviathanPlayer.SwimSpeed * (4f / 9f);
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (projHitbox.Intersects(targetHitbox)) return true;
        if (!Firing) return false;
        float hit = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Mouth, Mouth + Axis * Reach, 36, ref hit);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.SourceDamage *= Ramming ? 3f : Firing ? 1.8f : 1f;
    }

    private static int ArtIndex(int i) => i > Parts - 3 ? IsharmlaRules.TailTipIndex - (Parts - i) : i - 1;
    public override bool PreDraw(ref Color lightColor)
    {
        var batch = Main.spriteBatch;
        for (int i = Parts; i > 0; i--)
        {
            int index = ArtIndex(i);
            IsharmlaVisuals.DrawDragonPart(batch, IsharmlaSegment.ArtAt(index), spine[i], IsharmlaSegment.OriginAt(index),
                IsharmlaRules.DragonArtTurn(heading[i], IsharmlaRules.BodyArtAngle, flip[i]),
                Scale, TideStage.Leviathan, 1, Main.screenPosition, flip[i]);
        }
        bool mirror = flip[0];
        float rotation = IsharmlaRules.DragonArtTurn(Angle, IsharmlaRules.HeadArtAngle, mirror);
        Vector2 pivot = new(220), hinge = new(68, 310);
        Vector2 joint = Head + IsharmlaRules.DragonReflection(hinge - pivot, mirror).RotatedBy(rotation) * Scale;
        if (Casting)
            IsharmlaVisuals.DrawDragonPart(batch, "HeadBreath", Head, pivot, rotation,
                Scale, TideStage.Leviathan, Math.Min(1, Phase / Gather), Main.screenPosition, mirror);
        IsharmlaVisuals.DrawDragonPart(batch, "HeadJaw", joint, hinge, rotation + (mirror ? -jaw : jaw),
            Scale, TideStage.Leviathan, 1, Main.screenPosition, mirror);
        IsharmlaVisuals.DrawDragonPart(batch, "HeadCore", Head, pivot, rotation,
            Scale, TideStage.Leviathan, 1, Main.screenPosition, mirror);
        if (Casting)
        {
            float power = Math.Min(Phase / Gather, 1);
            IsharmlaVisuals.Orb(Mouth, new Vector2(8 + 40 * power), new Color(40, 155, 255, 0) * power);
            IsharmlaVisuals.Orb(Mouth, new Vector2(19 * power), new Color(190, 246, 255, 0));
            if (Firing)
            {
                IsharmlaVisuals.LuminousBeam(Mouth, Axis, Reach, 105, .84f);
                IsharmlaVisuals.Line(Mouth, Mouth + Axis * Reach, new Color(174, 235, 255, 0), 6);
            }
        }
        return false;
    }
}

public sealed class LeviathanFang : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.DamageType = DamageClass.Generic;
        Projectile.timeLeft = 60;
    }
    public override void AI() => Projectile.rotation = Projectile.velocity.ToRotation();
    public override bool PreDraw(ref Color lightColor)
    {
        TideSeaSearingArt.Round(Projectile);
        return false;
    }
    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 6; i++)
            Dust.NewDustPerfect(Projectile.Center, DustID.BlueCrystalShard, Main.rand.NextVector2Circular(3, 3)).noGravity = true;
    }
}
