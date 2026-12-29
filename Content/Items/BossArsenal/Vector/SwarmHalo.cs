using System;
using ArknightsMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.BossArsenal.Vector.VectorEffects;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

public sealed class SwarmHalo : VectorWeapon
{
    public override void SetDefaults()
    {
        Item.damage = 206;
        Configure<SwarmController>(DamageClass.Ranged, 38, 1.5f);
        Item.width = 24;
        Item.height = 38;
        Item.ArmorPenetration = 40;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.UseSound = SoundID.Item1 with { Pitch = .18f, Volume = .62f };
        Item.shootSpeed = 13.5f;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        Vector2 start = player.MountedCenter;
        Vector2 delta = Main.MouseWorld - start;
        float range = Math.Min(delta.Length(), 672);
        int ticks = Math.Max(5, (int)MathF.Ceiling(range / Item.shootSpeed));
        // Gravity is applied before each step. Set the fuse for the cursor even if it is in midair.
        Vector2 launch = Aim(player) * (range / ticks)
            - Vector2.UnitY * (SwarmController.Gravity(ticks) * (ticks + 1) * .5f);
        Projectile.NewProjectile(source, start, launch, type, damage, knockback, player.whoAmI,
            ticks, 0, -SwarmController.Windup);
        return false;
    }
}

public sealed class SwarmController : VectorAttack
{
    internal const int Windup = 6;
    internal static float Gravity(float ticks) => .78f * Math.Min(1, 26f / ticks);
    private const int Count = 16, Radius = 83;
    private static readonly Color Mint = new(74, 255, 184);
    private float Flight => Projectile.ai[0];
    private ref float Burst => ref Projectile.ai[1];
    private ref float Age => ref Projectile.ai[2];

    public override void SetDefaults() => Prepare(DamageClass.Ranged, 18, 84);
    public override bool ShouldUpdatePosition() => Age > 0;
    public override bool? CanDamage() => Age > 0 && Burst <= 3 ? null : false;
    public override bool? Colliding(Rectangle box, Rectangle target) => Burst > 0
        ? Touches(target, Projectile.Center, Radius)
        : box.Intersects(target) || Crosses(target, Projectile.Center - Projectile.velocity, Projectile.Center, 15);

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Detonate();
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Detonate();

    private void Detonate()
    {
        if (Burst > 0) return;
        // The grenade and its blast share one immunity list, including the direct hit.
        Burst = 1;
        Projectile.velocity = Vector2.Zero;
        Projectile.tileCollide = false;
        if (!Local) return;
        Projectile.netUpdate = true;
        float phase = Main.rand.NextFloat(MathHelper.TwoPi);
        int type = ModContent.ProjectileType<SwarmMissile>();
        for (int i = 0; i < Count; ++i)
        {
            float angle = phase + i * MathHelper.TwoPi / Count + Main.rand.NextFloat(-.07f, .07f);
            Vector2 dir = angle.ToRotationVector2();
            Vector2 from = Projectile.Center + dir * 10;
            int target = SwarmMissile.Choose(from, dir, Owner);
            // Sixteen submunitions now fire every throw instead of once every 90 ticks.
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, dir * (i % 2 == 0 ? 7.6f : 5.8f),
                type, Math.Max(1, (int)(Projectile.damage * .39f)), Projectile.knockBack * .24f,
                Projectile.owner, target + 1, i % 2 == 0 ? 1 : -1);
        }
    }

    public override void AI()
    {
        if (++Age <= 0)
        {
            if (!Owner.active || Owner.dead || Owner.CCed || Owner.HeldItem.ModItem is not SwarmHalo)
            { Projectile.Kill(); return; }
            float t = 1 + Age/Windup;
            float angle = Owner.direction * (-2.24f + 1.74f*t*t) - MathHelper.PiOver2;
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle);
            Projectile.Center = Owner.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, angle);
            Projectile.rotation = angle + MathHelper.Pi;
            return;
        }
        if (Age == 1) Projectile.Center = Owner.MountedCenter;
        if (Burst == 0 && Age > Flight) Detonate();
        if (Burst == 0)
        {
            Projectile.tileCollide = true;
            Projectile.velocity.Y += Gravity(Flight);
            Projectile.rotation += .23f * (Projectile.velocity.X < 0 ? -1 : 1);
            if (!Main.dedServ && Flight - Age < 10)
                Lighting.AddLight(Projectile.Center, .07f, .45f, .28f);
            return;
        }
        Projectile.tileCollide = false;
        Projectile.velocity = Vector2.Zero;
        if (!Main.dedServ && Projectile.localAI[0] == 0)
        {
            Projectile.localAI[0] = 1;
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .57f, Pitch = .23f }, Projectile.Center);
            SoundEngine.PlaySound(SoundID.Item91 with { Volume = .46f, Pitch = .25f }, Projectile.Center);
            OperatorStroke.Flash(Projectile.Center, Mint, 38);
        }
        if (++Burst > 17) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 c = Projectile.Center;
        if (Burst <= 0)
        {
            var tex = TextureAssets.Item[ModContent.ItemType<SwarmHalo>()].Value;
            for (int i = 0; Age > 0 && i < 3; i++)
            {
                Vector2 tail = c - Projectile.velocity * (.58f * i);
                OperatorStroke.Line(tail, tail - Projectile.velocity * .49f, Mint, 4-i, .65f-i*.19f);
            }
            Main.EntitySpriteDraw(tex, c-Main.screenPosition, null, Color.Lerp(lightColor, Color.White, .75f),
                Projectile.rotation, tex.Size()*.5f, .73f, SpriteEffects.None);
            return false;
        }

        float fade = 1 - Burst/18f;
        float r = Radius * (1 - fade*fade*fade);
        OperatorStroke.Ring(c, r, Mint, fade);
        OperatorStroke.Ring(c, r*.7f, White, fade*.71f, .56f);
        for (int i = 0; i < 12; ++i)
        {
            Vector2 d = (i*MathHelper.Pi/6 + Projectile.rotation).ToRotationVector2();
            OperatorStroke.Prism(c+d*r*.42f, c+d*r*(i%2==0 ? 1.19f : .84f),
                i%3==0 ? Amber : Mint, 6*fade, fade*fade);
        }
        return false;
    }
}

public sealed class SwarmMissile : VectorAttack
{
    private static readonly Color[] Trails = [new(103,246,126), new(82,242,213), new(195,245,91)];
    private Color Tint => Trails[(Projectile.identity & int.MaxValue) % 3];
    private ref float Age => ref Projectile.ai[2];
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 19;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Prepare(DamageClass.Ranged, 12, 160);
        Projectile.extraUpdates = 1;
        Projectile.penetrate = 1;
    }

    internal static int Choose(Vector2 from, Vector2 dir, Player owner)
    {
        int target = -1;
        float best = 2000;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || n.DistanceSQ(from) > 1050 * 1050 || n.DistanceSQ(owner.Center) > 1350 * 1350) continue;
            Vector2 delta = n.Center - from;
            float score = delta.Length() - 185 * Vector2.Dot(dir,delta.SafeNormalize(dir));
            if (score < best) { best = score; target = n.whoAmI; }
        }
        return target;
    }

    // First fan out of the casing, then arm and curve back towards the target.
    public override bool? CanDamage() => Age < 12 ? false : null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle target) =>
        Crosses(target, Projectile.Center - Projectile.velocity, Projectile.Center, 13);
    public override void AI()
    {
        Age++;
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        int index = (int)Projectile.ai[0] - 1;
        NPC n = index >= 0 && index < Main.maxNPCs && Main.npc[index].CanBeChasedBy() ? Main.npc[index] : null;
        if (n == null && Local && Age % 10 == 0)
        {
            int next = Choose(Projectile.Center,dir,Owner) + 1;
            if (next != Projectile.ai[0]) { Projectile.ai[0] = next; Projectile.netUpdate = true; }
        }
        float speed = 7 - Math.Min(1,Age / 16) * 2.8f;
        if (Age <= 12)
        {
            speed *= Projectile.ai[1] > 0 ? 1.14f : .86f;
            dir = dir.RotatedBy(.026f * Projectile.ai[1]);
        }
        else if (n != null)
        {
            Vector2 delta = n.Center - Projectile.Center;
            float distance = delta.Length();
            Vector2 goal = delta + n.velocity * Math.Min(8, distance / 25);
            float turn = .16f + Math.Clamp((Age - 12) / 30,0,1) * .12f;
            float angle = dir.ToRotation().AngleTowards(goal.ToRotation(), distance < 47 ? .72f : turn);
            dir = angle.ToRotationVector2();
            float align = Math.Max(0,Vector2.Dot(dir,goal.SafeNormalize(dir)));
            speed = 4 + align * Math.Min(11,(Age - 12) * .23f);
        }
        else speed = Math.Min(11, speed + (Age - 12) * .09f);
        Projectile.velocity = dir * speed;
        if (!Main.dedServ && Projectile.numUpdates == 0) Lighting.AddLight(Projectile.Center,Tint.ToVector3() * .24f);
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ || timeLeft == 0) return;
        SoundEngine.PlaySound(SoundID.Item10 with {Pitch=.44f,Volume=.27f,MaxInstances=3},Projectile.Center);
        for (int i = 0; i < 8; i++)
        {
            Vector2 v = (i * MathHelper.PiOver4 + Projectile.identity).ToRotationVector2() * Main.rand.NextFloat(1.7f,5.5f);
            Dust dust = Dust.NewDustPerfect(Projectile.Center,DustID.TintableDustLighted,v,0,
                i % 2 == 0 ? Tint : Amber,1.28f);
            dust.noGravity = true;
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 prev = Projectile.Center;
        int count = Math.Min((int)Age, Projectile.oldPos.Length);
        for (int j = 0; j < count; ++j)
        {
            if (Projectile.oldPos[j] == Vector2.Zero) break;
            Vector2 p = Projectile.oldPos[j] + Projectile.Size * .5f;
            float k = 1 - (float)j / count;
            OperatorStroke.Line(prev,p,Tint,8*k,.28f*k);
            OperatorStroke.Line(prev,p,Tint,3.1f*k,.87f*k);
            if (j < 5) OperatorStroke.Line(prev,p,White,1.3f,k);
            prev = p;
        }
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        OperatorStroke.Prism(Projectile.Center - axis*9,Projectile.Center + axis*6,Amber,3.4f,1);
        return false;
    }
}
