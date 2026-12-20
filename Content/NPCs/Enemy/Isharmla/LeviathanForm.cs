using System;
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
    private readonly Vector2[] spine = new Vector2[Parts + 1];
    private readonly bool[] flip = new bool[Parts + 1];
    private ref float Angle => ref Projectile.ai[0];
    private ref float Phase => ref Projectile.ai[1];
    private ref float Dash => ref Projectile.ai[2];
    internal bool Ramming => Dash > 0;
    internal bool Ready => Phase == 0 && !Ramming;
    internal bool Casting => Phase > 0;
    private bool Firing => Phase > Gather;
    private Vector2 Axis => Angle.ToRotationVector2();
    private Vector2 Mouth => Projectile.Center + IsharmlaRules.DragonReflection(
        IsharmlaRules.DragonMuzzleOffset, flip[0]).RotatedBy(Angle) * Scale;
    private float jaw;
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
        flip[0] = Axis.X < 0;
        for (int i = 0; i <= Parts; i++) spine[i] = owner.Center - Axis * i * 28;
        SoundEngine.PlaySound(SoundID.Item29, owner.Center);
    }

    internal void Ram()
    {
        Dash = 12;
        Projectile.netUpdate = true;
    }
    internal void Charge()
    {
        Phase = 1;
        Projectile.netUpdate = true;
    }
    internal void Volley(int damage, float kb)
    {
        Vector2 aim = Main.MouseWorld - Projectile.Center;
        if (aim.LengthSquared() > 1) Angle = aim.ToRotation();
        flip[0] = IsharmlaRules.MirrorDragon(Axis, flip[0]);
        Projectile.netUpdate = true;
        jaw = .33f;
        SoundEngine.PlaySound(SoundID.Item21, Mouth);
        for (int i = -2; i <= 2; i++)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Mouth, Axis.RotatedBy(i * .115f) * 19f,
                ModContent.ProjectileType<LeviathanFang>(), damage / 2, kb, Projectile.owner);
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
            if (target.LengthSquared() > 1)
                Angle = Angle.AngleTowards(target.ToRotation(), Firing ? .043f : .24f);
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
        jaw = MathHelper.Lerp(jaw, Casting ? Math.Min(1, Phase / Gather) * .49f : -.035f, .18f);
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
        spine[0] = p.Center;
        for (int i = 1; i <= Parts; i++)
        {
            int art = ArtIndex(i);
            float gap = i == 1 ? 144 : (IsharmlaRules.SegmentSpan(art - 1) + IsharmlaRules.SegmentSpan(art)) * .5f - 72;
            Vector2 delta = spine[i - 1] - spine[i];
            Vector2 forward = delta.LengthSquared() > 700 * 700 ? Axis : delta.SafeNormalize(Axis);
            spine[i] = spine[i - 1] - forward * (gap * Scale);
            flip[i] = IsharmlaRules.MirrorDragon(forward, flip[i]);
        }
    }

    public override bool? CanDamage() => Ramming || Firing || Main.player[Projectile.owner].velocity.LengthSquared() > 100;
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
            float heading = (spine[i - 1] - spine[i]).ToRotation();
            IsharmlaVisuals.DrawDragonPart(batch, IsharmlaSegment.ArtAt(index), spine[i], IsharmlaSegment.OriginAt(index),
                IsharmlaRules.DragonArtTurn(heading, IsharmlaRules.BodyArtAngle, flip[i]),
                Scale, TideStage.Leviathan, 1, Main.screenPosition, flip[i]);
        }
        bool mirror = flip[0];
        float rotation = IsharmlaRules.DragonArtTurn(Angle, IsharmlaRules.HeadArtAngle, mirror);
        Vector2 pivot = new(220), hinge = new(68, 310);
        Vector2 joint = Projectile.Center + IsharmlaRules.DragonReflection(hinge - pivot, mirror).RotatedBy(rotation) * Scale;
        if (Casting)
            IsharmlaVisuals.DrawDragonPart(batch, "HeadBreath", Projectile.Center, pivot, rotation,
                Scale, TideStage.Leviathan, Math.Min(1, Phase / Gather), Main.screenPosition, mirror);
        IsharmlaVisuals.DrawDragonPart(batch, "HeadJaw", joint, hinge, rotation + (mirror ? -jaw : jaw),
            Scale, TideStage.Leviathan, 1, Main.screenPosition, mirror);
        IsharmlaVisuals.DrawDragonPart(batch, "HeadCore", Projectile.Center, pivot, rotation,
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
