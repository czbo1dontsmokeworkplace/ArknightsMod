using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

internal static class OperatorRideCatalog
{
    internal const int Bagpipe = 12;

    internal static int MountType(int operatorId) =>
        operatorId == Bagpipe ? ModContent.MountType<BagpipeOperatorRide>() : -1;
}

/// <summary>A native grounded mount driven by Terraria's acceleration, jumping and mount slot.</summary>
public abstract class OperatorRide : ModMount
{
    internal abstract int OperatorId { get; }
    protected abstract int RideBuff { get; }
    protected abstract float Speed { get; }
    protected abstract float Acceleration { get; }
    protected abstract int RamDamage { get; }
    private const int Ground = 20;

    public override void SetStaticDefaults()
    {
        MountData.buff = RideBuff;
        MountData.spawnDust = DustID.Smoke;
        MountData.heightBoost = Ground;
        MountData.runSpeed = Speed;
        // Mod mounts use runSpeed without the ID-specific Unicorn dash branch; dashSpeed
        // is also set for the ground movement paths which consult the generic dash cap.
        MountData.dashSpeed = Speed;
        MountData.acceleration = Acceleration;
        MountData.jumpHeight = 11;
        MountData.jumpSpeed = 5.7f;
        MountData.blockExtraJumps = false;
        MountData.constantJump = true;
        MountData.fallDamage = .55f;
        MountData.bodyFrame = 3;
        MountData.totalFrames = 8;
        MountData.playerHeadOffset = Ground;
        MountData.playerYOffsets = [Ground, Ground - 1, Ground, Ground + 1, Ground, Ground - 1, Ground + 1, Ground];
        MountData.standingFrameCount = 1;
        MountData.standingFrameDelay = 12;
        MountData.runningFrameCount = 6;
        MountData.runningFrameStart = 1;
        MountData.runningFrameDelay = 13;
        MountData.inAirFrameCount = 1;
        MountData.inAirFrameStart = 7;
        MountData.inAirFrameDelay = 10;
        MountData.swimFrameCount = 1;
        MountData.swimFrameStart = 7;
        MountData.swimFrameDelay = 10;
    }

    private sealed class RideState
    {
        internal readonly ulong[] NextHit = new ulong[Main.maxNPCs];
    }

    public override void SetMount(Player player, ref bool skipDust) => player.mount._mountSpecificData = new RideState();

    public override void UpdateEffects(Player player)
    {
        float forwardSpeed = player.velocity.X * player.direction;
        if (forwardSpeed < Speed * .72f || player.pulley || player.stoned || player.frozen || player.grapCount > 0)
            return;

        if (!Main.dedServ && player.velocity.Y == 0 && Main.rand.NextBool(3))
        {
            Vector2 wake = new(player.Center.X - player.direction * 8, player.Bottom.Y - 3);
            Dust puff = Dust.NewDustPerfect(wake, DustID.Smoke, new Vector2(-player.direction * 1.2f, -.65f),
                110, default, .72f);
            puff.noGravity = true;
        }

        // Cosmetic only: a warm gold wake is visible as Bagpipe reaches her run cap.
        // Client pass is shared by local and remote riders; never spawn particles server-side.
        if (!Main.dedServ && player.velocity.Y == 0 && forwardSpeed >= Speed * .97f
            && (Main.GameUpdateCount & 1UL) == 0)
        {
            Vector2 wake = player.Bottom + new Vector2(-player.direction * 15, -4);
            Dust spark = Dust.NewDustPerfect(wake + Main.rand.NextVector2Circular(5f, 3f), DustID.GoldFlame,
                new Vector2(-player.velocity.X * .28f, Main.rand.NextFloat(-1.5f, -.35f)), 110,
                new Color(255, 164, 76), Main.rand.NextFloat(.8f, 1.2f));
            spark.noGravity = true;
        }

        // Player.ApplyDamageToNPC owns strike/network handling, just as the native player
        // melee path does. The remote display and dedicated server must not strike again.
        if (player.whoAmI != Main.myPlayer || player.mount._mountSpecificData is not RideState state)
            return;

        int travel = (int)Math.Ceiling(forwardSpeed);
        int x = (int)player.Center.X;
        int y = (int)player.Bottom.Y;
        Rectangle sweep = player.direction > 0
            ? new Rectangle(x - 5, y - 29, 28 + travel, 26)
            : new Rectangle(x - 23 - travel, y - 29, 28 + travel, 26);
        ulong now = Main.GameUpdateCount;
        float momentum = MathHelper.Clamp((forwardSpeed / Speed - .72f) / .28f, 0f, 1f);
        int damage = (int)MathHelper.Lerp(RamDamage * .62f, RamDamage, momentum);
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy() || npc.dontTakeDamage || !npc.Hitbox.Intersects(sweep) ||
                now < state.NextHit[npc.whoAmI] || !Collision.CanHit(player.Center, 1, 1, npc.position, npc.width, npc.height))
                continue;
            state.NextHit[npc.whoAmI] = now + 24;
            player.ApplyDamageToNPC(npc, damage, MathHelper.Lerp(3f, 6f, momentum), player.direction, false,
                DamageClass.Generic, damageVariation: true);
        }
    }

}

public sealed class BagpipeOperatorRide : OperatorRide
{
    internal override int OperatorId => OperatorRideCatalog.Bagpipe;
    protected override int RideBuff => ModContent.BuffType<BagpipeOperatorRideBuff>();
    protected override float Speed => 14.25f;
    protected override float Acceleration => .24f;
    protected override int RamDamage => 142;
}

public abstract class OperatorRideBuff : ModBuff
{
    protected abstract int OperatorId { get; }
    public override string Texture => "Terraria/Images/Buff_" + BuffID.UnicornMount;

    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        player.mount.SetMount(OperatorRideCatalog.MountType(OperatorId), player);
        player.buffTime[buffIndex] = 10;
    }
}

public sealed class BagpipeOperatorRideBuff : OperatorRideBuff
{
    protected override int OperatorId => OperatorRideCatalog.Bagpipe;
}
