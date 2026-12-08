using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.OperatorSupport;

internal enum OperatorOwnerActivity { Moving, Working, Resting, Idle }

/// <summary>Separates genuine guard duty from travel and combat, without assuming standing still always means idle.</summary>
internal sealed class OperatorActivity : Terraria.ModLoader.ModPlayer
{
    private const int WorkGrace = 48, RestDelay = 28, IdleDelay = 220;
    private int workTicks, stillTicks;
    internal OperatorOwnerActivity Mode { get; private set; }
    internal bool Guarding => Mode != OperatorOwnerActivity.Moving;

    public override void PostUpdate()
    {
        var p = Player;
        if (OperatorWeaponRuntime.IsSurrogate(p) || !p.active || p.dead)
        {
            Clear();
            return;
        }
        var tool = p.HeldItem;
        bool uses = p.itemAnimation > 0 || p.controlUseItem || p.controlUseTile;
        bool works = uses && (tool.pick > 0 || tool.axe > 0 || tool.hammer > 0
            || tool.createTile >= 0 || tool.createWall >= 0);
        bool moves = p.controlLeft || p.controlRight || p.controlUp || p.controlDown || p.controlJump
            || p.velocity.LengthSquared() > .55f * .55f;
        // Actual combat takes precedence over the short construction grace.
        bool fights = uses && !works && tool.damage > 0;
        if (fights) workTicks = 0;
        else if (works) workTicks = WorkGrace;
        else if (workTicks > 0) workTicks--;
        stillTicks = moves || uses || p.talkNPC >= 0 ? 0 : System.Math.Min(stillTicks + 1, IdleDelay);
        Mode = workTicks > 0 ? OperatorOwnerActivity.Working
            : stillTicks >= IdleDelay ? OperatorOwnerActivity.Idle
            : stillTicks >= RestDelay ? OperatorOwnerActivity.Resting
            : OperatorOwnerActivity.Moving;
    }

    public override void UpdateDead() => Clear();
    private void Clear()
    {
        workTicks = stillTicks = 0;
        Mode = OperatorOwnerActivity.Moving;
    }
}
