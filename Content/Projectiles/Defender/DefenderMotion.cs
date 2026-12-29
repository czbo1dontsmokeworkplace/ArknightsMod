using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Defender;

public sealed partial class DefenderHoldout
{
    // Capture the choice only once. End-of-magazine, skill timeout or network delay
    // must not swap the held weapon halfway through the swing.
    private enum Motion : byte
    {
        Cut, Bash, Spin, Flail, Hook, Drill, Vent, Tome, Keys, Horn, Serve,
        Spear, TripleCut, SawArm, Sweep
    }

    private Motion motion;
    private float phase, extension;
    private Vector2 hitStart, hitEnd;
    private float hitWidth;
    private bool contact, previousContact;
    private Vector2 previousHead;
    private bool IsChain => motion is Motion.Flail or Motion.Hook;
    private bool IsDevice => motion is Motion.Vent or Motion.Tome or Motion.Keys or Motion.Horn;
    private bool IsShieldStrike => motion is Motion.Bash or Motion.Spin;
    private bool IsTwoHanded => motion is Motion.Spear or Motion.Drill || Owner.HeldItem.ModItem?.Name == "MudrockHammer";

    private Motion ChooseMotion(Player p)
    {
        bool second = DefenderRules.Skill(p, 1);
        return p.HeldItem.ModItem.Name switch
        {
            "NoirShield" or "BisonShield" or "BubbleMaul" => Motion.Bash,
            "DN_Weapon" when shieldBash => Motion.Bash,
            "AuroraAxe" => second ? Motion.Spear : Motion.Bash,
            "HoshigumaBlazingBlade" => second ? Motion.TripleCut : Motion.Spin,
            "CementMaul" => Motion.Drill,
            "HeavyrainBlade" => Motion.Flail,
            "UnderflowBlade" => (attackSequence & 1) == 1 ? Motion.Bash : Motion.Hook,
            "AsbestosBlade" => Motion.Vent,
            "ShalemBlade" => Motion.Tome,
            "CzernyBlade" => Motion.Keys,
            "BasslineBlade" => Motion.Horn,
            "YuBlade" when !DefenderRules.SkillActive(p) => Motion.Serve,
            "EunectesAxe" when DefenderRules.Skill(p, 2) => Motion.SawArm,
            "MudrockHammer" when second || DefenderRules.Skill(p, 2) => Motion.Sweep,
            _ => Motion.Cut
        };
    }

    private static float Unit(float t, float from, float to) =>
        MathHelper.Clamp((t - from) / (to - from), 0f, 1f);

    private static float Ease(float t, float from, float to) =>
        MathHelper.SmoothStep(0f, 1f, Unit(t, from, to));

    // Late acceleration, maximum speed at 75%, zero speed at both ends.
    private static float Drive(float t, float from, float to)
    {
        float x = Unit(t, from, to);
        return x * x * x * x * (5f - 4f * x);
    }

    // OnAttack / clip length from the local Front tracks. Use an entire cycle
    // for Nian (Begin + Loop), and the first event for the three-cut sequence.
    private float StrikeBeat(string name) => name switch
    {
        "NoirShield" => .400f, "BeagleWeapon" => .500f, "CardiWeapon" => .467f,
        "CuoraWeapon" => .433f, "CroissantHammer" => .600f, "BisonShield" => .457f,
        "HeavyrainBlade" => .433f, "NianWeapon" => .300f, "LutonHammer" => .467f,
        "Vulcan_Weapon" => .571f, "MudrockHammer" => motion == Motion.Sweep ? .500f : .396f,
        "DN_Weapon" => shieldBash ? .500f : .404f, "AsbestosBlade" => .500f,
        "ShalemBlade" => .520f, "CzernyBlade" => .292f, "HoshigumaBlazingBlade" => .208f,
        "BubbleMaul" => .367f, "AuroraAxe" => motion == Motion.Spear ? .150f : .440f,
        "CementMaul" => .340f, "EunectesAxe" => motion == Motion.SawArm ? .378f : .292f,
        "MatterhornBlade" => .375f, "PhilaeBlade" => .479f, "BasslineBlade" => .375f,
        "UnderflowBlade" => .354f, "YuBlade" => .313f, "SanbyBlade" => .188f,
        _ => .4f
    };

    private float beat;
    private bool sweeping;
    private Vector2 previousHand;
    private float previousAngle;

    // Wind up, accelerate into contact, check the movement, then release.
    // Time is always measured in the existing item animation, never in draw frames.
    private float WeaponAngle(Player p, float t)
    {
        phase = t;
        string name = p.HeldItem.ModItem.Name;
        if (DefenderRules.IsSentinel(p.HeldItem) || DefenderRules.IsFortress(p.HeldItem)) return aim;
        beat = StrikeBeat(name);
        float width = Math.Min(beat * .86f, Math.Max(.18f, 4f / duration));
        float prime = beat - width * .78f;
        float thrust = Drive(t, prime, beat + width * .22f);
        float kick = Ease(t, beat + .04f, beat + .11f);
        float retreat = Ease(t, beat + .14f, Math.Min(.98f, beat + .43f));
        extension = (thrust - .085f * kick) * (1 - retreat);

        float Stroke(float rest, float windup, float through)
        {
            float pull = Ease(t, 0f, prime);
            float swing = Drive(t, prime, beat + width * .14f);
            float angle = MathHelper.Lerp(MathHelper.Lerp(rest, windup, pull), through, swing);
            angle -= (through - windup) * .075f * kick;
            return MathHelper.Lerp(angle, rest, retreat);
        }
        float rotation = motion switch
        {
            Motion.Bash or Motion.Spin or Motion.Vent or Motion.Tome or Motion.SawArm => 0,
            Motion.Drill => .14f - extension * .2f,
            Motion.Flail or Motion.Hook => Stroke(.27f, -1.68f, .06f),
            Motion.Keys => Stroke(.52f, -.68f, .32f),
            Motion.Horn => Stroke(.73f, -1.12f, .62f),
            Motion.Serve => .56f - extension * .62f,
            Motion.Spear => .18f - extension * .21f,
            // Three independent strokes with short catches. Single-hit immunity
            // still belongs to the whole attack, not to each visible stroke.
            Motion.TripleCut => -1.12f + 2.24f * (Ease(t, .15f, .266f)
                - Ease(t, .266f, .359f) + Ease(t, .359f, .475f)) - .94f * Ease(t, .48f, .74f),
            Motion.Sweep => Stroke(.12f, -2.5f, .15f) - .72f * MathF.Sin(MathHelper.Pi * retreat),
            _ => name switch
            {
                "BeagleWeapon" => 0,
                "CardiWeapon" => Stroke(.65f, 1.06f, -.54f),
                "CuoraWeapon" => Stroke(.28f, -2.63f, .34f),
                "DN_Weapon" => Stroke(-.1f, -2.12f, .45f),
                "Vulcan_Weapon" => Stroke(-.65f, -2.25f, .42f),
                "CroissantHammer" => Stroke(.17f, -2.24f, .14f),
                "LutonHammer" => Stroke(.33f, -1.93f, .31f),
                "MudrockHammer" => Stroke(.10f, -1.84f, .12f),
                "EunectesAxe" => Stroke(-.66f, -2.52f, .16f),
                "MatterhornBlade" => Stroke(.35f, -1.69f, .31f),
                "PhilaeBlade" => Stroke(.23f, -1.94f, .24f),
                "NianWeapon" => Stroke(-2.96f, -2.35f, .42f),
                "SanbyBlade" => Stroke(.32f, -1.77f, .29f),
                "YuBlade" => Stroke(.21f, -2.14f, .32f),
                _ => 0f
            }
        };
        return aim + rotation * p.direction;
    }

    // Test the intermediate blade poses on fast downswing ticks. Testing the
    // chord between two tips alone would lose the outside of the arc.
    private bool SweptBladeTouches(Rectangle box)
    {
        if (!sweeping) return false;
        float delta = MathHelper.WrapAngle(bladeRotation - previousAngle);
        float length = Vector2.Distance(hitStart, hitEnd);
        int steps = Math.Clamp((int)MathF.Ceiling((Math.Abs(delta) * length
            + Vector2.Distance(previousHand, hitStart)) / (hitWidth * .75f)), 1, 20);
        for (int i = 1; i < steps; i++)
        {
            float f = (float)i / steps;
            Vector2 from = Vector2.Lerp(previousHand, hitStart, f);
            Vector2 to = from + (previousAngle + delta * f).ToRotationVector2() * length;
            float distance = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), from, to, hitWidth, ref distance)) return true;
        }
        return false;
    }

    private void FrontPose(Player p, float reach, float offset, float tilt)
    {
        Vector2 axis = aim.ToRotationVector2();
        Projectile.Center = p.MountedCenter + axis * reach + new Vector2(-axis.Y, axis.X) * offset * p.direction;
        Projectile.rotation = aim + (p.direction < 0 ? MathHelper.Pi : 0f) + tilt * p.direction;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, aim * p.gravDir - MathHelper.PiOver2);
    }

    private void UpdateContact(Player p)
    {
        string name = p.HeldItem.ModItem.Name;
        Vector2 axis = aim.ToRotationVector2();
        Vector2 blade = bladeRotation.ToRotationVector2();
        float reach = DefenderRules.WeaponLength(p.HeldItem) - 12;
        previousHand = hitStart;
        previousHead = hitEnd;
        previousAngle = (hitEnd - hitStart).ToRotation();
        sweeping = false;
        previousContact = contact;
        contact = false;
        if (!Attacking)
        {
            if (p.GetModPlayer<EunectesDashPlayer>().Dashing)
            {
                FrontPose(p, name == "BubbleMaul" ? 32 : 21, 0, 0);
                return;
            }
            if (name == "BubbleMaul" && DefenderRules.Skill(p, 1))
            {
                float lift = MathHelper.Clamp(DefenderRules.SkillTime(p) / 21f, 0, 1);
                float raised = MathF.Sin(MathHelper.Pi * lift);
                FrontPose(p, 23, -17 * raised, -.37f * raised);
            }
            return;
        }
        float t = phase;
        hitWidth = 22;
        hitStart = hand;
        hitEnd = hand + blade * reach;
        float lead = Math.Max(.12f, 2f / duration);
        contact = t >= beat - lead && t <= beat + .13f;
        if (motion == Motion.TripleCut) contact = t >= .13f && t <= .51f;
        if (IsShieldStrike)
        {
            float e = extension;
            float brace = Ease(t, 0, beat * .55f) * (1f - Ease(t, beat * .55f, beat));
            float distance = motion == Motion.Spin ? 40f : name == "BisonShield" ? 44f : 48f;
            float tilt = motion == Motion.Spin ? MathHelper.TwoPi * Ease(t, .03f, .46f) : -.33f * (1 - e) - .14f * brace;
            FrontPose(p, MathHelper.Lerp(8, distance, e) - 5f * brace, 4f * (1 - e), tilt);
            // The shield travels through the space immediately in front of the hand.
            hitStart = Projectile.Center - axis * 13;
            hitEnd = Projectile.Center + axis * 10;
            hitWidth = motion == Motion.Spin ? 36f : 32f;
            contact = e > .26f;
        }
        else if (IsChain)
        {
            // The wrist leads the weight. Extend only during the outward stroke.
            float a = MathHelper.Lerp(-1.84f, .10f, Drive(t, beat - .16f, beat + .032f));
            float taut = Ease(t, .02f, beat - .05f) - Ease(t, beat + .09f, beat + .43f);
            float local = MathHelper.Lerp(.29f, a, taut);
            hitEnd = hand + (aim + local * p.direction).ToRotationVector2() * (22f + (reach - 22f) * taut);
            contact = t >= beat - lead && t <= beat + .14f;
            hitStart = previousContact && Vector2.DistanceSquared(previousHead, hitEnd) < 110f * 110f ? previousHead : hitEnd - axis * 2f;
            if (hitStart == hitEnd) hitStart -= axis;
            hitWidth = motion == Motion.Flail ? 28f : 20f;
        }
        else if (IsDevice)
        {
            FrontPose(p, 17 + 9 * extension, motion == Motion.Horn ? 2 : 0, .1f * (1 - extension));
            hitStart = Projectile.Center + new Vector2(0, motion == Motion.Horn ? -10 : motion == Motion.Vent ? 6 : 0);
            hitEnd = hitStart + axis * (9 + extension * 33);
            hitWidth = 29;
            contact = extension > .48f;
            if (motion == Motion.Vent || motion == Motion.Tome)
                p.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, aim - MathHelper.PiOver2 + extension * p.direction);
        }
        else if (motion is Motion.Drill or Motion.Serve or Motion.SawArm)
        {
            hand += axis * (18f * extension - 7f);
            hitStart = hand;
            hitEnd = hand + blade * (motion == Motion.SawArm ? 55 : reach);
            contact = extension > .35f;
            if (motion == Motion.SawArm) hitWidth = 31;
        }
        else if (motion == Motion.Spear)
        {
            hand -= axis * (12f * (1f - extension));
            hitStart = hand;
            hitEnd = hand + blade * reach;
            contact = extension > .64f;
        }
        else sweeping = previousContact && contact && name != "BeagleWeapon"
            && Vector2.DistanceSquared(previousHand, hand) < 64f * 64f;
        if (IsTwoHanded)
            p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, bladeRotation * p.gravDir - MathHelper.PiOver2 + .13f * p.direction);
    }
}
