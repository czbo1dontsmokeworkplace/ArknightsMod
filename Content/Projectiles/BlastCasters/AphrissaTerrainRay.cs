using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

internal static class AphrissaTerrainRay
{
    private const int TileSize = 16;
    private const float Epsilon = .0001f;

    // Walk only the tiles crossed by the beam and use the normal of the face actually hit.
    internal static bool Hit(Vector2 origin, Vector2 axis, float range, out float distance, out Vector2 normal)
    {
        Point tileAt = new((int)MathF.Floor(origin.X / TileSize), (int)MathF.Floor(origin.Y / TileSize));
        int stepX = Math.Sign(axis.X), stepY = Math.Sign(axis.Y);
        float nextX = Crossing(origin.X, axis.X, tileAt.X, stepX);
        float nextY = Crossing(origin.Y, axis.Y, tileAt.Y, stepY);
        float spanX = stepX == 0 ? float.PositiveInfinity : TileSize / MathF.Abs(axis.X);
        float spanY = stepY == 0 ? float.PositiveInfinity : TileSize / MathF.Abs(axis.Y);
        float entry = 0f;
        while (entry <= range && WorldGen.InWorld(tileAt.X, tileAt.Y, 1))
        {
            Tile tile = Main.tile[tileAt.X, tileAt.Y];
            if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType]
                && !TileID.Sets.Platforms[tile.TileType]
                && HitTile(origin - tileAt.ToVector2() * TileSize, axis, tile.IsHalfBlock, tile.Slope, out distance, out normal)
                && distance <= range)
                return true;

            entry = Math.Min(nextX, nextY);
            if (nextX <= entry) { tileAt.X += stepX; nextX += spanX; }
            if (nextY <= entry) { tileAt.Y += stepY; nextY += spanY; }
        }

        distance = range;
        normal = Vector2.Zero;
        return false;
    }

    private static float Crossing(float start, float axis, int tile, int step)
        => step == 0 ? float.PositiveInfinity : ((tile + (step > 0 ? 1 : 0)) * TileSize - start) / axis;

    private static bool HitTile(Vector2 start, Vector2 axis, bool halfBlock, SlopeType slope,
        out float distance, out Vector2 normal)
    {
        float enter = float.NegativeInfinity, exit = float.PositiveInfinity;
        Vector2 face = Vector2.Zero;
        bool Clip(Vector2 outward, float plane)
        {
            float offset = Vector2.Dot(start, outward) - plane;
            float speed = Vector2.Dot(axis, outward);
            if (MathF.Abs(speed) < Epsilon) return offset <= Epsilon;
            float t = -offset / speed;
            if (speed < 0f)
            {
                if (t > enter + Epsilon) { enter = t; face = outward; }
                else if (MathF.Abs(t - enter) <= Epsilon) face += outward;
            }
            else exit = Math.Min(exit, t);
            return enter < exit;
        }

        bool clips = Clip(-Vector2.UnitX, 0f) && Clip(Vector2.UnitX, TileSize)
            && Clip(-Vector2.UnitY, halfBlock ? -8f : 0f) && Clip(Vector2.UnitY, TileSize);
        if (clips && !halfBlock)
            clips = slope switch
            {
                SlopeType.SlopeDownLeft => Clip(new(1, -1), 0f),
                SlopeType.SlopeDownRight => Clip(new(-1, -1), -TileSize),
                SlopeType.SlopeUpLeft => Clip(Vector2.One, TileSize),
                SlopeType.SlopeUpRight => Clip(new(-1, 1), 0f),
                _ => true
            };

        distance = Math.Max(0f, enter);
        normal = face.SafeNormalize(-axis);
        return clips && enter >= -Epsilon && exit > distance + Epsilon;
    }
}
