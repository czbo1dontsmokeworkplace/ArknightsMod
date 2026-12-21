using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Necrass;

public abstract class NecrassAttack : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        // 护甲召唤伤害不套用法杖的精英天赋。
        if (Projectile.DamageType != DamageClass.Magic) return;
        if (NecrassCourt.Find(Projectile.owner)?.ModProjectile is NecrassCourt court && court.Elite >= 2
            && target.life < target.lifeMax * .5f) modifiers.SourceDamage *= 1.4f;
    }
}

public sealed class NecrassSoulBolt : NecrassAttack
{
    private float particleDistance;
    private float lingeringDistance;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 36;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 1; Projectile.timeLeft = 180;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override void AI()
    {
        // Mode 2 belongs only to the staff's normal attack; servant bolts retain their original AI.
        if (Projectile.ai[0] == 2)
        {
            NormalAttackAI();
            return;
        }
        if (Projectile.localAI[0]++ == 0 && Projectile.ai[0] == 1) Projectile.penetrate = 3;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Projectile.localAI[0] > 10)
        {
            NPC npc = NecrassCourt.Target(Projectile.Center, 450, Main.player[Projectile.owner]);
            if (npc != null)
            {
                Vector2 wanted = (npc.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * (Projectile.ai[0] == 1 ? 15 : 13);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, .055f);
            }
        }
        if (!Main.dedServ)
        {
            DepositWake();
            Lighting.AddLight(Projectile.Center, .32f, .08f, .48f);
            if (Projectile.localAI[0] % 3 == 0) NecrassVisuals.Embers(Projectile.Center, 1, .8f);
        }
    }
    private void NormalAttackAI()
    {
        if (Projectile.localAI[0] == 0)
        {
            // 20 updates per frame lowers overall travel speed by about 31% from 29.
            Projectile.extraUpdates = 19;
            Projectile.timeLeft = 248;
        }
        float age = Projectile.localAI[0]++;
        // Keep the cast direction and decorative wave; normal attacks never acquire or steer toward targets.
        float speed = MathHelper.Lerp(2.4f, 6f, MathHelper.Clamp(age / 76f, 0, 1));
        float wave = MathF.Sin(age * MathHelper.TwoPi / 69f + Projectile.ai[2]) * .20f
            * (1 - .65f * MathHelper.Clamp(age / 166f, 0, 1));
        Projectile.velocity = (Projectile.ai[1] + wave).ToRotationVector2() * speed;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Main.dedServ) return;
        DepositWake();
        particleDistance += speed;
        if (particleDistance >= 30)
        {
            particleDistance -= 30;
            NecrassVisuals.SoulHelix(Projectile, age * .1885f + Projectile.ai[2]);
        }
        if ((int)age % 17 == 0)
        {
            Lighting.AddLight(Projectile.Center, .32f, .08f, .48f);
            NecrassVisuals.SoulAsh(Projectile.Center, Projectile.velocity);
        }
    }
    private void DepositWake()
    {
        // Count world distance, not AI calls: mode 2 runs twenty sub-updates per frame.
        lingeringDistance+=Projectile.velocity.Length();
        if(lingeringDistance<22)return;
        lingeringDistance%=22;
        NecrassVisuals.LingeringWake(Projectile.Center,Projectile.velocity);
    }
    public override void OnKill(int timeLeft)
    {
        if (Projectile.ai[0] == 2) NecrassVisuals.SoulAsh(Projectile.Center, Projectile.velocity, 4);
        else NecrassVisuals.Embers(Projectile.Center, 12, 3);
        if (NecrassCourt.Authority) NecrassImpact.Spawn(Projectile, Projectile.Center, Vector2.Zero, 0, 3, 40);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        NecrassVisuals.Bolt(Projectile);
        return false;
    }
}

public sealed class NecrassImpact : NecrassAttack
{
    // ai[2] 的非负值用于指定 NPC；-2 表示来自护甲仆役，需同步为召唤伤害。
    private const int ArmorServantSource = -2;
    private int age;
    private int Mode => (int)Projectile.ai[0];
    private float Radius => Math.Clamp(Projectile.ai[1], 8, 400);
    internal static void Spawn(Projectile source, Vector2 center, Vector2 direction, int damage, int mode, float radius, int target = -1)
    {
        if (!NecrassCourt.Authority) return;
        Projectile.NewProjectile(source.GetSource_FromThis(), center, direction, ModContent.ProjectileType<NecrassImpact>(),
            damage, source.knockBack, source.owner, mode, radius,
            source.ModProjectile is NecrassServant { ArmorServant: true } ? ArmorServantSource : target);
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.friendly = true; Projectile.DamageType = DamageClass.Magic;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.penetrate = -1; Projectile.timeLeft = 32;
        Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => age <= 6 && Projectile.damage > 0 ? null : false;
    public override bool? CanHitNPC(NPC target)
        => Mode == 4 && target.whoAmI != (int)Projectile.ai[2] ? false : null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Mode == 1) return new Rectangle((int)Projectile.Center.X-320,(int)Projectile.Center.Y-240,640,480).Intersects(targetHitbox);
        if (!Collision.CanHitLine(Projectile.Center, 1, 1, targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height)) return false;
        if (Mode == 2)
        {
            float collision = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center,
                Projectile.Center + Projectile.velocity.SafeNormalize(Vector2.UnitX) * Radius, 46, ref collision);
        }
        Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(nearest, Projectile.Center) <= Radius * Radius;
    }
    public override void AI()
    {
        if ((int)Projectile.ai[2] == ArmorServantSource) Projectile.DamageType = DamageClass.Summon;
        age++;
        if (age == 1)
        {
            NecrassVisuals.Embers(Projectile.Center, Mode == 1 ? 44 : Mode == 4 ? 5 : 18, Mode == 1 ? 7 : 3);
            if (Mode is 0 or 1 or 2 or 5)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Volume = Mode == 1 ? .48f : .18f,
                    Pitch = Mode == 2 ? .3f : -.65f, MaxInstances = 4 }, Projectile.Center);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Mode == 1)
        {
            float t=Math.Clamp(age/32f,0,1);
            OperatorAreaPulse.Paint(Projectile.Center, t, false);
            float spread=225f*(1-(1-t)*(1-t));
            float light=MathF.Sin(MathF.PI*t);
            Vector2 pos=Projectile.Center;
            for (int i=0;i<5;i++)
            {
                float angle=MathHelper.TwoPi*i/5+t*1.3f;
                CombatLight.Arc(pos,angle,spread,spread,-.55f,1.06f,9,NecrassVisuals.Violet,light*.84f,12);
                Vector2 needle=pos+angle.ToRotationVector2()*spread;
                CombatLight.Spot(needle,15,45+spread*.33f,angle+.65f,NecrassVisuals.Violet,light);
                CombatLight.Glint(needle,angle,26,Color.Plum,light);
            }
            NecrassVisuals.Seal(pos,spread*.72f,-t*2,light*.76f);
        }
        else NecrassVisuals.Impact(Projectile.Center, Projectile.velocity, age / 32f, Radius, Mode);
        return false;
    }
}

public sealed class NecrassSleep : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    private int age;
    private NPC Target => (int)Projectile.ai[0] >= 0 && (int)Projectile.ai[0] < Main.maxNPCs ? Main.npc[(int)Projectile.ai[0]] : null;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2; Projectile.timeLeft = 780;
        Projectile.tileCollide = false; Projectile.ignoreWater = true; Projectile.netImportant = true;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        NPC target = Target;
        if (target == null || !target.active || target.friendly || NecrassCourt.Find(Projectile.owner) == null
            || NecrassCourt.Find(Projectile.owner).ai[0] != 1)
        { Projectile.Kill(); return; }
        Projectile.Center = target.Center;
        target.GetGlobalNPC<NecrassSleepState>().SleepTime = 2;
        if (++age % 30 == 0 && NecrassCourt.Authority)
            NecrassImpact.Spawn(Projectile, target.Center, Vector2.Zero, Projectile.damage, 4,
                Math.Max(target.width, target.height) * .5f + 10, target.whoAmI);
        if (!Main.dedServ && age % 8 == 0) NecrassVisuals.Embers(target.Center, 2, 1.2f);
        if (age >= Math.Clamp((int)Projectile.ai[1], 60, 900)) Projectile.Kill();
    }
    internal static bool HasBrand(NPC target, int owner)
    {
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == owner && p.ModProjectile is NecrassSleep && (int)p.ai[0] == target.whoAmI) return true;
        return false;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        NPC target = Target;
        if (target == null) return false;
        float pulse = .65f + .2f * MathF.Sin(age * .07f);
        NecrassVisuals.Seal(Projectile.Center, Math.Min(85, target.width * .55f + 22), age * -.025f, pulse);
        NecrassVisuals.Crown(target.Top + new Vector2(0, -18), 18, age * .015f, pulse, 3);
        return false;
    }
}

public sealed class NecrassSleepState : GlobalNPC
{
    public override bool InstancePerEntity => true;
    internal int SleepTime;
    public override void ResetEffects(NPC npc) { if (SleepTime > 0) SleepTime--; }
    public override bool PreAI(NPC npc)
    {
        // 沉睡只控制可击退的普通敌人；首领和多节生物仍承受灼烧，不冻结其 AI。
        if (SleepTime <= 0 || npc.boss || npc.realLife >= 0 || npc.knockBackResist <= 0 || npc.friendly) return true;
        npc.velocity = Vector2.Zero;
        return false;
    }
}
