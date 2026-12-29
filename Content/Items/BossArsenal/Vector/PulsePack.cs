using System;
using ArknightsMod.Common.VisualEffects;
using ArknightsMod.Content.Items.Weapons.Phalanx;
using ArknightsMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.BossArsenal.Vector.VectorEffects;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

public sealed class PulsePack : VectorWeapon
{
    public override void SetDefaults()
    {
        // Keep the sustained output of seven 92-damage pulses per 63 frames.
        // The new 90-frame cycle puts two pulses' worth of force into the last crest.
        Item.damage = 365;
        Configure<PulseChamber>(DamageClass.Magic, PhalanxCycle.ChargeDuration, 1);
        Item.mana = 19;
        Item.channel = true;
    }

    // Like the phalanx staves, pay only for a completed charge. There is no
    // normal item-use projectile or mana cost in addition to that payment.
    public override bool CanUseItem(Player player) => false;
    public override void HoldItem(Player player)
    {
        if (Main.myPlayer != player.whoAmI || !PulseChamber.Holding(player) ||
            player.ownedProjectileCounts[Item.shoot] != 0) return;
        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter, Vector2.Zero,
            Item.shoot, 0, 0, player.whoAmI);
    }
}

public sealed class PulseChamber : VectorAttack
{
    private const int Duration = PhalanxCycle.ChargeDuration;
    private ref float Clock => ref Projectile.ai[0];
    private float Energy => Math.Clamp(Clock / Duration, 0, 1);
    internal static bool Holding(Player p) => p.active && !p.dead && !p.CCed && !p.noItems && !p.silence &&
        p.controlUseItem && !p.mouseInterface &&
        p.HeldItem.ModItem is PulsePack;

    internal static Vector2 Back(Player p) => p.MountedCenter - new Vector2(p.direction * 11, p.gravDir * 3);
    public override void SetDefaults() => Prepare(DamageClass.Magic, 4, Duration + 18);
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.HeldItem.ModItem is not PulsePack || Local && !Holding(Owner))
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = Back(Owner);
        Owner.heldProj = Projectile.whoAmI;
        float angle = Owner.direction * Owner.gravDir * (1.96f - Energy * .83f);
        Owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.ThreeQuarters, -angle);
        Owner.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, angle*.44f);
        ++Clock;
        if (!Main.dedServ)
        {
            if (Clock == 1 || Clock == 46 || Clock == 75)
                SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -.74f + Energy * 1.47f, Volume = .42f }, Projectile.Center);
            Lighting.AddLight(Projectile.Center, Color.Lerp(Ice, Amber, Energy).ToVector3() * (.18f + Energy * Energy));
        }
        if (Clock < Duration) return;
        Clock = 0;
        Projectile.localAI[0] = (Projectile.localAI[0] + 2.39996f) % MathHelper.TwoPi;
        Projectile.timeLeft = Duration + 18;
        if (!Local) return;
        Item item = Owner.HeldItem;
        if (!Owner.CheckMana(item, -1, true)) { Projectile.Kill(); return; }
        Owner.manaRegenDelay = Owner.maxRegenDelay;
        int damage = Owner.GetWeaponDamage(item);
        var source = Owner.GetSource_ItemUse(item);
        for (int layer = 0; layer < SeismicPulse.Count; ++layer)
            Projectile.NewProjectile(source, Projectile.Center, Vector2.Zero, ModContent.ProjectileType<SeismicPulse>(),
                damage, Owner.GetWeaponKnockback(item), Projectile.owner, layer, -1 - 4*layer);
        Projectile.netUpdate = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 c = Projectile.Center;
        float t = Energy, ramp = t*t;
        float collapse = 1-Math.Clamp((t-.79f)/.21f, 0, 1);
        float spin = Clock*.031f + 7*ramp + Projectile.localAI[0];
        Color hot = Color.Lerp(Ice, Amber, Math.Clamp((t-.46f)*3,0,1));
        // Three tilted compressor rings counter-rotate. Each pair of weights
        // speeds up and dives into the core just before the pressure front.
        for (int j = 0; j < 3; ++j)
        {
            float a = j*MathHelper.Pi/3 + spin*.18f;
            Vector2 longAxis = a.ToRotationVector2();
            Vector2 shortAxis = new(-longAxis.Y*.43f, longAxis.X*.43f);
            float r = (42+j*19+25*MathF.Sin(t*MathHelper.Pi))*(.14f+.86f*collapse);
            float phase = (j==1 ? -spin : spin)+j*1.7f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 node = c+(longAxis*MathF.Cos(phase)+shortAxis*MathF.Sin(phase))*r*side;
                Vector2 prev = node;
                for (int i = 1; i <= 16; ++i)
                {
                    float p = phase - i*(j==1 ? -.136f : .136f);
                    Vector2 next = c+(longAxis*MathF.Cos(p)+shortAxis*MathF.Sin(p))*r*side;
                    float f = (1-i/17f)*(.33f+.67f*t);
                    OperatorStroke.Line(prev,next,hot,16*f,.33f*f);
                    OperatorStroke.Line(prev,next,White,4*f,f);
                    prev = next;
                }
                ShpcEnergyVisuals.Bloom(node, new Vector2(22 + 25*ramp), hot);
                ShpcEnergyVisuals.Bloom(node, new Vector2(10 + 9*ramp), White);
            }
        }
        // The outer pressure bands snap inward in three successive beats.
        for (int j = 0; j < 3; j++)
        {
            float u = Math.Clamp((t-.15f-j*.21f)/.43f, 0, 1);
            if (u is 0 or 1) continue;
            float radius = (117+j*21)*(1-u*u);
            float intensity = MathF.Sin(MathHelper.Pi*u)*(.32f+.26f*j);
            Vector2 last = Vector2.UnitX;
            for (int i = 1; i <= 48; i++)
            {
                Vector2 d = (i*MathHelper.TwoPi/48).ToRotationVector2();
                if (i%8 < 6)
                {
                    OperatorStroke.Line(c+last*radius, c+d*radius, hot, 10, intensity*.23f);
                    OperatorStroke.Line(c+last*radius, c+d*radius, hot, 2, intensity);
                    if (i%8 == 0) OperatorStroke.Line(c+d*radius,c+d*(radius+12),White,4,intensity);
                }
                last = d;
            }
        }
        for (int i = 0; i < 32; ++i)
        {
            float f = (i*.618f + Clock*.023f + ramp*1.41f + i*i*.0037f) % 1;
            Vector2 d = (i*2.4f - spin*.21f).ToRotationVector2();
            float radius = (1-f*f)*(78+75*t)*(1-.67f*(1-collapse));
            float alpha = MathF.Sin(f*MathHelper.Pi)*t;
            Vector2 start = c+d*radius, end = c+d*(radius+7+24*ramp);
            OperatorStroke.Line(start,end,hot,1.2f+1.5f*t,alpha);
            OperatorStroke.Line(start,end,hot,8,alpha*.19f);
        }
        ShpcEnergyVisuals.Bloom(c, new Vector2(35+97*ramp), hot*(.55f+.31f*t));
        ShpcEnergyVisuals.Bloom(c, new Vector2(17+30*ramp), White);
        ShpcEnergyVisuals.Bloom(c, new Vector2(26 + 184*ramp, 8), hot*t);
        return false;
    }
}

public sealed class SeismicPulse : VectorAttack
{
    internal const int Count = 7;
    private const int Life = 36;
    private int Layer => (int)Projectile.ai[0];
    private bool Last => Layer == Count-1;
    private ref float Age => ref Projectile.ai[1];
    private float Radius(float time) => (428 + Layer * 39) *
        (1 - MathF.Pow(1 - Math.Clamp(time / Life, 0, 1), 2.35f));

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 740;
    public override void SetDefaults() => Prepare(DamageClass.Magic, 4, 100);
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age is >= 0 and <= Life ? null : false;

    // Test the entire band swept since the previous update. Each crest hits once.
    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Vector2 d = box.Center.ToVector2() - Projectile.Center;
        Vector2 far = new Vector2(MathF.Abs(d.X), MathF.Abs(d.Y)) + box.Size()*.5f;
        return far.Length() >= Radius(Age-1)-14 && Touches(box, Projectile.Center, Radius(Age)+14);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (!Last) return;
        modifiers.SourceDamage *= 2;
        modifiers.Knockback *= 5;
    }

    public override void AI()
    {
        if (++Age > Life || !Owner.active || Owner.dead) { Projectile.Kill(); return; }
        // Committed waves leave the moving harness one at a time. Once emitted
        // their epicentres stay where they were, even after the player moves.
        if (Age <= 0) Projectile.Center = PulseChamber.Back(Owner);
        if (Main.dedServ || Age < 0) return;
        if (Age == 0 && Layer is 0 or 3 or 6)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = Last ? .84f : .48f,
                Pitch = Last ? -.96f : -.46f+Layer*.09f }, Projectile.Center);
            if (Layer == 0 || Last)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, new Vector2(.22f,1),
                    Last ? 5.2f : 3.3f, 6, 13, 900, "PlatePulse"));
            OperatorStroke.Flash(Projectile.Center, Last ? Amber : Ice, Last ? 55 : 32);
        }
        if (Age <= 4) Lighting.AddLight(Projectile.Center, .85f, .72f, .45f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Age < 0) return false;
        Vector2 c = Projectile.Center;
        float r = Radius(Age);
        float k = MathF.Pow(1-Age/Life, .72f);
        Color tone = Last ? Amber : Layer % 2 == 0 ? new Color(255,222,164) : Ice;
        if (Age < 8)
        {
            float flash = (1-Age/8f)*(Last ? 1 : .64f);
            ShpcEnergyVisuals.Bloom(c,new Vector2(260,53)*flash,tone*flash);
            ShpcEnergyVisuals.Bloom(c,new Vector2(98)*flash,White*flash);
        }
        Vector2 prev = Vector2.UnitX;
        int segments = Math.Clamp((int)(r/6),36,96);
        for (int j=1; j<=segments; ++j)
        {
            Vector2 d = (j*MathHelper.TwoPi/segments).ToRotationVector2();
            Vector2 a = c+prev*r, b = c+d*r;
            OperatorStroke.Line(a,b,tone,(Last ? 44 : 18)*k,(Last ? .28f : .14f)*k);
            OperatorStroke.Line(a,b,tone,(Last ? 7 : 2.5f)*k,k*.94f);
            if ((j+Layer)%5 < 3)
                OperatorStroke.Line(a-prev*9,b-d*9,White,1.7f,.59f*k);
            if (Last && j%3==0)
                OperatorStroke.Prism(b-d*29*k,b+d*7*k,tone,5*k,k);
            prev = d;
        }
        return false;
    }
}
