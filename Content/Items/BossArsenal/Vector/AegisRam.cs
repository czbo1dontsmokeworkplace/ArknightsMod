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

public sealed class AegisRam : VectorWeapon
{
    public override void SetDefaults() => Configure<RamThrust>(DamageClass.Melee, 164, 17, 5);
    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player) =>
        player.altFunctionUse != 2 || player.GetModPlayer<RamGuard>().Recovery == 0;

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        var guard = player.GetModPlayer<RamGuard>();
        bool brace = player.altFunctionUse == 2;
        bool counter = !brace && guard.Stored > 0;
        if (brace) guard.Begin();
        if (counter) guard.Stored = 0;
        Projectile.NewProjectile(source, player.MountedCenter, Aim(player), type,
            counter ? damage * 3 : damage, knockback, player.whoAmI, brace ? 1 : counter ? 2 : 0, player.itemAnimationMax);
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
    private bool Braced => Projectile.ai[0] == 1;
    private bool Counter => Projectile.ai[0] == 2;
    private float Time => Projectile.ai[2] / Math.Max(1, Projectile.ai[1]);
    private float Punch => Braced ? 0 : MathHelper.SmoothStep(0, 1, Math.Clamp((Time - .12f) / .28f, 0, 1))
        * MathHelper.SmoothStep(1, 0, Math.Clamp((Time - .55f) / .45f, 0, 1));
    public override void SetDefaults() => Prepare(DamageClass.Melee, 22, 120);
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => !Braced && Time is >= .22f and <= .69f ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle target) =>
        Crosses(target, Owner.MountedCenter, Projectile.Center + Projectile.velocity * (Counter ? 35 : 19), Counter ? 56 : 34);

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.noItems || Owner.CCed ||
            Owner.HeldItem.type != ModContent.ItemType<AegisRam>() || ++Projectile.ai[2] > Projectile.ai[1])
        { Projectile.Kill(); return; }
        Owner.heldProj = Projectile.whoAmI;
        Vector2 dir = Projectile.velocity;
        Grip(Owner, dir.X < 0 ? -1 : 1, dir.ToRotation());
        Projectile.Center = Owner.MountedCenter + dir * (18 + Punch * (Counter ? 88 : 55));
        if (!Braced && Time >= .25f && (Projectile.ai[2]-1) / Projectile.ai[1] < .25f)
            SoundEngine.PlaySound(SoundID.Item1 with {Pitch = -.55f}, Projectile.Center);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.numHits == 0) Impact(target.Hitbox.ClosestPointInRect(Projectile.Center), Counter ? 1.4f : .62f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 d = Projectile.velocity, n = new(-d.Y,d.X);
        Vector2 hand = Owner.MountedCenter + d * 11;
        Color glow = Counter || Owner.GetModPlayer<RamGuard>().Stored > 0 ? Amber : Ice;
        var metal = TextureAssets.MagicPixel.Value;
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 at = hand + n * i * 4;
            Main.EntitySpriteDraw(metal, at - Main.screenPosition, new Rectangle(0,0,1,1),
                new Color(41,47,58), d.ToRotation(), new Vector2(0,.5f), new Vector2(Projectile.Distance(hand),6), SpriteEffects.None);
            OperatorStroke.Line(at,Projectile.Center + n * i * 4,glow,2,.89f);
        }
        var gauntlet = TextureAssets.Item[ModContent.ItemType<AegisRam>()].Value;
        bool left = d.X < 0;
        Main.EntitySpriteDraw(gauntlet,Projectile.Center - Main.screenPosition,null,Color.White,
            d.ToRotation() + (left ? -1 : 1) * MathHelper.PiOver4,gauntlet.Size() * .5f,.83f,
            left ? SpriteEffects.FlipVertically : SpriteEffects.None);
        if (Braced || Punch > .6f)
            Crescent(Braced ? Owner.Center : Projectile.Center - d * 29,d.ToRotation(),Braced ? 38 : 48,
                Braced ? 1.25f : .63f, Braced ? 1 : Punch);
        return false;
    }
}
