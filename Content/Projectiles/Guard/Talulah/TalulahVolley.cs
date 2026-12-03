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
    internal const int Interval = 160;
    internal const int OverloadInterval = 120;
    internal const int LaneSpacing = 32;
    private const float CinderDamageMultiplier = 2.5f;
    private int age;
    private int lastWave;
    private bool announced;
    private Vector2 grip;
    private Player Owner => Main.player[Projectile.owner];
    private int Facing => Projectile.velocity.X < 0f ? -1 : 1;
    private bool Overload => IsOverload(age, Projectile.ai[0]);
    private float BladeAngle => (Facing < 0 ? MathHelper.Pi : 0f) - .94f * Facing * Owner.gravDir;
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
        player.ChangeDir(Facing);
        player.heldProj = Projectile.whoAmI;
        player.itemRotation = BladeAngle + (Facing < 0 ? MathHelper.Pi : 0f);
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, BladeAngle - MathHelper.PiOver2);
        grip = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, BladeAngle - MathHelper.PiOver2)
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
            EmitWave();
        }
    }

    private void EmitWave()
    {
        int count = LaneCount(Overload);
        int volley = Main.rand.Next(1, 1 << 22);
        for (int row = -count / 2; row <= count / 2; row++)
        {
            Vector2 origin = LaneOrigin(Projectile.Center, Facing, row);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, new Vector2(Facing * TalulahCinder.Speed / TalulahCinder.Updates, 0f),
                ModContent.ProjectileType<TalulahCinder>(), (int)(Projectile.damage * CinderDamageMultiplier), 1.3f, Projectile.owner,
                volley, Overload ? 1f : 0f);
        }
        TalulahImpact.Spawn(Projectile.GetSource_FromThis(), Projectile.Center - new Vector2(Facing * 112f, 0f),
            Projectile.owner, TalulahImpactKind.CinderLaunch, volley: Facing);
    }

    internal static Vector2 LaneOrigin(Vector2 center, int facing, int row)
    {
        Vector2 lane = center + new Vector2(0f, row * LaneSpacing);
        for (int tiles = 11; tiles >= 0; tiles--)
        {
            Vector2 point = lane - new Vector2(facing * tiles * 16f, 0f);
            Point tile = point.ToTileCoordinates();
            if (WorldGen.InWorld(tile.X, tile.Y) && !Collision.SolidCollision(point - new Vector2(4f), 8, 8))
                return point;
        }
        return lane;
    }

    public override void SendExtraAI(BinaryWriter writer) => writer.Write((short)age);
    public override void ReceiveExtraAI(BinaryReader reader) => age = Math.Max(age, reader.ReadInt16());

    internal void DrawAura() => TalulahVisuals.Channel(Owner.Center
        + new Vector2(0f, Owner.height * .46f * Owner.gravDir + Owner.gfxOffY), age, Facing, Overload);

    public override bool PreDraw(ref Color lightColor)
    {
        if (age > 0)
            TalulahVisuals.Blade(grip, BladeAngle, TalulahSword.IdleReach, Facing < 0, .88f, lightColor);
        return false;
    }
}

public sealed class TalulahCinder : ModProjectile
{
    internal const int Updates = 3;
    internal const float Speed = 20f;
    internal const int Diameter = 32;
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
        Projectile.DamageType = DamageClass.Melee;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        Vector2 here = Projectile.Center;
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
            float distance = 0f;
            bool inside = Vector2.DistanceSquared(box.ClosestPointInRect(from), from) <= Radius * Radius;
            if (!inside && !Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), from, to, Radius * 2f, ref distance))
                continue;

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
