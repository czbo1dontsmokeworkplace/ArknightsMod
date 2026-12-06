using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.SwingHelper;

/// <summary>投影坐标、屏幕线性深度与纹理坐标。前后两段共用同一组顶点和交点。</summary>
internal readonly record struct SwingBladePoint(Vector2 Screen, float Depth, Vector2 UV)
{
    internal static SwingBladePoint Lerp(SwingBladePoint a, SwingBladePoint b, float t)
        => new(Vector2.Lerp(a.Screen, b.Screen, t), MathHelper.Lerp(a.Depth, b.Depth, t),
            Vector2.Lerp(a.UV, b.UV, t));

    internal Vertex ToVertex() => new(Screen, new Vector3(UV, 0f), Color.White);
}

/// <summary>沿 Z=0 裁三角形，完整保留玩家轮廓以外的后段刀身，不再用矩形窄片近似。</summary>
internal static class SwingBladeMesh
{
    // 两个三角形各自裁剪后最多产生两个三角形。
    internal const int MaxVertices = 12;

    internal static int Build(ReadOnlySpan<SwingBladePoint> corners, Span<Vertex> output, bool? front)
    {
        int count = Clip(corners[0], corners[1], corners[2], output, front);
        return count + Clip(corners[2], corners[1], corners[3], output[count..], front);
    }

    private static int Clip(SwingBladePoint a, SwingBladePoint b, SwingBladePoint c,
        Span<Vertex> output, bool? front)
    {
        if (!front.HasValue)
        {
            output[0] = a.ToVertex(); output[1] = b.ToVertex(); output[2] = c.ToVertex();
            return 3;
        }

        Span<SwingBladePoint> input = stackalloc SwingBladePoint[3] { a, b, c };
        Span<SwingBladePoint> polygon = stackalloc SwingBladePoint[4];
        int count = 0;
        SwingBladePoint previous = c;
        bool previousInside = front.Value ? previous.Depth >= 0f : previous.Depth < 0f;
        foreach (SwingBladePoint current in input)
        {
            bool currentInside = front.Value ? current.Depth >= 0f : current.Depth < 0f;
            if (currentInside != previousInside)
                polygon[count++] = SwingBladePoint.Lerp(previous, current,
                    previous.Depth / (previous.Depth - current.Depth));
            if (currentInside) polygon[count++] = current;
            previous = current;
            previousInside = currentInside;
        }

        int vertices = 0;
        for (int i = 1; i < count - 1; i++)
        {
            output[vertices++] = polygon[0].ToVertex();
            output[vertices++] = polygon[i].ToVertex();
            output[vertices++] = polygon[i + 1].ToVertex();
        }
        return vertices;
    }
}
