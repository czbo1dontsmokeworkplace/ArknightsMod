using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Guard.Earthshaker;
using ArknightsMod.Players;
using ArknightsMod.Content.Projectiles.Guard.Gavial;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Earthshaker;

// ai[0] controls the outbound arc, impact pause and recall. ai[1] counts
// real game ticks in each phase. Only the outbound hammer can land a direct hit.
public sealed class EarthshakerReturningHammer : ModProjectile
{
    internal const float ThrowSpeed = 23f, Gravity = .48f;
    private const int Outbound = 0, Rebound = 1, Recall = 2;
    private int Phase => (int)Projectile.ai[0];
    private bool impacted, impactPlayed;
    private Vector2 impactPosition;

    internal EarthshakerKind Kind => (EarthshakerKind)(int)Projectile.ai[2];
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Guard/Earthshaker/ZimaThrownHammer";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    internal static EarthshakerReturningHammer Find(Player player)
    {
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.owner == player.whoAmI && shot.ModProjectile is EarthshakerReturningHammer hammer)
                return hammer;
        return null;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 38;
        Projectile.scale = 1.75f;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 125;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.manualDirectionChange = true;
        Projectile.ignoreWater = true;
    }

    public override bool? CanDamage() => Phase == Outbound ? null : false;
    public override bool? CanHitNPC(NPC target) => Phase == Outbound ? null : false;
    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
    {
        width = height = 20;
        return true;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        Vector2 home = player.MountedCenter - Projectile.Center;
        if (!player.active || player.dead || home.LengthSquared() > 2500f * 2500f)
        {
            Projectile.Kill();
            return;
        }

        int age = (int)++Projectile.ai[1];
        if (Phase == Outbound)
        {
            if (age == 1)
            {
                Projectile.direction = Projectile.velocity.X < 0f ? -1 : 1;
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            }
            else
            {
                Projectile.velocity.Y = Math.Clamp(Projectile.velocity.Y + player.gravDir * Gravity, -28f, 28f);
                if (age > 16) Projectile.velocity.X *= .981f;
            }
            Projectile.rotation += Projectile.direction * (.44f + Math.Min(.24f, age * .012f));
            if (age >= 34 || home.LengthSquared() > 745f * 745f) StartRecall();
        }
        else if (Phase == Rebound)
        {
            // The head stays planted briefly, then recoils along the incoming arc.
            Projectile.tileCollide = false;
            Projectile.velocity *= .66f;
            Projectile.rotation += Projectile.direction * age * .036f;
            if (age >= 5) StartRecall();
        }
        else
        {
            Projectile.tileCollide = false;
            float rate = Math.Clamp(player.GetTotalAttackSpeed(DamageClass.Melee), .85f, 1.6f);
            float speed = 31f * rate + Math.Min(player.velocity.Length(), 19f);
            if (home.LengthSquared() <= (speed + 5f) * (speed + 5f))
            {
                Projectile.Kill();
                return;
            }
            Vector2 goal = home.SafeNormalize(Vector2.Zero) * speed;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, goal, age <= 4 ? .42f : .72f);
            Projectile.rotation += Projectile.direction * .69f;
        }
        if (Phase != Rebound)
        {
            if (age % 10 == 3 && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item7 with { Pitch = -.36f, Volume = .61f }, Projectile.Center);
            EarthshakerPaladinVisuals.Flight(Projectile, Kind);
        }
    }

    private void StartRecall()
    {
        Projectile.ai[0] = Recall;
        Projectile.ai[1] = 0;
        Projectile.tileCollide = false;
        Projectile.velocity *= .22f;
        Projectile.netUpdate = true;
    }

    private void Impact(Vector2 incoming, Vector2 normal)
    {
        if (Phase != Outbound || impacted) return;
        impacted = true;
        impactPosition = Projectile.position;
        Projectile.ai[0] = Rebound;
        Projectile.ai[1] = 0;
        Projectile.tileCollide = false;
        Projectile.rotation = normal.SafeNormalize(incoming.SafeNormalize(Vector2.UnitX)).ToRotation() + MathHelper.PiOver4;
        Projectile.velocity = incoming * -.12f;
        Projectile.netUpdate = true;
        PlayImpact();
        if (Projectile.owner != Main.myPlayer) return;
        Main.player[Projectile.owner].GetModPlayer<EarthshakerPlayer>().Shake(2.7f + (int)Kind * .4f);
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<GavialChainsawExplosion>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Impact(oldVelocity, oldVelocity - Projectile.velocity);
        return false;
    }

    private void PlayImpact()
    {
        if (impactPlayed || Main.dedServ) return;
        impactPlayed = true;
        EarthshakerPaladinVisuals.Shockwave(Projectile, impactPosition, Kind);
        SoundEngine.PlaySound(SoundID.Dig, impactPosition);
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.SourceDamage *= 1.333f;
        modifiers.HitDirectionOverride = Projectile.velocity.X < 0 ? -1 : 1;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Phase != Outbound) return;
        target.AddBuff(BuffID.BrokenArmor, 90);
        Main.player[Projectile.owner].GetModPlayer<EarthshakerPlayer>().CreditAttack();
        Impact(Projectile.velocity, target.Center - Projectile.Center);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) =>
        target.AddBuff(BuffID.BrokenArmor, 60 * Main.rand.Next(10, 21));

    public override bool PreDraw(ref Color lightColor)
    {
        EarthshakerPaladinVisuals.Draw(Projectile, Kind, lightColor);
        return false;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(Projectile.rotation);
        writer.Write((sbyte)Projectile.direction);
        writer.Write(impacted);
        if (impacted) { writer.Write(impactPosition.X); writer.Write(impactPosition.Y); }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Projectile.rotation = reader.ReadSingle();
        Projectile.direction = reader.ReadSByte() < 0 ? -1 : 1;
        impacted = reader.ReadBoolean();
        if (impacted)
        {
            impactPosition = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            PlayImpact();
        }
    }
}
