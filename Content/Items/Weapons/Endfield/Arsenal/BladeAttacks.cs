using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Arsenal;

internal enum Rune { Boil, Eruption, Dusk, Phantom, Winter, Requiem, Furnace, Demon, Infusion }

public abstract class BladeAttack : ModProjectile, IEndfieldFx
{
    public override string LocalizationCategory => "Projectiles.FieldBlades";
    protected Player Owner => Main.player[Projectile.owner];
    protected Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX);
    protected int Age;
    protected readonly HashSet<int> Hits = new();
    private int previousImmunity;
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.timeLeft = 905;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.friendly = Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void SendExtraAI(BinaryWriter writer) => writer.Write((ushort)Age);
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Age = Math.Min(900, (int)reader.ReadUInt16());
        Projectile.timeLeft = 905 - Age;
    }
    public override bool? CanHitNPC(NPC target)
    {
        if (target.friendly || target.dontTakeDamage || target.immortal ||
            Hits.Contains(Perlica.WandererTargeting.Root(target).whoAmI) ||
            !Yvonne.ArtsAreaHit.Clear(Projectile.Center, target)) return false;
        return target.immune[Projectile.owner] > 0 ? Owner.CanNPCBeHitByPlayerOrPlayerProjectile(target, Projectile) : null;
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        previousImmunity = target.immune[Projectile.owner];
        if (this is FieldSlash && EndfieldCombat.Staggered(target)) modifiers.SourceDamage *= 1.7f;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (previousImmunity > 0) target.immune[Projectile.owner] = Math.Max(previousImmunity, target.immune[Projectile.owner]);
        Hits.Add(Perlica.WandererTargeting.Root(target).whoAmI);
    }
    protected void Play(SoundStyle style, float volume, float pitch = 0)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(style with {Volume = volume, Pitch = pitch}, Projectile.Center);
    }
    public abstract void DrawEndfieldFx();
}

public sealed class FieldSlash : BladeAttack
{
    private int Move => (int)Projectile.ai[0];
    private bool Cold => Move >= 11;
    private bool Heavy => Move is 4 or 8 or 14;
    private int Frames => Math.Clamp((int)Projectile.ai[1],8,150);
    private bool released, awarded;
    private float Time => Age / (float)Frames;
    private float Cut => BladeMotion.Cut(Move, Time);
    private Vector2 Root => Owner.MountedCenter;
    private void Spawn(Rune rune, Vector2 point, float power, NPC target = null)
    {
        if (Projectile.owner != Main.myPlayer) return;
        int arg = rune == Rune.Demon ? Move - 5 : target?.whoAmI + 1 ?? 0;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), point, Axis, ModContent.ProjectileType<BladeSigil>(),
            Math.Max(1, (int)(Projectile.ai[2] * power)), 2, Projectile.owner, (int)rune, arg, target?.type ?? 0);
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.CCed || Owner.noItems || Owner.HeldItem.ModItem is not FieldBlade blade ||
            blade.Frost != Cold || ++Age > Frames) { Projectile.Kill(); return; }
        Projectile.Center = Root;
        Owner.ChangeDir(Axis.X < 0 ? -1 : 1);
        Owner.heldProj = Projectile.whoAmI;
        BladePose pose = BladeMotion.Pose(Axis, Move, Time);
        Projectile.rotation = pose.Angle;
        float arm = Projectile.rotation * Owner.gravDir - MathHelper.PiOver2;
        Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, arm);
        if (Cold) Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, arm);
        if (Age == Math.Max(1,(int)(Frames * BladeMotion.Window(Move).Start)))
            Play(Cold ? EndfieldSound.RimeSwing : EndfieldSound.ForgeSwing, .66f, Heavy ? -.19f : (Move % 3 - 1) * .06f);
        if (Heavy && Age == (int)Math.Ceiling(Frames * BladeMotion.Window(Move).End))
            Play(Cold ? EndfieldSound.RimeBurst : EndfieldSound.ForgeBurst, .38f, -.22f);
        if (!Main.dedServ) Lighting.AddLight(Root + pose.Tip * .67f,
            Cold ? new Vector3(.07f,.35f,.55f) : new Vector3(.65f,.19f,.04f));
        if (Move is < 5 or > 10 || Cut < .43f || released || Projectile.owner != Main.myPlayer) return;
        released = true;
        Vector2 at = Perlica.WandererTargeting.ClampPoint(Root, Root + Axis * 112, 112);
        if (Move is 9 or 10) Spawn(Move == 10 ? Rune.Eruption : Rune.Furnace, at, Move == 10 ? 1.2f : .6f);
        else Spawn(Rune.Demon, at, Move == 8 ? 1.75f : .8f);
    }
    public override bool? CanDamage() => Cut > 0 && BladeMotion.Cut(Move, (Age - 1f) / Frames) < 1 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        // Resample the pose, including the projected ellipse and the thrust's variable length.
        var (start, end) = BladeMotion.Window(Move);
        float lo = Math.Max(start, (Age - 1f) / Frames), hi = Math.Min(end, Time);
        if (hi < lo) return false;
        Vector2 axis = Axis, root = Root;
        float dist = 0;
        if (Move == 3 && Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(),
            root + BladeMotion.Cross(axis, BladeMotion.Cut(Move, lo)),
            root + BladeMotion.Cross(axis, BladeMotion.Cut(Move, hi)), 20, ref dist)) return true;
        int steps = Math.Max(1, (int)MathF.Ceiling((hi - lo) / (end - start) * (Move is 8 or 12 ? 142 : 62)));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 tip = root + BladeMotion.Pose(axis, Move, MathHelper.Lerp(lo, hi, i / (float)steps)).Tip;
            dist = 0;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), root, tip, Cold ? 34 : 24, ref dist)) return true;
        }
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        base.OnHitNPC(target, hit, damageDone);
        if (Projectile.owner != Main.myPlayer) return;
        var s = Owner.GetModPlayer<BladePlayer>().State(Cold);
        if (EndfieldCombat.Staggered(target)) { EndfieldCombat.Execute(target); EndfieldCombat.Recover(Owner,30); }
        else EndfieldCombat.AddStagger(target, Heavy ? 20 : 4);
        if (Cold) target.AddBuff(BuffID.Frostburn, 120);
        else target.AddBuff(BuffID.OnFire, 120);
        if (!awarded && Yvonne.ArtsTyrantPlayer.Rewards(target))
        {
            s.Gain(Heavy ? 28 : Move is 9 or 10 ? 21 : 10);
            awarded = true;
        }
        if (Hits.Count != 1) return;
        if (!Cold && (Heavy || Move == 2)) s.Stacks = Math.Min(4,s.Stacks+1);
        if (Cold && Heavy && s.Secret > 0)
        {
            s.Secret = 0;
            Spawn(Rune.Phantom, target.Center, 3.1f, target);
        }
        if (s.Combo.CanPulse && Move is not (9 or 10))
        {
            s.Combo.Pulse(120);
            Spawn(Cold ? Rune.Winter : Rune.Boil, target.Center, Cold ? 2.1f : 1.7f, target);
            if (!Cold) s.Stacks = Math.Min(4,s.Stacks+1);
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        BladeArt.DrawBlade(Owner,Axis,Move,Time);
        return false;
    }
    public override void DrawEndfieldFx() => BladeArt.Sweep(Root,Axis,Move,Time,Projectile.identity);
}

public sealed class BladeSigil : BladeAttack
{
    private Rune Kind => (Rune)(int)Projectile.ai[0];
    private int Argument => (int)Projectile.ai[1];
    private bool Cold => Kind is Rune.Phantom or Rune.Winter or Rune.Requiem or Rune.Infusion;
    private int Duration => Kind switch
    {
        Rune.Dusk or Rune.Infusion => 900, Rune.Requiem => 114, Rune.Demon => 22,
        Rune.Phantom => 42, Rune.Boil or Rune.Furnace => 40, _ => 52
    };

    private int Pulse => Kind switch
    {
        Rune.Requiem => Age >= 86 ? 86 : Age >= 50 ? 50 : 21,
        Rune.Eruption when Age >= 22 => 22,
        Rune.Eruption or Rune.Furnace => Age >= 13 ? 13 : 5,
        Rune.Winter => 21, Rune.Dusk => 22, Rune.Phantom => 13, Rune.Demon => 8, _ => 5
    };

    private int Radius => Kind switch
    {
        Rune.Requiem => 210, Rune.Dusk => 184, Rune.Winter => 122,
        Rune.Eruption => 140, Rune.Phantom => 105, _ => 88
    };

    public override void AI()
    {
        if (!Owner.active || Owner.dead || ++Age > Duration ||
            (Kind == Rune.Requiem && Owner.HeldItem.ModItem is not Khravengger) ||
            (Kind == Rune.Dusk && Owner.HeldItem.ModItem is not ForgeScathe))
        {
            Projectile.Kill();
            return;
        }
        if (Kind is Rune.Infusion or Rune.Dusk) Projectile.Center = Owner.MountedCenter;
        if (Kind == Rune.Infusion)
        {
            Projectile.friendly = false;
            if (Projectile.owner == Main.myPlayer && Owner.GetModPlayer<BladePlayer>().State(true).Secret == 0)
                Projectile.Kill();
            else if (Age == 1) Play(EndfieldSound.RimeBloom, .42f, .31f);
            return;
        }

        if (Kind is Rune.Phantom or Rune.Winter or Rune.Boil && Age <= Pulse && Main.npc.IndexInRange(Argument - 1))
        {
            NPC target = Main.npc[Argument - 1];
            if (target.active && target.type == (int)Projectile.ai[2] && target.WithinRange(Projectile.Center, 40)
                && Yvonne.ArtsAreaHit.Clear(Projectile.Center, target)) Projectile.Center = target.Center;
        }
        if (Age == 1 && Kind == Rune.Dusk) Play(EndfieldSound.ForgeAwaken, .83f);
        if (Age == 1 && Kind == Rune.Requiem) Play(EndfieldSound.RimeBloom, .8f);
        if (Age == Pulse)
        {
            Hits.Clear();
            Array.Clear(Projectile.localNPCImmunity);
            if (Kind == Rune.Demon) Play(EndfieldSound.ForgeSwing, .44f, -.29f);
            else
            {
                bool small = Kind is Rune.Furnace or Rune.Eruption && Age < 22;
                Play(Cold ? EndfieldSound.RimeBurst : EndfieldSound.ForgeBurst, small ? .40f : .74f,
                    Pulse == 86 ? -.31f : small ? .18f : .06f);
            }
        }
        if (!Main.dedServ && Math.Abs(Age - Pulse) < 5)
            Lighting.AddLight(Projectile.Center, Cold ? new Vector3(.25f, .65f, .9f) : new(.9f, .31f, .06f));
    }

    public override bool? CanDamage() => Kind != Rune.Infusion && Age >= Pulse && Age < Pulse + 3 ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Vector2 c = Projectile.Center;
        if (Kind != Rune.Demon) return Yvonne.ArtsAreaHit.Inside(c, box, Radius);
        Vector2 reach = ForgeArt.SwordAngle(Axis, Argument).ToRotationVector2() * (Argument == 3 ? 132 : 108);
        float dist = 0;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), c - reach, c + reach, 52, ref dist);
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        base.ModifyHitNPC(target, ref modifiers);
        if ((Kind == Rune.Requiem && Pulse == 86) || (Kind == Rune.Eruption && Pulse == 22))
            modifiers.SourceDamage *= 2;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        base.OnHitNPC(target, hit, damageDone);
        if (Projectile.owner != Main.myPlayer) return;
        target.AddBuff(Cold ? BuffID.Frostburn : BuffID.OnFire, 180);
        if (Cold && !target.boss && target.knockBackResist > 0) target.AddBuff(BuffID.Chilled, 120);
        EndfieldCombat.AddStagger(target, Kind is Rune.Furnace or Rune.Eruption && Pulse < 22 ? 5 : 10);
    }

    public override bool PreDraw(ref Color lightColor) => false;

    public override void DrawEndfieldFx()
    {
        Vector2 c = Projectile.Center;
        int seed = Projectile.identity;
        switch (Kind)
        {
            case Rune.Boil: ForgeArt.Boil(c, Axis, Age, seed); break;
            case Rune.Furnace:
            case Rune.Eruption: ForgeArt.Furnace(c, Axis, Age, seed, Kind == Rune.Eruption); break;
            case Rune.Dusk: ForgeArt.Halo(c, Vector2.UnitX * Owner.direction, Age, seed); break;
            case Rune.Demon: ForgeArt.DemonSword(c, Axis, Age, Argument); break;
            case Rune.Phantom: RimeArt.Phantom(c, Axis, Age, seed); break;
            case Rune.Winter: RimeArt.Winter(c, Axis, Age, seed); break;
            case Rune.Requiem: RimeArt.Requiem(c, Axis, Age, seed); break;
            case Rune.Infusion when Owner.HeldItem.ModItem is Khravengger:
                BladeArt.Infusion(c, Vector2.UnitX * Owner.direction, Age);
                break;
        }
    }
}
