using System;
using ArknightsMod.Content.Items.Weapons.Specialist.Rope;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Specialist.Rope;

public sealed class RopeCursorCast : ModProjectile
{
    public override string Texture => "ArknightsMod/Assets/null";
    private static readonly Vector2[] Front=[new(9.55f,166.20f),new(27.17f,150.61f),new(-7.64f,118.65f),new(1.19f,137.16f),new(-9.11f,128.75f),new(9.55f,166.20f)];
    private static readonly Vector2[] Back=[new(-74.90f,158.27f),new(-62.29f,173.78f),new(-84.51f,226.88f),new(75.87f,195.12f),new(15.70f,298.48f),new(71.55f,206.90f),new(-91.63f,147.83f),new(-115.31f,178.61f),new(-96.55f,171.18f),new(-74.90f,158.27f)];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2; Projectile.timeLeft = 54;
        Projectile.ignoreWater = true; Projectile.tileCollide = false;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || owner.CCed || owner.HeldItem.ModItem is not RopeClaw)
        { Projectile.Kill(); return; }
        int age = 55 - Projectile.timeLeft;
        if (age <= 18 && Projectile.owner == Main.myPlayer)
        {
            float angle = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction).ToRotation();
            if (Math.Abs(angle - Projectile.ai[0]) > .05f || age == 18)
            { Projectile.ai[0] = angle; Projectile.netUpdate = true; }
        }
        var basis = CastAim.From(Projectile.ai[0].ToRotationVector2(), owner.direction, owner.gravDir);
        var keys = basis.Face < 0 ? Back : Front;
        float sample = Math.Min(1f, age / 45f) * (keys.Length - 1);
        int j = Math.Min(keys.Length - 2, (int)sample);
        var point = Vector2.Lerp(keys[j], keys[j + 1], sample - j);
        var arm = basis.Map(new Vector2(16 + point.X * .19f, (163 - point.Y) * .17f));
        owner.ChangeDir(basis.Face);
        owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm.ToRotation() * owner.gravDir - MathHelper.PiOver2);
        Projectile.Center = owner.MountedCenter + arm;
        if (age != 18) return;
        SoundEngine.PlaySound(SoundID.Item7, Projectile.Center);
        if (Projectile.owner != Main.myPlayer) return;
        var cursor = Main.MouseWorld;
        float rank = 180f * 180f;
        NPC target = null;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || !owner.WithinRange(n.Center, 980f) ||
                !Collision.CanHitLine(owner.MountedCenter, 1, 1, n.position, n.width, n.height)) continue;
            float d = Vector2.DistanceSquared(n.Hitbox.ClosestPointInRect(cursor), cursor);
            if (d < rank) { rank = d; target = n; }
        }
        var axis = ((target?.Center ?? cursor) - Projectile.Center).SafeNormalize(Projectile.ai[0].ToRotationVector2());
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, axis * 30,
            ModContent.ProjectileType<RopeHookProjectile>(), Projectile.damage, Projectile.knockBack,
            Projectile.owner, 0, 0, target == null ? -1 : target.whoAmI + 1);
    }
}
