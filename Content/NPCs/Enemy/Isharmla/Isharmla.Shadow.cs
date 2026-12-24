using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    internal const int SoloDashLock = 62, SoloDashStart = 98, SoloDashDuration = 26;
    private int soloFacing;

    // Shared with the echo so both tells describe the very same motion that deals damage.
    internal static float ShadowDashProgress(float time)
    {
        float x = MathHelper.Clamp(time / SoloDashDuration, 0, 1);
        // Fast mid-pass, with short acceleration and a visibly controlled stop.
        return x * x * (3 - 2 * x);
    }

    internal bool SoloDashWarning => Transition == 0 && Attack == 2 && Stage is TideStage.Cantor or TideStage.LastSong
        && StepBeat is >= SoloDashLock and < SoloDashStart && DashDirection.LengthSquared() > 1;

    private void ShadowPincer(Player player, bool fierce)
    {
        int beat = StepBeat;
        int pass = Cast / (fierce ? 144 : 180);
        int side = (pass & 1) == 0 ? PhraseSide : -PhraseSide;
        bool cross = fierce && (pass & 1) == 1;

        if (beat < SoloDashLock)
        {
            // Clear the previous locked lane on both ends. Never adjust it once advertised.
            DashDirection = Vector2.Zero;
            Vector2 slot = Intercept(player, 8) + new Vector2(side * 620, cross ? -350 : -75);
            Hover(slot, .17f, 30);
            if (beat >= 47) NPC.velocity *= MathHelper.Lerp(.91f, .64f, (beat - 47) / 15f);
        }
        if (beat == SoloDashLock)
        {
            NPC.velocity = Vector2.Zero;
            if (Authority)
            {
                Vector2 focus = Intercept(player, 14);
                Aim = NPC.Center;
                DashDirection = PassEnd(Aim, focus, -side) - Aim;
                Vector2 start = IsharmlaRules.BoundedAim(focus + new Vector2(-side * 610, cross ? -330 : 375));
                Vector2 end = PassEnd(start, focus, side);
                int warning = SoloDashStart - SoloDashLock + (cross ? 0 : fierce ? 17 : 28);
                IsharmlaShadow.Spawn(this, start, end, warning, fierce ? TideDamage.Shot : TideDamage.Spray);
                NPC.netUpdate = true;
            }
            IsharmlaPresentation.Cue(0, NPC.Center);
        }
        if (beat >= SoloDashLock && beat < SoloDashStart)
        {
            NPC.velocity = Vector2.Zero;
            Gesture = MathHelper.Lerp(.35f, 1f, IsharmlaRules.Smooth((beat - SoloDashLock) / (float)(SoloDashStart - SoloDashLock)));
        }
        else if (beat is >= SoloDashStart and < SoloDashStart + SoloDashDuration)
        {
            int age = beat - SoloDashStart;
            NPC.velocity = DashDirection * (ShadowDashProgress(age + 1) - ShadowDashProgress(age));
            Gesture = MathHelper.Lerp(.7f, .1f, age / (float)SoloDashDuration);
            if (beat == SoloDashStart + 3) IsharmlaPresentation.Cue(2, NPC.Center);
        }
        else if (beat >= SoloDashStart + SoloDashDuration)
        {
            // Leave a genuine recovery beat; do not spawn old wake bullets under the next tell.
            Hover(Intercept(player, 7) + new Vector2(-side * 500, -245), .085f, 18);
            Gesture = MathHelper.Lerp(Gesture, 0, .20f);
        }

        static Vector2 PassEnd(Vector2 start, Vector2 focus, int fallbackSide)
        {
            Vector2 axis = (focus - start).SafeNormalize(new Vector2(fallbackSide, 0));
            Vector2 end = IsharmlaRules.BoundedAim(focus + axis * 490);
            // Bound per-update travel even if a fast player ran away during setup.
            return Vector2.DistanceSquared(start, end) > 1340f * 1340f ? start + (end - start).SafeNormalize(axis) * 1340f : end;
        }
    }

    private void SmoothSoloPosture(Player player)
    {
        bool committed = SoloDashWarning || Dashing;
        float look = committed ? DashDirection.X : player.Center.X - NPC.Center.X;
        float threshold = committed ? 12 : 110;
        if (soloFacing == 0) soloFacing = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
        if (Math.Abs(look) > threshold) soloFacing = Math.Sign(look);
        NPC.spriteDirection = soloFacing;
        float lean = MathHelper.Clamp(NPC.velocity.X * (Dashing ? .012f : .009f), -.38f, .38f);
        if (SoloDashWarning) lean -= soloFacing * .11f * Gesture;
        Lean = MathHelper.Lerp(Lean, lean, Dashing ? .24f : .105f);
    }
}

// A bound projectile keeps the echo out of the boss list and syncs its fixed lane to every client.
// No contact hitbox during the windup or fade; no random target selection on a client.
public sealed class IsharmlaShadow : ModProjectile
{
    private static readonly Color EchoTint = new Color(149, 206, 255);
    private Vector2 start, end;
    private int encounter, age;
    private bool bound;
    private int BossSlot => (int)Projectile.ai[0];
    internal bool OwnedBy(Isharmla owner) => BossSlot == owner.NPC.whoAmI && encounter == owner.Encounter;
    private Isharmla Boss => Main.npc.IndexInRange(BossSlot)
        && Main.npc[BossSlot] is { active: true, ModNPC: Isharmla boss } && boss.Encounter == encounter
        && boss.Serial == (int)Projectile.ai[2] && boss.Transition == 0 && !boss.Cleaning && boss.MissingPlayers == 0 ? boss : null;
    private int Warning => (int)Projectile.ai[1];
    private int DashAge => age - Warning;
    private bool Armed => DashAge >= 2 && DashAge < Isharmla.SoloDashDuration - 2;

    public override string Texture => Isharmla.Root + "Human";
    public override void SetDefaults()
    {
        Projectile.width = 66;
        Projectile.height = 78;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.netImportant = true;
        Projectile.timeLeft = 220;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void Spawn(Isharmla owner, Vector2 origin, Vector2 destination, int warning, int damage)
    {
        if (!owner.Authority || owner.Cleaning || Vector2.DistanceSquared(origin, destination) < 120 * 120) return;
        int index = Projectile.NewProjectile(owner.NPC.GetSource_FromAI(), origin, Vector2.Zero,
            ModContent.ProjectileType<IsharmlaShadow>(), damage, 0, Main.myPlayer, owner.NPC.whoAmI, warning, owner.Serial);
        if (!Main.projectile.IndexInRange(index)) return;
        var p = Main.projectile[index];
        var echo = (IsharmlaShadow)p.ModProjectile;
        echo.start = origin;
        echo.end = destination;
        echo.encounter = owner.Encounter;
        echo.bound = true;
        p.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.WriteVector2(start);
        writer.WriteVector2(end);
        writer.Write(encounter);
        writer.Write(age);
        writer.Write(bound);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        start = reader.ReadVector2();
        end = reader.ReadVector2();
        encounter = reader.ReadInt32();
        age = reader.ReadInt32();
        bound = reader.ReadBoolean();
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => bound && Armed && Boss != null ? null : false;
    public override bool CanHitPlayer(Player target) => bound && Armed && Boss != null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!bound || !Armed || Boss == null) return false;
        if (projHitbox.Intersects(targetHitbox)) return true;
        Vector2 previous = Vector2.Lerp(start, end, Isharmla.ShadowDashProgress(DashAge - 1));
        float point = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.Location.ToVector2(),
            new Vector2(targetHitbox.Width, targetHitbox.Height), previous, Projectile.Center,
            46, ref point);
    }
    public override void AI()
    {
        if (!bound || Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        age++;
        Projectile.Center = Vector2.Lerp(start, end, Isharmla.ShadowDashProgress(DashAge));
        if (DashAge == 3) IsharmlaPresentation.Cue(2, Projectile.Center);
        if (DashAge == Isharmla.SoloDashDuration && !Main.dedServ) TidalParticles.Burst(Projectile.Center, 12);
        if (DashAge >= Isharmla.SoloDashDuration + 18) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!bound || Boss == null) return false;
        Vector2 axis = (end - start).SafeNormalize(Vector2.UnitX);
        int facing = axis.X < 0 ? -1 : 1;
        float appear = IsharmlaRules.Smooth(age / 14f);
        float disappear = 1f - IsharmlaRules.Smooth((DashAge - Isharmla.SoloDashDuration) / 18f);
        if (DashAge < 0)
            IsharmlaPresentation.DrawPincerLane(start, end, EchoTint, IsharmlaDragon.DashGuideOpacity(age, Warning), true);
        for (int i = 3; i >= 1 && DashAge >= 0; i--)
        {
            Vector2 afterimage = Vector2.Lerp(start, end, Isharmla.ShadowDashProgress(DashAge - i * 2));
            IsharmlaPresentation.DrawSinger(Main.spriteBatch, afterimage, Main.screenPosition, IsharmlaHumanAnimation.EchoFrame(DashAge - i * 2, Warning), facing, 0, axis.X * .29f,
                EchoTint * (appear * disappear * .105f), true);
        }
        float gesture = DashAge < 0 ? .35f + .55f * appear : .06f;
        float lean = axis.X * (DashAge < 0 ? -.10f : .29f);
        IsharmlaPresentation.DrawSinger(Main.spriteBatch, Projectile.Center, Main.screenPosition, IsharmlaHumanAnimation.EchoFrame(DashAge, Warning), facing, gesture, lean,
            EchoTint * (appear * disappear * (Armed ? .83f : .60f)), true);
        return false;
    }
}
