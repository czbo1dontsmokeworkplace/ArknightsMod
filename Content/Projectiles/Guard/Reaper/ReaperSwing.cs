using System;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Skill;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper;

internal enum ScytheMove { Cut = 1, Charged, Raise, Reap, Lower }

public sealed class ReaperSwing : ModProjectile
{
    private static readonly Vector2 Grip = new(4, 70);
    private static readonly float BladeAxis = new Vector2(33, 35).ToRotation();
    private Player Owner => Main.player[Projectile.owner];
    private bool Humus => Projectile.ai[2] < 0;
    private ScytheMove Move => (ScytheMove)Math.Abs((int)Projectile.ai[2]);
    private bool Transitioning => Move is ScytheMove.Raise or ScytheMove.Lower;
    private int Age => (int)Projectile.localAI[0];
    private int Duration => Math.Clamp((int)Projectile.ai[1], 5, 600);
    private ReaperMotion.Clip Clip => ReaperMotion.Clips[(int)Move - 1];
    private Vector2 Aim => Projectile.ai[0].ToRotationVector2();
    private float Reach => Humus ? 87f : 104f;
    private int Mirror => Projectile.spriteDirection * (Owner.gravDir < 0 ? -1 : 1);
    private int Strike => Math.Clamp((int)MathF.Round(Duration * StrikePhase), 2, Duration - 2);
    private int ReturnCut => Math.Clamp((int)MathF.Round(Duration * .71f), Strike + 1, Duration - 1);
    private bool DoubleCut => !Humus && Move == ScytheMove.Charged;
    private bool IsReturn => DoubleCut && Age >= ReturnCut;
    // The hand follows La Pluma's clip on both items. Humus makes contact much earlier in the cycle.
    private float StrikePhase => Humus ? (Move == ScytheMove.Reap ? .3667f : .3f) / 1.3f : Clip.Event / Clip.Duration;
    public override string Texture => "Terraria/Images/MagicPixel";

    internal static int Encode(Item item, ScytheMove move) => (item.ModItem is HumusScythe ? -1 : 1) * (int)move;

    internal static void Transition(Player player, ScytheMove move)
    {
        int type = ModContent.ProjectileType<ReaperSwing>();
        if (player.whoAmI != Main.myPlayer || player.dead || player.noItems || player.CCed ||
            player.ownedProjectileCounts[type] != 0) return;
        Projectile.NewProjectile(player.GetSource_ItemUse(player.HeldItem), player.MountedCenter, Vector2.Zero,
            type, 0, 0, player.whoAmI, player.direction == 1 ? 0f : MathHelper.Pi, 10, Encode(player.HeldItem, move));
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.ownerHitCheck = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 610;
    }

    public override bool ShouldUpdatePosition() => false;

    private float Sample()
    {
        if (!Humus && Move == ScytheMove.Reap)
        {
            if (Age<=Strike) return MathHelper.SmoothStep(-1.28f,.98f,Age/(float)Strike);
            return MathHelper.SmoothStep(.98f,-.48f,(Age-Strike)/(float)(Duration-Strike));
        }
        float phase = Age / (float)Duration;
        if (!Transitioning)
        {
            // The blade and the sprite use different local axes. Stretch the crossing over
            // two ticks so the actual edge, rather than the recovery, is visible at 30 fps.
            float key = Move switch { ScytheMove.Cut => .385f, ScytheMove.Charged => .38f, _ => .315f };
            if (Age < Strike) phase = key * Age / Strike;
            else if (Age <= Strike + 1) phase = key + (Age - Strike) * .003f;
            else phase = MathHelper.Lerp(key + .003f, 1f, (Age - Strike - 1f) / (Duration - Strike - 1));
        }
        return ReaperMotion.At(Clip, phase);
    }

    private Vector2 Hand(float angle, bool pose)
    {
        float tilt = Math.Clamp(MathHelper.WrapAngle(angle) * .3f, -.8f, .8f);
        float arm = (Projectile.ai[0] + Mirror * tilt) * Owner.gravDir - MathHelper.PiOver2;
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        if (pose) Owner.SetCompositeArmFront(true, stretch, arm);
        return Owner.GetFrontHandPosition(stretch, arm) + Vector2.UnitY * Owner.gfxOffY;
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || Owner.CCed || Owner.noItems || Age >= Duration ||
            Owner.HeldItem.ModItem is not ReaperWeapon || Humus != (Owner.HeldItem.ModItem is HumusScythe) ||
            (Transitioning && Owner.itemAnimation > 0))
        {
            Projectile.Kill();
            return;
        }

        Projectile.localAI[0]++;
        Projectile.spriteDirection = Math.Abs(Aim.X) < .0001f ? Owner.direction : Math.Sign(Aim.X);
        Owner.ChangeDir(Projectile.spriteDirection);
        Owner.heldProj = Projectile.whoAmI;
        Projectile.rotation = Sample();
        Projectile.Center = Hand(Projectile.rotation, true);
        if (Transitioning) return;
        if (DoubleCut && Age == ReturnCut) Projectile.ResetLocalNPCHitImmunity();
        if (Age == Strike || (DoubleCut && Age == ReturnCut))
        {
            SoundEngine.PlaySound(SoundID.Item1 with { Volume = .55f, Pitch = Humus ? -.35f : IsReturn ? .45f : .16f },
                Projectile.Center);
            if (!Humus && Move == ScytheMove.Reap && Projectile.owner == Main.myPlayer)
            {
                Vector2 floor = Owner.Bottom + new Vector2(Owner.direction * 88f,0);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), floor-Vector2.UnitY*160,Vector2.Zero,
                    ModContent.ProjectileType<OperatorAreaPulse>(),Projectile.damage,Projectile.knockBack,Projectile.owner,1);
            }
            if (Projectile.owner == Main.myPlayer)
            {
                // Offensive recovery is per swing, even on a miss. The return cut is not a second use.
                var skills = Owner.GetModPlayer<WeaponPlayer>();
                if (!IsReturn && skills.Skill == 0 && skills.CurrentSkill?.ChargeType == SkillChargeType.Attack)
                    skills.OffensiveRecovery();
                if (Humus || Move != ScytheMove.Reap)
                {
                    int type = Humus ? ModContent.ProjectileType<HumusEdge>() : ModContent.ProjectileType<PlumaEdge>();
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Owner.MountedCenter + Aim * Reach,
                        Aim * (Humus ? 13f : 11f), type, Projectile.damage, Projectile.knockBack,
                        Projectile.owner, IsReturn ? -Mirror : Mirror);
                }
            }
            ReaperCuts.Swing(Owner, Aim, Reach, IsReturn ? -Mirror : Mirror, Humus, Move);
        }
    }

    public override bool? CanDamage()
    {
        if (Transitioning) return false;
        int contact = IsReturn ? ReturnCut : Strike;
        return Age >= contact && Age <= contact + 2 ? null : false;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        // Sweep a short fan over the three contact ticks. This stays a close-range, line-of-sight attack.
        Vector2 origin = Owner.MountedCenter;
        for (int i = -3; i <= 3; i++)
        {
            float entry = 0;
            Vector2 tip = origin + Aim.RotatedBy(i * .31f) * (Reach - 7f);
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                origin, tip, 17f, ref entry)) return true;
        }
        return false;
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.HitDirectionOverride = Projectile.spriteDirection;
        if (!Humus) Owner.GetModPlayer<ReaperPlayer>().ModifyCut(target, ref modifiers);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        Owner.GetModPlayer<ReaperPlayer>().OnCut(target, damageDone);
        if (damageDone > 0 && !Main.dedServ)
        {
            Vector2 at = target.Hitbox.ClosestPointInRect(Owner.MountedCenter + Aim * (Reach * .69f));
            ReaperCuts.Impact(at, Aim, Humus, Move, IsReturn);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 hand = Hand(Projectile.rotation, false);
        // Keep the keyed arm motion. On a short Terraria avatar the oversize haft otherwise
        // spends the entire wind-up below the feet. Fold back only the low side of the rotation.
        if (!Transitioning)
        {
            int age = Age - (IsReturn ? ReturnCut : Strike);
            if (age >= -2 && age <= 11)
                ReaperEdge.Arc(Owner.MountedCenter, Aim.ToRotation(), Reach, Humus,
                    Math.Min(1f, (age + 3) / 3f) * Math.Min(1f, (12 - age) / 10f), IsReturn ? -Mirror : Mirror);
        }
        float blade = MathHelper.WrapAngle(Projectile.rotation);
        if (blade < -1.35f) blade = -1.35f + (blade + 1.35f) * .18f;
        if (blade > 1.02f) blade = 1.02f + (blade - 1.02f) * .12f;
        float rotation = Projectile.ai[0] + Mirror * (blade - BladeAxis);
        if (Humus)
            ReaperCuts.DrawCutter(hand, rotation, Mirror, lightColor, Move);
        else
        {
            if (!Transitioning)
                ReaperCuts.Feathers(Owner.MountedCenter, Aim, IsReturn ? -Mirror : Mirror,
                    Age - (IsReturn ? ReturnCut : Strike), Move != ScytheMove.Cut);
            Texture2D texture = TextureAssets.Item[ModContent.ItemType<LaPlumaScythe>()].Value;
            Vector2 pivot = Grip;
            SpriteEffects flip = SpriteEffects.None;
            if (Projectile.spriteDirection < 0)
            {
                flip |= SpriteEffects.FlipHorizontally;
                pivot.X = texture.Width - pivot.X;
                rotation -= MathHelper.Pi;
            }
            if (Owner.gravDir < 0)
            {
                flip |= SpriteEffects.FlipVertically;
                pivot.Y = texture.Height - pivot.Y;
            }
            Main.EntitySpriteDraw(texture, hand - Main.screenPosition, null, lightColor, rotation, pivot, 1.35f, flip);
        }
        return false;
    }
}
