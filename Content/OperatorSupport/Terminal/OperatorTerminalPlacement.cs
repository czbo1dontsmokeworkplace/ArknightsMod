using System;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>The panel is a local character preference, never a property of a shared item or world.</summary>
public sealed class OperatorTerminalPlacement : ModPlayer
{
    private const int CoordinateLimit = 32768;
    internal TerminalPage LastPage { get; set; }
    internal Point? Position { get; private set; }

    internal void Set(Point point) => Position = new Point(Math.Clamp(point.X, -CoordinateLimit, CoordinateLimit),
        Math.Clamp(point.Y, -CoordinateLimit, CoordinateLimit));

    internal void ResetPosition() => Position = null;

    public override void SaveData(TagCompound tag)
    {
        tag["terminalPage"] = (int)LastPage;
        if (Position is not Point point) return;
        tag["terminalX"] = point.X;
        tag["terminalY"] = point.Y;
    }

    public override void LoadData(TagCompound tag)
    {
        LastPage = (TerminalPage)Math.Clamp(tag.GetInt("terminalPage"), 0, 3);
        Position = null;
        if (tag.ContainsKey("terminalX") && tag.ContainsKey("terminalY"))
            Set(new Point(tag.GetInt("terminalX"), tag.GetInt("terminalY")));
    }
}
