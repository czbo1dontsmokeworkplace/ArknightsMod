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
        Configure<SwarmController>(DamageClass.Ranged, 49, 15, .5f);
        Item.ArmorPenetration = 40;
        Item.channel = true;
        Item.autoReuse = false;
    }
    public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        Projectile.NewProjectile(source, player.Center, Aim(player), type, damage, knockback, player.whoAmI);
        return false;
    }
}

public sealed class SwarmController : VectorAttack
{
    private const int Charge = 69, Burst = 21, Pairs = 8;
    private ref float Clock => ref Projectile.ai[0];
    private static readonly Color Mint = new(115,255,167);
    public override void SetDefaults() => Prepare(DamageClass.Ranged, 4, 150);
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.CCed || Owner.noItems ||
            Owner.HeldItem.type != ModContent.ItemType<SwarmHalo>() ||
            Local && !Owner.channel && Clock < Charge)
        { Projectile.Kill(); return; }
        Projectile.Center = Owner.MountedCenter;
        Projectile.timeLeft = 60;
        Owner.itemTime = Owner.itemAnimation = 2;
        if (Local && Clock < Charge)
        {
            Vector2 aim = (Main.MouseWorld - Owner.MountedCenter).SafeNormalize(Projectile.velocity);
            if (Clock == Charge - 1 || Clock % 5 == 0 && Vector2.Dot(Projectile.velocity, aim) < .998f)
            { Projectile.velocity = aim; Projectile.netUpdate = true; }
        }
        Owner.ChangeDir(Projectile.velocity.X < 0 ? -1 : 1);
        Clock++;
        if (Clock == 1) SoundEngine.PlaySound(SoundID.Item15 with {Pitch=.36f,Volume=.42f}, Projectile.Center);
        int elapsed = (int)Clock - Charge;
        if (elapsed >= 0 && elapsed % 3 == 0)
        {
            int pair = elapsed / 3;
            if (pair % 2 == 0) SoundEngine.PlaySound(SoundID.Item91 with {Volume=.52f,Pitch=.26f - pair * .04f}, Projectile.Center);
            if (Local) LaunchPair(pair);
        }
        if (elapsed >= Burst)
        {
            Clock = 0;
            if (Local) Projectile.netUpdate = true;
        }
    }

    private void LaunchPair(int pair)
    {
        // Eight mirrored pairs open across 240 degrees in 21 ticks.
        for (int side = -1; side <= 1; side += 2)
        {
            float angle = side * MathHelper.ToRadians(120 - pair * 16);
            Vector2 dir = Projectile.velocity.RotatedBy(angle);
            Vector2 from = Projectile.Center + dir * 21;
            int target = SwarmMissile.Choose(from, dir, Owner);
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), from, dir * 6.8f,
                ModContent.ProjectileType<SwarmMissile>(), Projectile.damage, Projectile.knockBack, Projectile.owner,
                target + 1, pair * side, 0);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 center = Projectile.Center;
        float progress = Clock < Charge ? Clock / Charge : 1 - (Clock - Charge) / Burst;
        float yaw = Projectile.velocity.ToRotation();
        for (int j = -1; j <= 1; j += 2)
        {
            Vector2 axis = (yaw + j * (1.45f + .38f * progress)).ToRotationVector2();
            OperatorStroke.Prism(center + axis * 23, center + axis * (29 + progress * 11), Mint, 3, progress);
        }
        if (!Local) return false;
        Vector2 c = Owner.Top + new Vector2(0,12);
        for (int i = 0; i < 32; i++)
        {
            float a = -MathHelper.PiOver2 - 1.03f + i * 2.06f / 32;
            Vector2 from = c + a.ToRotationVector2() * 44;
            Vector2 to = c + (a + .065f).ToRotationVector2() * 44;
            Vector2 delta = to - from;
            Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, from - Main.screenPosition, new Rectangle(0,0,1,1),
                new Color(10,23,31,235), delta.ToRotation(),new Vector2(0,.5f),new Vector2(delta.Length()+1,7),SpriteEffects.None);
            float fill = Math.Clamp(progress * 32 - i, 0, 1);
            OperatorStroke.Line(from, to, new Color(60,100,112), 3,.54f);
            OperatorStroke.Line(from, from+delta*fill,Clock < Charge ? Color.Lerp(Ice,Mint,progress) : Amber,
                i % 4 == 0 ? 5 : 3, .96f);
        }
        return false;
    }
}

public sealed class SwarmMissile : VectorAttack
{
    private static readonly Color[] Trails = [new(103,246,126), new(82,242,213), new(195,245,91)];
    private Color Tint => Trails[Projectile.identity % 3];
    private ref float Age => ref Projectile.ai[2];
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 19;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Prepare(DamageClass.Ranged, 12, 234);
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
        if (Age > 12 && n != null)
        {
            Vector2 delta = n.Center - Projectile.Center;
            float distance = delta.Length();
            Vector2 goal = delta + n.velocity * Math.Min(8, distance / 25);
            float turn = .055f + Math.Clamp((Age - 12) / 33,0,1) * .13f;
            float angle = dir.ToRotation().AngleTowards(goal.ToRotation(), distance < 47 ? .72f : turn);
            dir = angle.ToRotationVector2();
            float align = Math.Max(0,Vector2.Dot(dir,goal.SafeNormalize(dir)));
            speed = 4 + align * Math.Min(11,(Age - 12) * .23f);
        }
        else if (Age > 12) speed = Math.Min(11, speed + (Age - 12) * .09f);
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
