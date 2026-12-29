using System;
using ArknightsMod.Content.Items.Weapons.Defender;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed class EunectesDashPlayer : ModPlayer
{
    private int cooldown;
    private bool lastRight;
    internal EunectesDash Dash
    {
        get
        {
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.owner == Player.whoAmI && p.ModProjectile is EunectesDash dash && p.ai[0] == 0 && (int)p.ai[1] == Player.HeldItem.type) return dash;
            return null;
        }
    }
    internal bool Dashing => DefenderRules.IsDuelist(Player.HeldItem) && !Player.dead && Dash != null;
    public override void PostUpdate()
    {
        if (cooldown > 0) cooldown--;
        if (Player.whoAmI != Main.myPlayer) return;
        bool right = Main.mouseRight && !Player.mouseInterface;
        if (right && !lastRight && cooldown == 0 && DefenderRules.IsDuelist(Player.HeldItem)
            && !Player.dead && !Player.CCed && !Player.noItems && !DefenderHoldout.IsBusy(Player))
        {
            Vector2 aim = (Main.MouseWorld - Player.MountedCenter).SafeNormalize(new Vector2(Player.direction, 0));
            int index = Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.Center, aim,
                ModContent.ProjectileType<EunectesDash>(), Player.GetWeaponDamage(Player.HeldItem) * 4,
                12f, Player.whoAmI, 0, Player.HeldItem.type);
            if (Main.projectile.IndexInRange(index)) Main.projectile[index].CritChance = Player.GetWeaponCrit(Player.HeldItem);
            Player.velocity = aim * EunectesDash.Speed(EunectesDash.TravelTicks);
            cooldown = 90;
            SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -.5f }, Player.Center);
        }
        lastRight = right;
    }
    public override void PreUpdateMovement()
    {
        if (Player.dead || !DefenderRules.IsDuelist(Player.HeldItem) || Dash is not { } active) return;
        Player.velocity = active.Projectile.velocity.SafeNormalize(new Vector2(Player.direction, 0))
            * EunectesDash.Speed(active.Projectile.timeLeft);
        Player.fallStart = (int)(Player.position.Y / 16f);
    }
    // Applies only during this Duelist's collision dash, never to the shared guard.
    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable) => Dashing;
    public override void UpdateDead() { cooldown = 0; lastRight = false; }
}

public sealed class EunectesDash : ModProjectile
{
    internal const int TravelTicks = 18;
    // Spawned in PostUpdate: the first tick sets the pose but does not move
    // the player. The next 17 movement samples sum to the old 17 * 24 px.
    internal static float Speed(int remaining)
    {
        const int samples = TravelTicks - 1;
        float angle = MathHelper.TwoPi * (Math.Clamp(samples - remaining, 0, samples - 1) + .5f) / samples;
        return 24f - 11f * MathF.Cos(angle) - 4f * MathF.Cos(2f * angle) + 6f * MathF.Sin(angle);
    }

    private readonly System.Collections.Generic.HashSet<int> routeHits = new();
    private Player Owner => Main.player[Projectile.owner];
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bullet;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 70;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ownerHitCheck = true;
        Projectile.timeLeft = TravelTicks;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.ai[0] == 0f;
    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.CCed || Owner.noItems || !DefenderRules.IsDuelist(Owner.HeldItem) || Owner.HeldItem.type != (int)Projectile.ai[1])
        { Projectile.Kill(); return; }
        Vector2 direction = Projectile.velocity.SafeNormalize(new Vector2(Owner.direction, 0));
        Projectile.Center = Owner.MountedCenter + direction * 25f;
        if (Projectile.ai[0] != 0)
        {
            // Brake only the backward component, leaving tangential motion
            // and a player's immediate input out of the dash untouched.
            if (Projectile.owner == Main.myPlayer)
            {
                float limit = 14.4f * MathF.Pow(Projectile.timeLeft / 6f, 2f);
                float backward = -Vector2.Dot(Owner.velocity, direction);
                if (backward > limit) Owner.velocity += direction * (backward - limit);
            }
            return;
        }
        Owner.ChangeDir(direction.X >= 0 ? 1 : -1);
        if (Projectile.owner == Main.myPlayer)
        {
            Vector2 expected = direction * Speed(Projectile.timeLeft);
            Vector2 available = Collision.TileCollision(Owner.position, expected, Owner.width, Owner.height, Owner.controlDown, Owner.controlDown, (int)Owner.gravDir);
            if (Vector2.DistanceSquared(expected, available) > .01f)
            {
                Bounce(direction, Owner.Hitbox.ClosestPointInRect(Owner.Center + direction * 48f) + available);
                return;
            }
        }
        if (!Main.dedServ)
        {
            var tint = DefenderRules.Color(Owner.HeldItem);
            float speed = Speed(Projectile.timeLeft);
            Vector2 side = new(-direction.Y, direction.X);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 edge = Owner.Center + side * (i * Main.rand.NextFloat(9f, 18f));
                Dust d = Dust.NewDustPerfect(edge, DustID.TintableDustLighted, -direction * speed * .16f, 90, tint, .84f);
                d.noGravity = true;
            }
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        DefenderRouteCombatNet.Hit(Projectile, target, damageDone, 0);
        if (Projectile.owner == Main.myPlayer) Owner.GetModPlayer<DefenderCombatPlayer>().AttackFinished();
        Bounce(Projectile.velocity.SafeNormalize(Vector2.UnitX), target.Hitbox.ClosestPointInRect(Owner.Center));
    }
    internal void ApplyRouteEffects(NPC target, int damageDone, int sequence)
    {
        if (sequence != 0 || !routeHits.Add(target.realLife >= 0 ? target.realLife : target.whoAmI)) return;
        DefenderRouteEffects.Contact(Owner, target, System.Math.Clamp(damageDone, 0, System.Math.Max(1, Projectile.damage * 4)));
    }
    private void Bounce(Vector2 normal, Vector2 point)
    {
        if (Projectile.ai[0] != 0) return;
        DefenderImpact.Emit(Owner.HeldItem.ModItem.Name, point, normal, size: 1.4f);
        Projectile.ai[0] = 1;
        Projectile.timeLeft = 6;
        Projectile.netUpdate = true;
        if (Projectile.owner == Main.myPlayer)
        {
            Owner.velocity = -normal * 14.4f;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, Owner.whoAmI);
        }
        Collision.HitTiles(Owner.position, -normal * 8f, Owner.width, Owner.height);
        SoundEngine.PlaySound(SoundID.Item14 with { Volume = .5f }, Owner.Center);
    }
    public override void OnKill(int timeLeft)
    {
        if (Projectile.ai[0] == 0 && Projectile.owner == Main.myPlayer) Owner.velocity *= .3f;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.ai[0] != 0f) return false;
        Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 side = new(-forward.Y, forward.X);
        Color tint = DefenderRules.Color(Owner.HeldItem);
        float intensity = Speed(Projectile.timeLeft) / 36f;
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 end = Owner.Center + side * (i * 14f) + forward * 10f;
            Vector2 tail = end - forward * (54f * intensity);
            ArtsPulse.Line(tail, end, 1.5f, tint, .5f * intensity);
            ArtsPulse.Line(Vector2.Lerp(tail, end, .55f), end, 2f, Color.White, .38f * intensity);
        }
        return false;
    }
}
