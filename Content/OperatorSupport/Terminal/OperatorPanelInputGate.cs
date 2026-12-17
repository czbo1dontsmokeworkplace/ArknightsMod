using System;

namespace ArknightsMod.Content.OperatorSupport;

// Ignore the press that opened a modal without relying on a world tick.
internal struct OperatorPanelInputGate
{
    private bool blockLeft;
    private bool blockRight;

    internal void Open(bool leftHeld, bool rightHeld)
    {
        blockLeft = leftHeld;
        blockRight = rightHeld;
    }

    internal void Observe(bool leftHeld, bool rightHeld)
    {
        if (!leftHeld) blockLeft = false;
        if (!rightHeld) blockRight = false;
    }

    internal bool LeftReady => !blockLeft;
    internal bool RightReady => !blockRight;
}

internal static class OperatorPanelClock
{
    internal static long Now => Environment.TickCount64;
    internal const int NoticeDuration = 3000;
}
