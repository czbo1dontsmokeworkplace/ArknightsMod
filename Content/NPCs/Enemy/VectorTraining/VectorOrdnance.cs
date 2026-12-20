using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

// The floor sample is locked before the warning. Rendering and collision share
// exactly the same position, including when a player moves to another platform.
public sealed partial class VectorOrdnance : ModProjectile
{
    internal int Serial { get; private set; }
    private VectorKind Kind => (VectorKind)(int)Projectile.ai[0];
    private int OwnerSlot => (int)Projectile.ai[1];
    private int Delay => (int)Projectile.ai[2];
    private int age;
    private int Run => age - Delay;
    private Vector2 floor;
    private float travel;
    private bool Heavy => Kind is VectorKind.Landing or VectorKind.Heavy;
    private int Fall => Kind == VectorKind.Bolt ? 11 : Kind == VectorKind.Heavy ? 28 : 19;
    private int End => Kind switch {
        VectorKind.Stake => 184, VectorKind.Sweep => 77, VectorKind.Wave => 71,
        VectorKind.Row => 30, VectorKind.Bolt => 42, _ => 52
    };
    private float Length => Kind switch {
        VectorKind.Heavy => 348, VectorKind.Sweep => 175, VectorKind.Row => 172,
        VectorKind.Bolt => 164, _ => 224
    };
    private float Width => Kind switch {
        VectorKind.Heavy => 115, VectorKind.Sweep => 66, VectorKind.Row => 52, _ => 68
    };
    private float Radius => Kind switch {
        VectorKind.Landing => 145, VectorKind.Heavy => 158, VectorKind.Row => 43,
        VectorKind.Twin => 85, VectorKind.Bolt => 96, _ => 74
    };
    private float Tilt => Kind == VectorKind.Bolt ? MathF.Atan2(travel, 492) : 0f;
    private RosmontisTrial Owner => Main.npc.IndexInRange(OwnerSlot) &&
        Main.npc[OwnerSlot].ModNPC is RosmontisTrial b && b.Active && b.Serial == Serial ? b : null;
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1700;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.netImportant = true;
        Projectile.hide = false;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }
    internal void Init(int owner, Vector2 target, float distance)
    {
        Serial = owner;
        floor = target;
        travel = distance;
        age = -1;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Serial); w.WriteVector2(floor); w.Write(travel); w.Write(age);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Serial = r.ReadInt32(); floor = r.ReadVector2(); travel = r.ReadSingle(); age = r.ReadInt32();
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanCutTiles() => false;
    private float Progress => MathHelper.Clamp((Run + Fall) / (float)Fall, 0, 1);
    private Vector2 Tip
    {
        get
        {
            float t = Progress;
            float height = Kind == VectorKind.Bolt ? 492 : Kind == VectorKind.Heavy ? 760 : 633;
            return floor + new Vector2(Kind == VectorKind.Bolt ? travel : 0, -height) * (1 - t * t)
                + Vector2.UnitY * (Run >= 0 ? 15 + 10 * MathF.Sin(Run * .55f) * MathF.Exp(-Run * .15f) : 0);
        }
    }
    private bool Detonating => Kind == VectorKind.Stake && Run is >= 52 and < 155 && (Run - 52) % 48 < 7;
    private Vector2 Burst => floor - new Vector2(0, 166);
    private bool Aftershock => Kind is VectorKind.Twin or VectorKind.Bolt or VectorKind.Heavy && Run is >= 20 and < 27;
    private bool ActiveHit => Kind switch
    {
        VectorKind.Sweep => Run is >= 0 and < 66,
        VectorKind.Wave => Run is >= 2 and < 66,
        VectorKind.Landing => Run is >= 0 and < 9,
        _ => Run >= -Fall && Run < 7 || Aftershock || Detonating
    };
    public override bool? CanDamage() => Owner != null && ActiveHit ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle target)
    {
        if (!ActiveHit || Owner == null) return false;
        if (Kind == VectorKind.Wave)
            return Utils.CenteredRectangle(Projectile.Center - new Vector2(0, 25), new Vector2(58, 61)).Intersects(target);
        if (Kind == VectorKind.Sweep)
            return Utils.CenteredRectangle(Projectile.Center - Vector2.UnitY * Length * .5f, new Vector2(Width, Length)).Intersects(target);
        if (Detonating)
            return Vector2.DistanceSquared(Burst, Vector2.Clamp(Burst, target.TopLeft(), target.BottomRight())) <= 116 * 116;
        if (Run >= 0)
        {
            float r = Aftershock ? Radius * 1.32f : Radius;
            return Utils.CenteredRectangle(floor - Vector2.UnitY * r * .4f, new Vector2(r * 2, r + 12)).Intersects(target);
        }
        Vector2 tip = Tip;
        float d = 0;
        Vector2 axis = Vector2.UnitY.RotatedBy(Tilt);
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(),
            tip - axis * (Length - 8), tip, Width * .88f, ref d);
    }
    public override void AI()
    {
        RosmontisTrial owner = Owner;
        if (owner == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        age++;
        if (Run >= End) { Projectile.Kill(); return; }
        if (Kind is VectorKind.Sweep or VectorKind.Wave)
        {
            float t = Math.Clamp(Run / 66f, 0, 1);
            float distance = Kind == VectorKind.Sweep ? travel * (.38f * t + .62f * RosmontisTrial.Smooth(t)) :
                travel * (72 + 1150 * t * (1.2f - .2f * t));
            float x = floor.X + distance;
            if (owner.FindSupport(x, Projectile.Center.Y - 26, Projectile.Center.Y + 46, out var next))
                Projectile.Center = next;
            else if (Run > 0)
            {
                // A missing platform ends the travelling fault. Never jump a gap
                // to an unrelated floor or project an invisible wall into the air.
                Projectile.Kill();
                return;
            }
        }
        else if (Kind != VectorKind.Landing)
            Projectile.Center = Tip - Vector2.UnitY.RotatedBy(Tilt) * (Length * .5f);
        if (Main.netMode != NetmodeID.MultiplayerClient && Run >= 0)
        {
            if (Run == 0 && Heavy) owner.Quake(floor);
            owner.Fracture(this, Kind, Run, floor, travel);
        }
        if (!Main.dedServ) ImpactEffects();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Owner != null && age >= 0) Draw(Main.spriteBatch);
        return false;
    }
}
