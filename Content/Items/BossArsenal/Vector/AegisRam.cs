using System;
using System.IO;
using ArknightsMod.Common.VisualEffects;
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

public sealed class AegisRam : VectorWeapon
{
    public override void SetDefaults()
    {
        Item.damage = 368;
        Configure<RamThrust>(DamageClass.Melee, 17, 5);
    }
    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player) =>
        player.altFunctionUse == 2 ? player.GetModPlayer<RamGuard>().Recovery == 0
            : player.ownedProjectileCounts[Item.shoot] == 0;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        var guard = player.GetModPlayer<RamGuard>();
        bool brace = player.altFunctionUse == 2;
        bool counter = !brace && guard.Stored > 0;
        if (brace) guard.Begin();
        if (counter) guard.Stored = 0;
        Projectile.NewProjectile(source, player.MountedCenter, Aim(player), type,
            counter ? damage * 3 : damage, knockback, player.whoAmI, brace ? 1 : counter ? 2 : 0);
        return false;
    }
}

public sealed class RamGuard : ModPlayer
{
    internal int Recovery, Stored;
    private int guard;
    internal void Begin()
    {
        guard = Player.itemAnimationMax;
        Recovery = 90;
        SoundEngine.PlaySound(SoundID.Item37, Player.Center);
    }
    public override void UpdateDead() => Recovery = Stored = guard = 0;
    public override void PostUpdate()
    {
        if (Recovery > 0) Recovery--;
        if (Stored > 0) Stored--;
        if (guard > 0) guard--;
        if (Player.HeldItem.type != ModContent.ItemType<AegisRam>()) guard = Stored = 0;
    }
    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (guard <= 0 || Player.HeldItem.type != ModContent.ItemType<AegisRam>()) return;
        modifiers.FinalDamage *= .4f;
    }
    public override void OnHurt(Player.HurtInfo info)
    {
        if (guard <= 0 || Player.HeldItem.type != ModContent.ItemType<AegisRam>()) return;
        guard = 0;
        Stored = 180;
        OperatorStroke.Flash(Player.Center, Amber, 36);
    }
}

public sealed class RamThrust : VectorAttack
{
    private enum Stage { DrawBack, Launch, Lock, Recall }
    private bool Braced => Projectile.ai[0] == 1;
    private bool Counter => Projectile.ai[0] == 2;
    private ref float Clock => ref Projectile.ai[2];
    private Stage Phase => (Stage)(int)Projectile.ai[1];
    private int host = -1, hostType, guardFrames;
    private Vector2 socket, last;
    private Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX * Owner.direction);
    private int Windup => Math.Clamp(guardFrames / 4, 2, 6);
    private const int Fire = 5;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 540;
    public override void SetDefaults() => Prepare(DamageClass.Melee, 22, 125);
    public override void OnSpawn(IEntitySource source)
    {
        guardFrames = Math.Max(1, Owner.itemAnimationMax);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)guardFrames);
        writer.Write((short)host);
        writer.Write(hostType);
        writer.Write(socket.X);
        writer.Write(socket.Y);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        guardFrames = reader.ReadInt16();
        host = reader.ReadInt16();
        hostType = reader.ReadInt32();
        socket = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        last = Projectile.Center;
    }

    private void Enter(Stage next)
    {
        Projectile.ai[1] = (int)next;
        Clock = 0;
        if (Local) Projectile.netUpdate = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => !Braced && (Phase == Stage.Launch ||
        Phase == Stage.Lock && Clock >= Fire && Clock < Fire+3) ? null : false;
    public override bool? Colliding(Rectangle box, Rectangle target)
    {
        if (Phase == Stage.Launch)
            return box.Intersects(target) || Crosses(target, last, Projectile.Center+Axis*12, Counter ? 40 : 29);
        if (Phase != Stage.Lock || Clock < Fire || Clock >= Fire+3) return false;
        Vector2 at = Projectile.Center;
        return Touches(target, at, Counter ? 69 : 44)
            || Crosses(target, at, at+Axis*(Counter ? 209 : 141), Counter ? 81 : 54);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.HitDirectionOverride = Axis.X < 0 ? -1 : 1;
        if (Phase == Stage.Lock)
        {
            modifiers.SourceDamage *= .58f;
            modifiers.Knockback *= Counter ? 2.4f : 1.65f;
        }
        else modifiers.Knockback *= .16f;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Phase != Stage.Launch) return;
        host = target.whoAmI;
        hostType = target.type;
        Vector2 contact = target.Hitbox.ClosestPointInRect(Projectile.Center);
        socket = (contact-target.Center).RotatedBy(-target.rotation);
        Projectile.Center = contact;
        Enter(Stage.Lock);
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.noItems || Owner.CCed ||
            Owner.HeldItem.ModItem is not AegisRam)
        { Projectile.Kill(); return; }
        ++Clock;
        Vector2 axis = Axis, hand = Owner.MountedCenter;
        if (Phase == Stage.DrawBack || Phase == Stage.Launch && Clock <= 4)
        {
            Owner.heldProj = Projectile.whoAmI;
            Grip(Owner, axis.X < 0 ? -1 : 1, axis.ToRotation());
        }
        if (Braced)
        {
            Projectile.Center = hand+axis*20;
            if (Clock >= guardFrames) Projectile.Kill();
            return;
        }
        switch (Phase)
        {
            case Stage.DrawBack:
                Projectile.Center = hand+axis*(13-16*Clock/Windup);
                if (Clock < Windup) return;
                last = Projectile.Center;
                Enter(Stage.Launch);
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item61 with { Pitch = -.42f }, hand);
                break;
            case Stage.Launch:
                Fly();
                break;
            case Stage.Lock:
                if (Main.npc.IndexInRange(host))
                {
                    NPC n = Main.npc[host];
                    if (n.active && n.type == hostType)
                        Projectile.Center = n.Center + socket.RotatedBy(n.rotation);
                    else host = -1;
                }
                if (Clock == 1) Impact(Projectile.Center, .63f);
                if (Clock == Fire)
                {
                    // A short compression pause, then a single independent piston stroke.
                    Array.Clear(Projectile.localNPCImmunity);
                    Impact(Projectile.Center, Counter ? 1.55f : 1f);
                    if (!Main.dedServ) OperatorStroke.Flash(Projectile.Center, Amber, Counter ? 57 : 34);
                }
                if (Clock >= Fire+7) Enter(Stage.Recall);
                break;
            case Stage.Recall:
                Vector2 delta = hand-Projectile.Center;
                float speed = Math.Min(72, 18+Clock*6);
                if (delta.LengthSquared() <= speed*speed || Clock > 23)
                { Projectile.Kill(); return; }
                float bend = (Projectile.identity%2 == 0 ? 1 : -1)*Math.Max(0, .38f-Clock*.044f);
                Projectile.velocity = delta.SafeNormalize(-axis).RotatedBy(bend);
                Projectile.Center += Axis*speed;
                break;
        }
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, (Counter ? Amber : Ice).ToVector3()*.36f);
    }

    private void Fly()
    {
        Vector2 c = Projectile.Center, axis = Axis;
        // Only correct a slight miss in front of the fist. Never reverse on a target behind it.
        if (Local && Clock >= 2 && Clock <= 11)
        {
            float nearest = 265*265;
            Vector2 desired = axis;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || n.DistanceSQ(c) >= nearest) continue;
                Vector2 dir = (n.Center-c).SafeNormalize(axis);
                if (Vector2.Dot(axis,dir) < .945f || !Collision.CanHitLine(c,1,1,n.position,n.width,n.height)) continue;
                nearest = n.DistanceSQ(c);
                desired = dir;
            }
            if (Vector2.Dot(desired,axis) < .9998f)
            {
                float heading = axis.ToRotation().AngleTowards(desired.ToRotation(), .065f);
                Projectile.velocity = axis = heading.ToRotationVector2();
                Projectile.netUpdate = true;
            }
        }
        last = c;
        float t = Math.Min(1, Clock/5);
        Vector2 advance = axis * (15+23*t*(2-t));
        Vector2 moved = Collision.TileCollision(c-new Vector2(6),advance,12,12,true,true);
        Projectile.Center += moved;
        if ((advance-moved).LengthSquared() > .01f)
        {
            // A wall is a stop, not a target to burrow through.
            Enter(Stage.Recall);
            Impact(Projectile.Center, .58f);
        }
        else if (Clock >= 15) Enter(Stage.Recall);
    }

    private void DrawStroke(Vector2 c, Vector2 d, Vector2 normal)
    {
        float t = (Clock-Fire)/7f;
        float power = Counter ? 1.46f : 1;
        if (t < 0)
        {
            for (int k=0; k<3; k++)
            {
                Vector2 p = c-d*(14+k*12*(1-Clock/Fire));
                OperatorStroke.Line(p-normal*14,p+normal*14,Amber,4, .81f);
            }
            ShpcEnergyVisuals.Bloom(c, new Vector2(54)*Clock/Fire, Amber);
            return;
        }
        float f = 1-t;
        // The flash reaches the entire damage zone on the first impact frame.
        Vector2 end = c+d*((1-.56f*f*f*f)*145*power);
        ShpcEnergyVisuals.Bloom(c+d*(73*power), new Vector2(300,56)*power*f, Ice*(f*f), d.ToRotation());
        OperatorStroke.Line(c, c+d*(145*power), White, 6*power, f*f*f);
        ShpcEnergyVisuals.Bloom(c, new Vector2(180,86)*power*f, Amber*f, d.ToRotation());
        OperatorStroke.Prism(c-d*20,end,Amber,18*f*power,f);
        for (int side=-1; side<=1; side+=2)
        {
            Vector2 offset = normal * (22*power*side);
            OperatorStroke.Line(c+offset*.3f,end+offset,Ice,8*f,.65f*f);
            OperatorStroke.Line(end+offset,end+d*16*power,White,4*f,f);
            for (int k=0; k<5; ++k)
            {
                Vector2 ray = d.RotatedBy(side*(.18f + k*.19f));
                float r = (1-f*f)*(106-9*k)*power;
                OperatorStroke.Line(c+ray*r*.43f,c+ray*r,k%2==0 ? Amber : Ice,4*f,f);
            }
        }
        Crescent(end-d*54, d.ToRotation(), 62*power, .84f, f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 d = Axis, n = new(-d.Y,d.X), c = Projectile.Center;
        Color glow = Counter || Owner.GetModPlayer<RamGuard>().Stored > 0 ? Amber : Ice;
        if (Braced)
        {
            Crescent(Owner.MountedCenter,d.ToRotation(),41,1.29f,1);
            Crescent(Owner.MountedCenter,d.ToRotation(),48,.92f,.62f);
        }
        else if (Phase == Stage.Lock) DrawStroke(c,d,n);
        else if (Phase == Stage.Launch || Phase == Stage.Recall)
        {
            float length = Math.Min(1,Clock/3)*(Phase==Stage.Recall ? 63 : 111);
            ShpcEnergyVisuals.Bloom(c-d*16,new Vector2(66,34),glow*.79f,d.ToRotation());
            for (int j=-1; j<=1; ++j)
            {
                Vector2 nozzle = c-d*9+n*j*6;
                OperatorStroke.Prism(nozzle,nozzle-d*length*(j==0 ? 1 : .62f),glow,j==0 ? 5 : 3,.86f);
            }
            if (Phase==Stage.Launch) Crescent(c-d*51,d.ToRotation(),60,.69f,.81f);
        }
        var tex = TextureAssets.Item[ModContent.ItemType<AegisRam>()].Value;
        Vector2 face = Phase==Stage.Recall ? -d : d;
        bool left = face.X<0;
        float squeeze = Phase==Stage.Lock ? 1-Math.Min(1,Math.Abs(Clock-Fire)/4) : 0;
        float scale = (Counter ? 1.35f : 1.06f) * (1+.14f*squeeze);
        Main.EntitySpriteDraw(tex,c-Main.screenPosition,null,Color.White,
            face.ToRotation()+(left ? -1 : 1)*MathHelper.PiOver4,tex.Size()*.5f,
            scale,left ? SpriteEffects.FlipVertically : SpriteEffects.None);
        return false;
    }
}
