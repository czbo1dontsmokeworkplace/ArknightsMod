using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.AzureThunder;

internal enum Stroke
{
    One, Two, Three, Four, Heavy, LightOne, LightTwo, LightThree, LightHeavy,
    Bolt, Final, Storm, Red, Array, GrandArray, Execute
}

public abstract class ThunderEffect : ModProjectile, IEndfieldFx
{
    public override string Texture => "Terraria/Images/MagicPixel";
    public override string LocalizationCategory => "Projectiles.AzureThunder";
    protected Player Owner => Main.player[Projectile.owner];
    protected virtual int Lifetime => 112;
    protected int Age => Lifetime - Projectile.timeLeft;
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1250;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.timeLeft = Lifetime;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool CanHitPvp(Player target) => false;
    public override void SendExtraAI(BinaryWriter writer) => writer.Write((ushort)Projectile.timeLeft);
    public override void ReceiveExtraAI(BinaryReader reader) => Projectile.timeLeft = Math.Clamp((int)reader.ReadUInt16(), 1, Lifetime);
    public abstract void DrawEndfieldFx();

    protected void Play(SoundStyle style, float volume, float pitch)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(style with { Volume = volume, Pitch = pitch }, Projectile.Center);
    }
}

public sealed class ThunderSeal : ThunderEffect
{
    protected override int Lifetime => 900;
    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not AzureThunder ||
            !Projectile.WithinRange(Owner.Center, 1150)) { Projectile.Kill(); return; }
        if (Age == 9) Play(EndfieldSound.RelayCast, .27f, -.13f);
    }

    public override void DrawEndfieldFx() =>
        ThunderArt.Seal(Projectile.Center, Projectile.ai[0], Age, Projectile.timeLeft, false);
    public override bool PreDraw(ref Color lightColor)
    {
        ThunderArt.Seal(Projectile.Center, Projectile.ai[0], Age, Projectile.timeLeft, true);
        return false;
    }
}

public sealed class ThunderAscension : ThunderEffect
{
    protected override int Lifetime => ThunderPlayer.Duration;
    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not AzureThunder) { Projectile.Kill(); return; }
        Projectile.Center = Owner.MountedCenter;
        if (Age == 0) Play(EndfieldSound.RimeBloom, .72f, .18f);
        if (Age == 18) Play(EndfieldSound.RelayDrop, .8f, -.14f);
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, .15f, .58f, .43f);
    }
    public override void DrawEndfieldFx() => ThunderArt.Ascend(Projectile.Center, Age, Owner.direction);
    public override bool PreDraw(ref Color lightColor) => false;
}

public sealed class ThunderStroke : ThunderEffect
{
    private Stroke Move => (Stroke)(int)Projectile.ai[0];
    private int Delay => (int)Projectile.ai[2];
    private int After => Age - Delay;
    private bool Skill => Move is >= Stroke.Bolt and <= Stroke.Red;
    private bool Combo => Move is Stroke.Array or Stroke.GrandArray;
    private bool Heavy => Move is Stroke.Heavy or Stroke.LightHeavy or Stroke.Execute;
    private Vector2 anchor;
    private int targetType;
    private HashSet<int> struck;
    private bool awarded;
    private int HitRadius => Move switch
    {
        Stroke.Red => 154, Stroke.Storm => 98, Stroke.Final => 95, Stroke.Bolt => 50,
        Stroke.GrandArray => 152, Stroke.Array => 76, Stroke.Execute => 84, Stroke.LightHeavy => 105,
        Stroke.Heavy => 74, >= Stroke.LightOne => 67, _ => 44
    };

    internal static bool Cast(IEntitySource source, Player player, Stroke move, Vector2 center, NPC target,
        int damage, float factor, float push, int delay = 0, Vector2? origin = null)
    {
        if (delay == 0) delay = move switch
        {
            Stroke.Heavy => 16, Stroke.Four => 11, Stroke.LightHeavy => 12,
            Stroke.Array or Stroke.GrandArray => 13, Stroke.Execute => 14, _ => 8
        };
        int id = Projectile.NewProjectile(source, center, Vector2.Zero, ModContent.ProjectileType<ThunderStroke>(),
            Math.Max(1, (int)MathF.Round(damage * factor)), push, player.whoAmI,
            (int)move, target?.whoAmI + 1 ?? 0, delay);
        if (!Main.projectile.IndexInRange(id)) return false;
        var p = Main.projectile[id];
        var stroke = (ThunderStroke)p.ModProjectile;
        stroke.anchor = origin ?? player.MountedCenter;
        stroke.targetType = target?.type ?? 0;
        p.netUpdate = true;
        return true;
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Projectile.friendly = true;
    }
    public override void OnSpawn(IEntitySource source) =>
        Projectile.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;

    public override void SendExtraAI(BinaryWriter writer)
    {
        base.SendExtraAI(writer);
        writer.Write(anchor.X);
        writer.Write(anchor.Y);
        writer.Write(targetType);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        base.ReceiveExtraAI(reader);
        anchor = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        targetType = reader.ReadInt32();
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || After >= 21 || !Projectile.WithinRange(Owner.Center, 1150))
        {
            Projectile.Kill();
            return;
        }
        int index = (int)Projectile.ai[1] - 1;
        if (After <= 0 && Main.npc.IndexInRange(index))
        {
            var n = Main.npc[index];
            if (n.type == targetType && n.CanBeChasedBy() && n.WithinRange(Projectile.Center, 110) &&
                n.WithinRange(Owner.Center, 960) && ArtsAreaHit.Clear(Owner.MountedCenter, n))
                Projectile.Center = n.Center;
        }
        if (!Skill && !Combo && After <= 0 && Owner.HeldItem.ModItem is AzureThunder)
        {
            int face = Projectile.Center.X >= Owner.Center.X ? 1 : -1;
            Owner.ChangeDir(face);
            float sweep = (Move is Stroke.Two or Stroke.Four ? -1 : 1) * MathF.Sin(Age * MathF.PI / Delay);
            Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full,
                (Projectile.Center - Owner.Center).ToRotation() - MathHelper.PiOver2 - face * sweep * .84f);
            Owner.heldProj = Projectile.whoAmI;
        }
        if (Age == 0 && !Skill) Play(EndfieldSound.RelayCast, .33f, Heavy ? -.28f : .14f);
        if (After == 0)
        {
            if (Owner.whoAmI == Main.myPlayer) Projectile.netUpdate = true;
            bool big = Heavy || Move is Stroke.Final or Stroke.Red;
            Play(big ? EndfieldSound.RelayDrop : EndfieldSound.RelayBolt, big ? .58f : .33f, big ? .14f : .23f);
        }
        if (!Main.dedServ && After >= 0 && After < 9)
            Lighting.AddLight(Projectile.Center, new Vector3(.18f, .84f, .67f) * (1 - After / 9f));
    }

    public override bool? CanDamage() => After is >= 0 and <= 2 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        ArtsAreaHit.Inside(Projectile.Center, targetHitbox, HitRadius);
    public override bool? CanHitNPC(NPC target)
    {
        if (target.friendly || target.dontTakeDamage || target.immortal ||
            struck?.Contains(WandererTargeting.Root(target).whoAmI) == true ||
            !ArtsAreaHit.Clear(Projectile.Center, target) || !ArtsAreaHit.Clear(Owner.MountedCenter, target)) return false;
        return null;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        var root = WandererTargeting.Root(target);
        if (!(struck ??= []).Add(root.whoAmI) || Owner.whoAmI != Main.myPlayer ||
            Owner.HeldItem.ModItem is not AzureThunder) return;
        var s = Owner.GetModPlayer<ThunderPlayer>();
        bool eligible = root.lifeMax > 5 && !root.SpawnedFromStatue && root.type != NPCID.TargetDummy;
        bool first = !awarded;
        awarded = true;
        if (Combo)
        {
            if (WandererProtocolNPC.Ionized(root))
            {
                bool was = WandererProtocolNPC.Conductive(root);
                root.RequestBuffRemoval(ModContent.BuffType<WandererIonization>());
                root.AddBuff(ModContent.BuffType<WandererConductivity>(), 420);
                root.GetGlobalNPC<ThunderMark>().Double = was;
                if (eligible && first) s.Gain(12);
            }
            return;
        }
        if (Skill)
        {
            if (Move == Stroke.Red) root.AddBuff(ModContent.BuffType<WandererIonization>(), 420);
            if (eligible && first) s.Gain(6);
            return;
        }
        bool primed = WandererProtocolNPC.Ionized(root);
        if (!Heavy || s.Ascended) root.AddBuff(ModContent.BuffType<WandererIonization>(), 360);
        if (Heavy)
        {
            if (Move == Stroke.Execute) EndfieldCombat.Execute(root);
            else EndfieldCombat.AddStagger(target, 18);
            if (root.life > 0 && (primed || s.Ascended) && s.Combo.CanPulse &&
                Cast(Projectile.GetSource_FromThis(), Owner, s.Ascended ? Stroke.GrandArray : Stroke.Array,
                    target.Center, target, Owner.GetWeaponDamage(Owner.HeldItem), s.Ascended ? 2.3f : 1.45f, 3))
                s.Combo.Pulse(s.Ascended ? 38 : 152);
        }
        if (!first || !eligible) return;
        s.Gain(Heavy ? 8 : 3);
        if (Heavy) EndfieldCombat.Recover(Owner, Move == Stroke.Execute ? 50 : 24);
    }

    private void Draw(bool sprites) =>
        ThunderArt.Strike(Move, anchor, Projectile.Center, After, Delay, Projectile.identity, sprites);
    public override void DrawEndfieldFx() => Draw(false);
    public override bool PreDraw(ref Color lightColor)
    {
        Draw(true);
        return false;
    }
}
