using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

internal static class ArtsAreaHit
{
    internal static bool CanTarget(NPC npc) => !npc.dontTakeDamage && (npc.type == NPCID.TargetDummy ||
        ArtsTyrantPlayer.Eligible(npc)) && npc.active;

    internal static bool Inside(Vector2 center, Rectangle rect, float radius) =>
        Vector2.DistanceSquared(center, Vector2.Clamp(center, rect.TopLeft(), rect.BottomRight())) <= radius * radius;

    internal static bool Clear(Vector2 from, NPC npc)
    {
        Vector2 edge = Vector2.Clamp(from, npc.position, npc.position + npc.Size);
        return (edge - from).LengthSquared() < 2 || Collision.CanHitLine(from, 1, 1, edge, 1, 1);
    }

    internal static void CryoCrit(ArtsTyrantPlayer player, NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (player.IsFrozen(npc)) modifiers.CritDamage += .4f;
        else if (player.ColdLayers(npc) > 0) modifiers.CritDamage += .2f;
    }
}

internal enum ArtsBlastKind : byte { Ice, DrawIn, Closure, Execute = 4, Shatter }

public sealed class ArtsBlast : ModProjectile, IEndfieldFx
{
    private readonly HashSet<int> hitGroups = new();
    private int age, largestStack, savedOwnerImmunity;
    private ArtsBlastKind Kind => (ArtsBlastKind)(int)Projectile.ai[0];
    private int Serial => (int)Projectile.ai[1];
    private int Radius => Kind switch
    {
        ArtsBlastKind.Ice => 118,
        ArtsBlastKind.Shatter or ArtsBlastKind.Execute => 48,
        _ => ArtsFreezer.Radius
    };
    public override string Texture => "Terraria/Images/MagicPixel";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 320;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 55;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool CanHitPvp(Player target) => false;
    public override bool? CanDamage() => age == 1 ? null : false;

    internal static void Spawn(IEntitySource source, Vector2 at, int owner, int damage, float push, int crit,
        int pierce, ArtsBlastKind kind, int serial = 0)
    {
        Projectile child = Projectile.NewProjectileDirect(source, at, Vector2.Zero,
            ModContent.ProjectileType<ArtsBlast>(), damage, push, owner, (int)kind, serial);
        child.CritChance = crit;
        child.ArmorPenetration = pierce;
    }

    public override void AI()
    {
        if (age++ != 0 || Main.dedServ) return;
        bool pulse = Kind == ArtsBlastKind.DrawIn;
        var cue = pulse ? EndfieldSound.PistolIce : EndfieldSound.PistolShatter;
        SoundEngine.PlaySound(cue with { Volume = pulse ? .31f : .66f,
                Pitch = pulse ? .24f : Kind == ArtsBlastKind.Closure ? -.33f : -.09f, MaxInstances = 3 },
            Projectile.Center);
        if (!pulse) ArtsTyrantVisuals.Impact(Projectile.Center, Kind == ArtsBlastKind.Shatter ? 5 : 2.7f);
    }

    public override bool? CanHitNPC(NPC target)
    {
        if ((Kind is ArtsBlastKind.Shatter or ArtsBlastKind.Execute) && target.whoAmI + 1 != Serial) return false;
        if (!ArtsAreaHit.CanTarget(target) || hitGroups.Contains(ArtsTyrantPlayer.Root(target).whoAmI)
            || !ArtsAreaHit.Clear(Projectile.Center, target)) return false;
        // A one-tick detonation cannot wait out another attack's shared cooldown.
        // An explicit hit still respects local immunity and other hooks' vetoes.
        if (Kind == ArtsBlastKind.Ice && Projectile.owner < Main.maxPlayers && target.immune[Projectile.owner] > 0)
            return Main.player[Projectile.owner].CanNPCBeHitByPlayerOrPlayerProjectile(target, Projectile);
        return null;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        ArtsAreaHit.Inside(Projectile.Center, targetHitbox, Radius);

    private static int Stacks(ArtsTyrantPlayer player, NPC npc) => Math.Min(4, player.ColdLayers(npc)
        + player.NatureLayers(npc, false));

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Kind == ArtsBlastKind.Ice) savedOwnerImmunity = target.immune[Projectile.owner];
        var player = Main.player[Projectile.owner].GetModPlayer<ArtsTyrantPlayer>();
        ArtsAreaHit.CryoCrit(player, target, ref modifiers);
        int layers = Kind == ArtsBlastKind.Ice ? Stacks(player, target) : 0;
        modifiers.SourceDamage *= Kind switch
        {
            ArtsBlastKind.Ice => layers > 0 ? 4f + 2f * layers : 2.5f,
            ArtsBlastKind.DrawIn => 1f,
            ArtsBlastKind.Execute => 9f,
            // Shatter inherits the 300% finisher, delivering a separate 600% frozen-target hit.
            _ => 2f
        };
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // Terraria clears owner immunity when registering a local hit.
        if (Kind == ArtsBlastKind.Ice && savedOwnerImmunity > 0)
            target.immune[Projectile.owner] = Math.Max(target.immune[Projectile.owner], savedOwnerImmunity);
        hitGroups.Add(ArtsTyrantPlayer.Root(target).whoAmI);
        if (Projectile.owner != Main.myPlayer) return;
        var player = Main.player[Projectile.owner].GetModPlayer<ArtsTyrantPlayer>();
        switch (Kind)
        {
            case ArtsBlastKind.Ice:
                EndfieldCombat.AddStagger(target, 10);
                int layers = Stacks(player, target);
                if (layers == 0)
                {
                    player.Chill(target, 1);
                    break;
                }
                player.ConsumeCold(target);
                player.NatureLayers(target, true);
                player.Freeze(target);
                player.Prime();
                if (layers > largestStack && ArtsTyrantPlayer.Rewards(target))
                {
                    player.Gain((largestStack == 0 ? 10 : 0) + 30 * (layers - largestStack));
                    largestStack = layers;
                }
                break;
            case ArtsBlastKind.DrawIn:
                if (ArtsTyrantPlayer.Rewards(target)) player.ComboHit(Serial);
                break;
            case ArtsBlastKind.Closure:
                if (ArtsTyrantPlayer.Rewards(target)) player.ComboHit(Serial);
                player.Freeze(target);
                EndfieldCombat.AddStagger(target, 10);
                break;
        }
    }

    public void DrawEndfieldFx()
    {
        Vector2 c = Projectile.Center;
        float t = Math.Clamp(age / 54f, 0, 1);
        if (Kind == ArtsBlastKind.DrawIn)
        {
            if (age < 26) ArtsTyrantVisuals.Vortex(c, age / 26f, Radius, age, Projectile.identity);
            return;
        }
        if (Kind is ArtsBlastKind.Execute or ArtsBlastKind.Shatter)
        {
            if (t < .8f)
            {
                float size = Kind == ArtsBlastKind.Shatter ? 147 : 94;
                ArtsTyrantVisuals.Flower(c, t / .8f, size, Projectile.identity, MathHelper.PiOver2);
                ArtsTyrantVisuals.Pillar(c, size, t / .8f);
            }
            return;
        }
        ArtsTyrantVisuals.Glacier(c, Radius, t, Kind == ArtsBlastKind.Closure, Projectile.identity);
    }
    public override bool PreDraw(ref Color lightColor) => false;
}

public sealed class ArtsFreezer : ModProjectile, IEndfieldFx
{
    internal const int Radius = 148;
    private const int Flight = 22, Duration = Flight + 180;
    private int age;
    private Vector2 origin;
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((ushort)Projectile.timeLeft);
        writer.WriteVector2(origin);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Projectile.timeLeft = Math.Clamp((int)reader.ReadUInt16(), 1, Duration + 1);
        origin = reader.ReadVector2();
        if (!(Vector2.DistanceSquared(origin, Projectile.Center) < 3200f * 3200f))
            origin = Projectile.Center;
        age = Duration + 1 - Projectile.timeLeft;
    }
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 34;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.timeLeft = Duration + 1;
    }
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1450;
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    private Vector2 At(float frame)
    {
        float u = Math.Clamp(frame / Flight, 0f, 1f);
        Vector2 p = Vector2.Lerp(origin, Projectile.Center, 1f - MathF.Pow(1f - u, 3f));
        p.Y -= MathF.Sin(MathHelper.Pi * u) * 98;
        return p;
    }
    public override void AI()
    {
        age = Duration + 1 - Projectile.timeLeft;
        if (age == 0) origin = Main.player[Projectile.owner].MountedCenter;
        int deployed = age - Flight;
        if (deployed < 0) return;
        if (Projectile.owner == Main.myPlayer && deployed is 0 or 45 or 90 or 135 or 180)
            ArtsBlast.Spawn(Projectile.GetSource_FromThis(), Projectile.Center, Projectile.owner, Projectile.damage,
                0, Projectile.CritChance, Projectile.ArmorPenetration,
                deployed == 180 ? ArtsBlastKind.Closure : ArtsBlastKind.DrawIn, (int)Projectile.ai[0]);
        if (Main.netMode == NetmodeID.MultiplayerClient || deployed >= 180) return;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!ArtsAreaHit.CanTarget(npc) || npc.boss || npc.realLife >= 0 || npc.knockBackResist <= 0 ||
                !npc.WithinRange(Projectile.Center, Radius) || !ArtsAreaHit.Clear(Projectile.Center, npc)) continue;
            Vector2 d = Projectile.Center - npc.Center;
            float force = Math.Min(.42f, npc.knockBackResist * .54f);
            npc.velocity = npc.velocity * .935f + d.SafeNormalize(Vector2.Zero) * force * Math.Min(1f, d.Length() / 32f);
            if (deployed % 12 == 0) npc.netUpdate = true;
        }
    }

    public void DrawEndfieldFx()
    {
        Vector2 c = At(age);
        if (age < Flight)
        {
            if (age < 9) EndfieldFx.Flash(origin, new Vector2(196, 40), ArtsTyrantVisuals.Aqua, 1 - age / 9f);
            EndfieldFx.Streak(At(age - 5), c, ArtsTyrantVisuals.Pink, 23, .91f);
        }
        else
        {
            float surge = (age - Flight) / 180f;
            ArtsTyrantVisuals.Field(Projectile.Center, Radius, surge);
            if (age < Flight + 10) ArtsTyrantVisuals.Pillar(c, 83, (age - Flight) / 10f);
        }
        ArtsTyrantVisuals.Orb(c, 31, age * .17f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        ArtsTyrantVisuals.Device(At(age), 1.6f, .12f * MathF.Sin(age * .2f));
        return false;
    }
}

