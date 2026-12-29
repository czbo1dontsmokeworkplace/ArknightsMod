using System;
using System.IO;
using ArknightsMod.Content.Projectiles.Charged;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.BladeRoutes;

internal static class LordReworkCombat
{
    internal static void Swing(Player player, IEntitySource source, int kind, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return;
        float scale = player.GetAdjustedItemScale(player.HeldItem);
        if (kind == 7)
        {
            var skills = player.GetModPlayer<WeaponPlayer>();
            if (skills.SkillActive)
            {
                if (skills.Skill == 0) damage = (int)(damage * 2.9f);
                else if (skills.Skill == 2) { damage *= 3; scale *= 1.35f; }
            }
        }
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
        Projectile.NewProjectile(source, player.MountedCenter, aim, ModContent.ProjectileType<LordThornsSwing>(), damage,
            knockback, player.whoAmI, kind, aim.ToRotation(), Math.Max(1, player.itemAnimationMax));
    }
    internal static NPC BirdTarget(Vector2 cursor)
    {
        NPC best = null; float distance = 600 * 600;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            float d = Vector2.DistanceSquared(cursor, npc.Center);
            if (npc.CanBeChasedBy() && d < distance) { best = npc; distance = d; }
        }
        return best;
    }
}

public sealed class LordThornsSwing : ModProjectile
{
    private readonly Vector2[] tips = new Vector2[14];
    private bool released;
    private BladeRouteCombat.FrostleafAttack frostleafAttack;
    private float entryOffset;
    // SilverAsh (kind 7) rework state: S1 strong strike, S3 Truesilver Slash, S3 target cap.
    private bool silverInit, silverStrong, silverTruesilver;
    private int silverHits;
    private bool thrust;
    private float extension;
    private Vector2 hand, offHand;
    private float offHandAngle;
    internal int Kind => (int)Projectile.ai[0];
    internal float Progress => Projectile.localAI[0] / Math.Max(1, Projectile.ai[2]);
    private Vector2 tip;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16; Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1; Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.timeLeft = 360;
        Projectile.extraUpdates = 1; Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
        Projectile.ownerHitCheck = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void OnSpawn(IEntitySource source)
    {
        if (Kind==7 && Projectile.owner==Main.myPlayer)
        {
            Player owner=Main.player[Projectile.owner];
            silverTruesilver=SilverAshVfx.S3(owner);
            silverStrong=SilverAshVfx.S1(owner);
            thrust=!silverTruesilver && Vector2.DistanceSquared(Main.MouseWorld,owner.MountedCenter)<=96*96;
        }
        if (Kind == 6 && Projectile.owner == Main.myPlayer)
            frostleafAttack = new BladeRouteCombat.FrostleafAttack(Main.player[Projectile.owner]);

        // Carry the actual visible pose into the next stroke, including recovery.
        foreach (Projectile other in Main.ActiveProjectiles)
            if (other.whoAmI != Projectile.whoAmI && other.owner == Projectile.owner
                && other.ModProjectile is LordThornsSwing previous && previous.Kind == Kind)
            {
                Projectile.rotation = other.rotation;
                entryOffset = MathHelper.WrapAngle(other.rotation - OrbitAngle(0));
                other.Kill();
            }
    }
    private float OrbitAngle(float progress)
    {
        int facing = MathF.Cos(Projectile.ai[1]) >= 0 ? 1 : -1;
        if(Kind==7)
        {
            if (thrust) return Projectile.ai[1];
            return Projectile.ai[1]+facing*MathHelper.SmoothStep(silverTruesilver?-1.78f:-1.45f,
                silverTruesilver?1.78f:1.25f,Math.Clamp(progress/.83f,0,1));
        }
        float sweep = Math.Min(1, progress / .82f), exit = Math.Max(0, progress - .82f) * .4f;
        float theta = facing > 0 ? MathHelper.Pi * (1.75f + 1.25f * sweep + exit)
            : MathHelper.Pi * (1.15f + 1.35f * sweep + exit);
        float t = facing > 0 ? -Projectile.ai[1] : Projectile.ai[1];
        return (facing > 0 ? new Vector2(MathF.Sin(theta + t), MathF.Cos(theta + t))
            : new Vector2(MathF.Cos(theta + t), MathF.Sin(theta + t))).ToRotation();
    }
    public override bool? CanDamage() => Progress < 1 && (!thrust || extension >= .32f);
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.noItems || player.CCed || BladeRouteRules.HeldKind(player.HeldItem) != Kind)
        { Projectile.Kill(); return; }
        Projectile.localAI[0] += 1f / Projectile.MaxUpdates;
        Projectile.Center = player.MountedCenter;
        int facing = MathF.Cos(Projectile.ai[1]) >= 0 ? 1 : -1;
        player.ChangeDir(facing); player.heldProj = Projectile.whoAmI;
        // Keep the original attack arc, blend its entry and give it six harmless
        // recovery ticks. The next stroke can take over immediately at any point.
        float blend = MathHelper.SmoothStep(0, 1, Math.Clamp(Progress / .22f, 0, 1));
        Projectile.rotation = OrbitAngle(Math.Min(1, Progress)) + entryOffset * (1 - blend);
        if (Kind == 7 && !silverInit)
        {
            silverInit = true;

            if (silverTruesilver && !Main.dedServ)
            {
                float a0 = OrbitAngle(0), am = OrbitAngle(.41f), a1 = OrbitAngle(.82f);
                float sweep = MathHelper.WrapAngle(am - a0) + MathHelper.WrapAngle(a1 - am);
                SilverAshVfx.Crescent(player, a0, sweep, TruesilverReach(player), (int)Math.Max(8, Projectile.ai[2] * .82f / .45f));
            }
        }
        if (Progress >= 1)
            Projectile.rotation = OrbitAngle(1).AngleLerp(OrbitAngle(0),
                MathHelper.SmoothStep(0, 1, Math.Clamp((Projectile.localAI[0] - Projectile.ai[2]) / 6, 0, 1)));
        Vector2 radial = Projectile.rotation.ToRotationVector2();
        Projectile.scale = player.GetAdjustedItemScale(player.HeldItem);
        var skills = player.GetModPlayer<WeaponPlayer>();
        if (Kind == 7 && skills.SkillActive && skills.Skill == 2) Projectile.scale *= 1.35f;
        // SilverAsh's base interval is 1.3 s, i.e. 39 game ticks at double speed.
        // Complete the actual thrust in the first nine ticks and reserve the rest for recovery.
        if (thrust)
        {
            Projectile.rotation = Projectile.ai[1];
            radial = Projectile.rotation.ToRotationVector2();
            extension = MathHelper.SmoothStep(0, 1, (Progress - .07f) / .16f)
                * MathHelper.SmoothStep(1, 0, (Progress - .30f) / .29f);
        }
        if (Kind == 7 && !silverTruesilver && !thrust)
        {
            Projectile.rotation = Projectile.ai[1];
            radial = Projectile.rotation.ToRotationVector2();
        }
        var reach = !thrust || extension >= .75f ? Player.CompositeArmStretchAmount.Full :
            extension >= .32f ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Quarter;
        float arm = player.gravDir * Projectile.rotation - MathHelper.PiOver2
            + (thrust ? facing * (1 - extension) * 1.1f : 0);
        player.SetCompositeArmFront(true, reach, arm);
        hand = player.GetFrontHandPosition(reach, arm);
        if (Kind == 5)
        {
            offHandAngle = Projectile.rotation - facing * .48f;
            float backArm = player.gravDir * offHandAngle - MathHelper.PiOver2;
            player.SetCompositeArmBack(true, reach, backArm);
            offHand = player.GetBackHandPosition(reach, backArm);
        }

        tip = hand + radial * (76 * Projectile.scale);
        for (int i = tips.Length - 1; i > 0; i--) tips[i] = tips[i - 1];
        tips[0] = radial * 60 * Projectile.scale;
        if (Projectile.localAI[0] <= 1f / Projectile.MaxUpdates) Array.Fill(tips, tips[0]);
        if (!released && Progress >= (thrust ? .22f : .35f))
        {
            released = true;
            if (Projectile.owner == Main.myPlayer)
            {
                Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(radial);
                int damage = Math.Max(1, (int)(Projectile.damage * .8f));
                var clock = player.GetModPlayer<LordShotClock>();
                if (Kind is 3 or 5 or 6 && clock.TryRelease(Main.GameUpdateCount))
                {
                    Vector2 origin = player.MountedCenter + aim * 26;
                    if (Kind == 3)
                    {
                        Projectile.NewProjectile(Projectile.GetSource_FromAI(), origin, aim * (clock.Sequence % 2 == 0 ? 9 : 11),
                            ModContent.ProjectileType<MidnightVeil>(), damage, Projectile.knockBack, Projectile.owner);
                        Projectile.NewProjectile(Projectile.GetSource_FromAI(), origin, aim,
                            ModContent.ProjectileType<MidnightVeilImpact>(), 0, 0, Projectile.owner, 0, .45f);
                    }
                    else if (Kind == 6)
                        FrostleafQueenWave.Spawn(Projectile, origin, aim * (clock.Sequence % 2 == 0 ? 7.5f : 9f), damage, frostleafAttack);
                    else
                        Projectile.NewProjectile(Projectile.GetSource_FromAI(), origin, aim * BladeRouteRules.WaveSpeed,
                            ModContent.ProjectileType<LapplandNoxShard>(), damage, Projectile.knockBack, Projectile.owner, 5);
                }
                else if (Kind == 7)
                {
                    Vector2 cursor = Main.MouseWorld; NPC target = LordReworkCombat.BirdTarget(cursor);
                    Vector2 start = SilverAshVfx.EaglePerch(player);
                    Vector2 destination = target?.Center ?? cursor;
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), start, (destination - start).SafeNormalize(Vector2.UnitY) * 66,
                        ModContent.ProjectileType<SilverAshMacaw>(), damage, Projectile.knockBack, Projectile.owner,
                        target?.whoAmI + 1 ?? 0, cursor.X, cursor.Y);
                }
            }
        }
        if (Projectile.localAI[0] >= Projectile.ai[2] + 6) Projectile.Kill();
    }
    public override void SendExtraAI(BinaryWriter writer)
    { writer.Write(entryOffset);writer.Write(thrust);writer.Write(silverTruesilver);writer.Write(silverStrong); }
    public override void ReceiveExtraAI(BinaryReader reader)
    { entryOffset=reader.ReadSingle();thrust=reader.ReadBoolean();silverTruesilver=reader.ReadBoolean();silverStrong=reader.ReadBoolean(); }
    // Truesilver Slash reaches the crescent's radius (original: expanded range, up to 6 targets).
    private float TruesilverReach(Player player) => 68 * player.GetAdjustedItemScale(player.HeldItem) * 1.35f * 3.65f;
    public override bool? CanHitNPC(NPC target) => Kind == 7 && silverTruesilver && silverHits >= 6 ? false : null;
    public override bool? Colliding(Rectangle a, Rectangle b)
    {
        float collision = 0;
        if (Kind == 7 && silverTruesilver)
            return Collision.CheckAABBvLineCollision(b.TopLeft(), b.Size(), Projectile.Center,
                Projectile.Center + Projectile.rotation.ToRotationVector2() * TruesilverReach(Main.player[Projectile.owner]),
                22 * Projectile.scale, ref collision);
        return Collision.CheckAABBvLineCollision(b.TopLeft(), b.Size(), Projectile.Center, tip, 16 * Projectile.scale, ref collision);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.numHits < 4)
            Dusts.OperatorCutTrace.Emit(target.Center, Projectile.rotation + (thrust ? .08f : -.54f),
                BladeRouteRules.Theme(Kind), thrust ? .84f : 1f);
        if (Kind == 6) BladeRouteCombat.FrostleafHit(Main.player[Projectile.owner], target, frostleafAttack);
        if (Kind == 7)
        {
            silverHits++;
            SilverAshVfx.Hit(target, Projectile.Center, silverStrong, silverTruesilver);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Kind==7)
        {
            if (thrust)
                {
                StrikeLight.Ray(tip,Projectile.rotation,118,14,SilverAshVfx.Silver,extension);
                StrikeLight.Star(tip,40,Projectile.rotation+.16f,ArtsPulse.Ice,extension * .84f);
            }
            else if (silverTruesilver) SilverAshVfx.DrawSlash(tips, Projectile.Center, Projectile.scale, silverStrong);
            if (silverTruesilver)
            {
                float r = TruesilverReach(Main.player[Projectile.owner]);
                float intensity=MathF.Sin(MathHelper.Pi*Math.Clamp(Progress,0,1));
                for(int j=0;j<3;j++)
                    ArtsPulse.Arc(Projectile.Center,Projectile.rotation,r-j*26,1.55f,53-10*j,
                        SilverAshVfx.Silver,Color.White,intensity*(1-j*.24f));
                StrikeLight.Slash(Projectile.Center,r,Projectile.rotation,new Color(115,148,173),Color.White,intensity*.72f);
                for(int k=0;k<10;k++)
                {
                    float theta=Projectile.rotation+k*.143f-.68f;
                    Vector2 at=Projectile.Center+theta.ToRotationVector2()*(r-8-k%4*9);
                    StrikeLight.Ray(at,theta+.55f,29+k%3*18,3+2*(k%2),Color.White,intensity);
                }
            }
        }
        else LordThornsSlash.Draw(tips, Projectile.Center, MathF.Cos(Projectile.ai[1]) >= 0, Kind, Projectile.scale);
        if (Kind == 5)
            BladeRouteArt.Blade(offHand + Vector2.UnitY * Projectile.gfxOffY, offHandAngle, 68 * Projectile.scale, Kind, lightColor, offHand: true);
        BladeRouteArt.Blade(hand + Vector2.UnitY * Projectile.gfxOffY, Projectile.rotation, 76 * Projectile.scale, Kind, lightColor);
        return false;
    }
}

public sealed class SilverAshMacaw : ModProjectile
{
    internal bool Fading => Projectile.ai[0] < 0;
    // Rework: SilverAsh's grey-white snow eagle instead of the vanilla Scarlet Macaw.
    public override string Texture => SilverAshVfx.EagleTexture;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 24; ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = 34; Projectile.height = 30; Projectile.friendly = true; Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = 150; Projectile.penetrate = -1; Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1; Projectile.netImportant = true;
    }
    public override void AI()
    {
        Projectile.localAI[0]++;
        if (++Projectile.frameCounter >= 4) { Projectile.frameCounter = 0; Projectile.frame = (Projectile.frame + 1) % SilverAshVfx.EagleFrames; }
        if (Fading)
        {
            Projectile.friendly = false; Projectile.velocity *= .92f;
            Projectile.Opacity = Math.Clamp(Projectile.timeLeft / 36f, 0, 1);
        }
        else
        {
            Vector2 targetPoint = new(Projectile.ai[1], Projectile.ai[2]);
            int index = (int)Projectile.ai[0] - 1;
            bool hasTarget = Main.npc.IndexInRange(index) && Main.npc[index].CanBeChasedBy(Projectile);
            if (hasTarget)
                targetPoint = Main.npc[index].Center + Main.npc[index].velocity * 3;
            Vector2 to = targetPoint - Projectile.Center;
            float speed = Math.Min(96, Projectile.velocity.Length() + 1.35f);
            Projectile.velocity = Projectile.velocity.ToRotation().AngleTowards(to.ToRotation(), .055f).ToRotationVector2() * speed;
            if ((!hasTarget && to.Length() < speed) || Projectile.localAI[0] >= 100) Fade();
        }
        Projectile.spriteDirection = Projectile.velocity.X >= 0 ? 1 : -1;
        Projectile.rotation = Math.Clamp(Projectile.velocity.Y * .014f * Projectile.spriteDirection, -.7f, .7f);
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, new Vector3(.24f, .28f, .32f) * Projectile.Opacity);
    }
    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        float hit=0;
        return box.Intersects(target) || Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),
            Projectile.Center-Projectile.velocity,Projectile.Center,26,ref hit);
    }
    private void Fade()
    {
        if (Fading) return;
        Projectile.ai[0] = -1; Projectile.timeLeft = 36; Projectile.netUpdate = true; Projectile.friendly = false;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        Fade(); // No Kill: body, flapping and the silver trail persist throughout the exit.
        SilverAshVfx.BirdHit(target.Center);
        Projectile.velocity *= .7f;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        ChargedOperatorVfx.Trail(Projectile, new Color(165, 190, 215) * Projectile.Opacity, 16);
        using (var pass = new ChargedOperatorVfx.Pass(true))
        {
            Vector2 last = Projectile.Center; float length = 0;
            for (int i = 0; i < Projectile.oldPos.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero) break;
                Vector2 point = Projectile.oldPos[i] + Projectile.Size * .5f;
                float distance = Vector2.Distance(last, point);
                if (distance > 96 || (length += distance) > 260) break;
                float fade = 1 - length / 260;
                if (distance > .5f)
                {
                    ChargedOperatorVfx.Sprite("TrailFilament", (last + point) * .5f,
                        new Vector2(distance + 8, 22 * fade), new Color(165, 185, 210) * (.8f * fade * Projectile.Opacity), (last - point).ToRotation());
                    ChargedOperatorVfx.Line(last, point, new Color(210, 220, 235) * (.55f * fade * Projectile.Opacity), 1.5f * fade);
                }
                last = point;
            }
        }
        SilverAshVfx.DrawEagle(Projectile,1.1f);
        return false;
    }
}

// Teaching chapter 12: pooled vanilla PrettySparkle, reset every borrowed field,
// normalized opacity envelope plus an independent 0..60 shape envelope.
public sealed class LordLightingBolts : ModSystem
{
    private static ParticlePool<PrettySparkleParticle> pool;
    public override void Unload() => pool = null;
    internal static void Flight(Projectile projectile)
    {
        if (Main.dedServ || Main.gameMenu || projectile.numUpdates != 0 || !Main.rand.NextBool(4)) return;
        pool ??= new ParticlePool<PrettySparkleParticle>(128, () => new PrettySparkleParticle());
        var p = pool.RequestParticle();
        Vector2 axis = projectile.velocity.SafeNormalize(Vector2.UnitX);
        p.LocalPosition = projectile.Center - axis * 6 + axis.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-24, 24);
        p.Velocity = -axis * .4f; p.AccelerationPerFrame = Vector2.Zero;
        p.Rotation = axis.ToRotation(); p.RotationVelocity = p.RotationAcceleration = 0;
        p.Scale = new Vector2(.38f, .2f); p.ScaleVelocity = p.ScaleAcceleration = Vector2.Zero;
        p.ColorTint = new Color(205, 215, 245) * .8f; p.TimeToLive = 18;
        p.FadeInNormalizedTime = .04f; p.FadeOutNormalizedTime = .78f;
        p.FadeInEnd = 6; p.FadeOutStart = 18; p.FadeOutEnd = 60;
        p.DrawHorizontalAxis = true; p.DrawVerticalAxis = false; p.AdditiveAmount = .45f;
        Main.ParticleSystem_World_OverPlayers.Add(p);
    }
}
