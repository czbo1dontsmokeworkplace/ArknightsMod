using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Guard.Talulah;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

public sealed class TalulahChannel : ModProjectile
{
    internal const int Interval = 80;
    internal const int OverloadInterval = 60;
    internal const int LaneSpacing = 96;
    private const float CinderDamageMultiplier = 1f;
    private int age;
    private int lastWave;
    private int facing;
    private bool announced;
    private Vector2 grip;
    private Player Owner => Main.player[Projectile.owner];
    private bool Overload => IsOverload(age, Projectile.ai[0]);
    public override string Texture => TalulahVisuals.BladeTexture;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.netImportant = true;
        Projectile.timeLeft = 7200;
    }

    internal static bool IsOverload(int ticks, float duration) => ticks >= duration * .5f;
    internal static int LaneCount(bool overload) => overload ? 13 : 5;

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        Player player = Owner;
        bool owned = Projectile.owner == Main.myPlayer;
        if (!player.active || player.dead || player.HeldItem.ModItem is not TalulahSword
            || (owned && !player.GetModPlayer<TalulahCombatPlayer>().CoronaActive))
        {
            Projectile.Kill();
            return;
        }

        age = owned ? player.GetModPlayer<WeaponPlayer>().SkillTimer : age + 1;
        if (age >= Projectile.ai[0])
        {
            Projectile.Kill();
            return;
        }

        Projectile.Center = player.MountedCenter;
        Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX * player.direction);
        if (owned)
        {
            Vector2 delta = Main.MouseWorld - Projectile.Center;
            if (delta.LengthSquared() > .01f)
                forward = MathF.Abs(delta.X) >= MathF.Abs(delta.Y)
                    ? Vector2.UnitX * Math.Sign(delta.X) : Vector2.UnitY * Math.Sign(delta.Y);
            if (Vector2.DistanceSquared(forward, Projectile.velocity) > .0009f)
            {
                Projectile.velocity = forward;
                Projectile.netUpdate = true;
            }
        }

        facing = MathF.Abs(forward.X) > .02f ? Math.Sign(forward.X) : player.direction;
        Projectile.rotation = forward.ToRotation();
        player.ChangeDir(facing);
        player.heldProj = Projectile.whoAmI;
        player.itemRotation = Projectile.rotation + (facing < 0 ? MathHelper.Pi : 0f);
        float armAngle = Projectile.rotation - MathHelper.PiOver2;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armAngle);
        grip = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armAngle)
            + new Vector2(0f, player.gfxOffY);

        if (Overload && !announced)
        {
            announced = true;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.DD2_BetsyFireballShot with { Volume = .59f, Pitch = -.36f }, Projectile.Center);
            if (owned)
                Projectile.netUpdate = true;
        }

        if (owned && age - lastWave >= (Overload ? OverloadInterval : Interval))
        {
            lastWave = age;
            EmitWave(forward);
        }
    }

    private void EmitWave(Vector2 forward)
    {
        bool overload = Overload;
        int halfRows = LaneCount(overload) / 2;
        Vector2 normal = new(-forward.Y, forward.X);
        Vector2 launchCenter = FindLaunchCenter(Projectile.Center, forward, normal, halfRows);
        Vector2 velocity = forward * (TalulahCinder.Speed / TalulahCinder.Updates);
        var source = Projectile.GetSource_FromThis();
        int volley = Main.rand.Next(1, 1 << 22);
        for (int row = -halfRows; row <= halfRows; row++)
        {
            Vector2 origin = launchCenter + normal * (row * LaneSpacing);
            Projectile.NewProjectile(source, origin, velocity,
                ModContent.ProjectileType<TalulahCinder>(), (int)(Projectile.damage * CinderDamageMultiplier), 1.3f, Projectile.owner,
                volley, overload ? 1f : 0f);
        }
        TalulahImpact.Spawn(source, launchCenter, Projectile.owner, TalulahImpactKind.CinderLaunch);
    }

    private static Vector2 FindLaunchCenter(Vector2 center, Vector2 forward, Vector2 normal, int halfRows)
    {
        const float tileSize = 16f;
        for (int tiles = 11; tiles > 0; tiles--)
        {
            Vector2 candidate = center - forward * (tiles * tileSize);
            int row;
            for (row = -halfRows; row <= halfRows; row++)
            {
                Vector2 point = candidate + normal * (row * LaneSpacing);
                Point tile = point.ToTileCoordinates();
                if (!WorldGen.InWorld(tile.X, tile.Y) || Collision.SolidCollision(point - new Vector2(4f), 8, 8))
                    break;
            }
            if (row > halfRows)
                return candidate;
        }

        // Cinders pass through tiles, so a blocked rear keeps the row together just behind the player.
        return center - forward * tileSize;
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((short)age);
    public override void ReceiveExtraAI(BinaryReader reader) => age = Math.Max(age, reader.ReadInt16());

    internal void DrawAura() => TalulahVisuals.Channel(Owner.Center
        + new Vector2(0f, Owner.height * .46f * Owner.gravDir + Owner.gfxOffY), age, facing, Overload);

    public override bool PreDraw(ref Color lightColor)
    {
        if (age > 0)
            TalulahVisuals.Blade(grip, Projectile.rotation, TalulahSword.IdleReach, facing < 0, .88f, lightColor);
        return false;
    }
}

public sealed class TalulahCinder : ModProjectile
{
    internal const int Updates = 3;
    internal const float Speed = 20f;
    internal const int Diameter = 160;
    internal const int Breadth = 96;
    private const int Lifetime = 114 * Updates;
    private const float Radius = Diameter * .5f;
    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Diameter;
        Projectile.MaxUpdates = Updates;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Magic;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        Vector2 here = Projectile.Center;
        bool horizontal = Projectile.velocity.X != 0;
        Projectile.width = horizontal ? Diameter : Breadth;
        Projectile.height = horizontal ? Breadth : Diameter;
        Projectile.Center = here;
        if (Projectile.owner == Main.myPlayer)
        {
            NPC target = FirstContact(here, here + Projectile.velocity);
            if (target != null)
            {
                TalulahImpact.Spawn(Projectile.GetSource_FromThis(), target.Center, Projectile.owner,
                    TalulahImpactKind.Cinder, Projectile.damage, volley: Projectile.ai[0], direction: Math.Sign(Projectile.velocity.X));
                Projectile.Kill();
                return;
            }
        }

        if (!Main.dedServ && Projectile.numUpdates == 0 && TalulahVisuals.Visible(here, 48f))
            Lighting.AddLight(here, .40f, .11f, .037f);
    }

    internal static NPC FirstContact(Vector2 from, Vector2 to)
    {
        NPC nearest = null;
        float best = float.PositiveInfinity;
        foreach (NPC target in Main.ActiveNPCs)
        {
            if (target.friendly || target.dontTakeDamage || target.immortal || target.life <= 0)
                continue;

            Rectangle box = target.Hitbox;
            box.Offset(target.netOffset.ToPoint());
            bool horizontal = from.X != to.X;
            box.Inflate(horizontal ? Diameter/2 : Breadth/2, horizontal ? Breadth/2 : Diameter/2);
            if (!box.Contains(from.ToPoint()) && !box.Contains(to.ToPoint())) continue;
            float distance = Vector2.DistanceSquared(from,target.Hitbox.ClosestPointInRect(from));
            if (distance < best)
            {
                nearest = target;
                best = distance;
            }
        }
        return nearest;
    }

    internal void DrawFlame() => TalulahVisuals.Cinder(Projectile.Center,
        Projectile.velocity.SafeNormalize(Vector2.UnitX), Projectile.identity, Projectile.ai[1] != 0f,
        Math.Clamp((Lifetime - Projectile.timeLeft + 1f) / (5f * Updates), 0f, 1f)
        * Math.Clamp(Projectile.timeLeft / (9f * Updates), 0f, 1f));

    public override bool PreDraw(ref Color lightColor) => false;
}
