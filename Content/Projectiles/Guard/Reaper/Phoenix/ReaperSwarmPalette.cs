using System;
using ArknightsMod.Content.Items.Weapons.Guard.Reaper;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.Projectiles.Guard.Reaper.Phoenix;

internal static class ReaperSwarmPalette
{
    internal static Vector4 Tint(Vector4 source,ReaperKind kind)
    {
        float peak=Math.Max(source.X,Math.Max(source.Y,source.Z));
        if(peak<=0)return source;
        float saturation=(peak-Math.Min(source.X,Math.Min(source.Y,source.Z)))/peak;
        Vector3 color=Vector3.Lerp(ReaperRules.Color(kind).ToVector3(),ReaperRules.Edge(kind).ToVector3(),1-saturation);
        color*=peak/Math.Max(.001f,Math.Max(color.X,Math.Max(color.Y,color.Z)));
        // Preserve each source layer's brightness, HDR peaks and alpha curve.
        return new Vector4(color,source.W);
    }
}
