using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Content.Projectiles.Guard.Astesia;
using ArknightsMod.Content.Projectiles.Sniper.Wisadel;

namespace ArknightsMod.Content.NPCs.Friendly;

// The projectile synchronizes a short weapon action. It does no engine contact damage:
// application is validated server-side and never borrows a player or their ammo/equipment.
public sealed class OperatorTownWeaponAction : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private OperatorTownDefense.Style Style => (OperatorTownDefense.Style)(int)Projectile.ai[0];
    private static int Release(OperatorTownDefense.Style style) => style switch
    {
        OperatorTownDefense.Style.Vector => 4,
        OperatorTownDefense.Style.Cannon => 12,
        OperatorTownDefense.Style.Staff => 10,
        _ => 9
    };

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 27;
        Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    private NPC Actor => (uint)(int)Projectile.ai[1] < Main.maxNPCs &&
        Main.npc[(int)Projectile.ai[1]] is { active: true, friendly: true, townNPC: true, life: > 0 } actor &&
        OperatorTownDefense.Resolve(actor.type) == Style ? actor : null;

    private Entity Target
    {
        get
        {
            int index = (int)Projectile.ai[2];
            if (index > 0 && (uint)(index - 1) < Main.maxNPCs) return Main.npc[index - 1];
            if (index < 0 && (uint)(-index - 1) < Main.maxPlayers) return Main.player[-index - 1];
            return null;
        }
    }

    private int RawDamage => Style switch
    {
        OperatorTownDefense.Style.Hook => 28,
        OperatorTownDefense.Style.Vector => 32, OperatorTownDefense.Style.Sword => 42,
        OperatorTownDefense.Style.Cannon => 54, OperatorTownDefense.Style.Nian => 62, _ => 46
    };

    public override void AI()
    {
        NPC actor = Actor;
        Entity target = Target;
        if (actor == null || target == null || !target.active)
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = actor.Center;
        int age = 27 - Projectile.timeLeft;
        int release = Release(Style);
        if (age == release && !Main.dedServ)
            PlayPresentation(actor, target);

        bool volley = Style == OperatorTownDefense.Style.Vector && (age == release + 4 || age == release + 8);
        if (Main.netMode == NetmodeID.MultiplayerClient || (age != release && !volley) ||
            !OperatorTownDefense.WithinLine(actor, target, OperatorTownDefense.Reach(Style))) return;

        if (Style == OperatorTownDefense.Style.Staff)
        {
            int healing = MedicCatalog.Get(22).Healing;
            if (target is NPC ally && ally.type == (int)Projectile.localAI[2] &&
                ally.friendly && ally.townNPC && ally.life > 0 && ally.life < ally.lifeMax)
            {
                int amount = Math.Min(healing, ally.lifeMax - ally.life);
                ally.life += amount;
                ally.HealEffect(amount, true);
                ally.netUpdate = true;
            }
            else if (target is Player player && KaltsitRecovery.Alive(player) && player.statLife < player.statLifeMax2 &&
                !KaltsitRecovery.HealingBlocked(player))
            {
                int amount = Math.Min(healing, player.statLifeMax2 - player.statLife);
                player.statLife += amount;
                if (Main.netMode == NetmodeID.Server)
                {
                    NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, player.whoAmI);
                }
                else player.HealEffect(amount);
            }
            return;
        }

        if (target is not NPC hostile || hostile.type != (int)Projectile.localAI[2] ||
            !OperatorTownDefense.Threat(hostile)) return;
        DamageClass damageClass = Style switch
        {
            OperatorTownDefense.Style.Vector or OperatorTownDefense.Style.Cannon => DamageClass.Ranged,
            OperatorTownDefense.Style.Hook => DamageClass.SummonMeleeSpeed,
            OperatorTownDefense.Style.Sword => DamageClass.Magic,
            _ => DamageClass.Melee
        };
        NPC.HitInfo hit = hostile.CalculateHitInfo(RawDamage, hostile.Center.X >= actor.Center.X ? 1 : -1,
            false, 2f, damageClass);
        hostile.StrikeNPC(hit);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendStrikeNPC(hostile, hit);
    }

    private void PlayPresentation(NPC actor, Entity target)
    {
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 impact = Vector2.Clamp(actor.Center, target.position, target.position + target.Size);
        switch (Style)
        {
            case OperatorTownDefense.Style.Vector:
                SoundEngine.PlaySound(ExusiaiVector.FireSound, actor.Center);
                break;
            case OperatorTownDefense.Style.Cannon:
                SoundEngine.PlaySound(Wisdel_Probe.ShootBlast.WithVolumeScale(.6f), actor.Center);
                break;
            case OperatorTownDefense.Style.Sword:
                AstraImpactSparkles.Burst(impact, direction, AstraSwordSlash.Sky, 12f);
                break;
            case OperatorTownDefense.Style.Staff:
                KaltsitHealingNeedle.Burst(target.Center, new Color(223, 128, 179), 8);
                break;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        NPC actor = Actor;
        if (actor == null) return false;
        if (Style == OperatorTownDefense.Style.Vector &&
            (Target is not NPC enemy || !OperatorTownDefense.Threat(enemy) ||
             !OperatorTownDefense.WithinLine(actor, enemy, OperatorTownDefense.Reach(Style))))
            return false;
        int age = 27 - Projectile.timeLeft;
        Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        var flip = aim.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        int ageAfterRelease = age - Release(Style);

        if (Style == OperatorTownDefense.Style.Mon3tr)
        {
            Texture2D beast = ModContent.Request<Texture2D>(
                "ArknightsMod/Content/Projectiles/Medic/Kaltsit/Mon3tr").Value;
            Rectangle frame = new(0, (46 + Math.Clamp(age / 2, 0, 11)) * 176, 206, 176);
            Main.EntitySpriteDraw(beast, actor.Center + aim * (26f + 26f * MathF.Sin(age / 27f * MathF.PI))
                - Main.screenPosition, frame, lightColor * MathHelper.Clamp((27 - age) / 7f, 0f, 1f),
                0f, new Vector2(103, 125), .72f, flip);
            return false;
        }

        int item = OperatorTownDefense.Weapon(Style);
        if (item <= 0) return false;
        Main.instance.LoadItem(item);
        Texture2D weapon = TextureAssets.Item[item].Value;
        bool swinging = Style is OperatorTownDefense.Style.Hook or OperatorTownDefense.Style.Sword or OperatorTownDefense.Style.Nian;
        float swing = swinging ? MathHelper.Lerp(-.9f, .85f, MathHelper.Clamp(age / 16f, 0f, 1f)) *
            (aim.X < 0 ? -1 : 1) : 0f;
        float rotation = aim.ToRotation() + swing + (aim.X < 0 ? MathHelper.Pi : 0f);
        float scale = Math.Min(.88f, 75f / Math.Max(weapon.Width, weapon.Height));
        Vector2 extension = aim * 15f;
        Vector2 center = actor.Center + extension - new Vector2(0, 4);
        Main.EntitySpriteDraw(weapon, center - Main.screenPosition, null, lightColor, rotation,
            weapon.Size() * .5f, scale, flip);

        if (ageAfterRelease >= 0 && ageAfterRelease < 10 && Target is {active: true} victim)
        {
            if (Style == OperatorTownDefense.Style.Hook)
            {
                Texture2D chain = TextureAssets.Chain.Value;
                DrawTrace(chain, center, victim.Center, lightColor, 7);
            }
            else if (Style is OperatorTownDefense.Style.Vector or OperatorTownDefense.Style.Cannon)
            {
                bool bullet = Style == OperatorTownDefense.Style.Vector;
                Texture2D shot = ModContent.Request<Texture2D>(bullet ?
                    "ArknightsMod/Content/Projectiles/Sniper/Exusiai/ExusiaiVector_Bullet" :
                    "ArknightsMod/Content/Projectiles/Sniper/Wisadel/WisdelShotNormal").Value;
                float t = bullet ? (ageAfterRelease % 4 + 1) / 4f : (ageAfterRelease + 1) / 10f;
                Vector2 draw = Vector2.Lerp(center, victim.Center, t) - Main.screenPosition;
                Main.EntitySpriteDraw(shot, draw, null, Color.White, aim.ToRotation() + MathHelper.PiOver2,
                    shot.Size() * .5f, bullet ? .75f : .55f, SpriteEffects.None);
            }
        }
        return false;
    }

    private static void DrawTrace(Texture2D texture, Vector2 from, Vector2 to, Color color, int segments)
    {
        float rotation = (to - from).ToRotation() + MathHelper.PiOver2;
        for (int i = 1; i <= segments; i++)
            Main.EntitySpriteDraw(texture, Vector2.Lerp(from, to, i / (float)segments) - Main.screenPosition, null,
                color, rotation, texture.Size() * .5f, .75f, SpriteEffects.None);
    }
}
