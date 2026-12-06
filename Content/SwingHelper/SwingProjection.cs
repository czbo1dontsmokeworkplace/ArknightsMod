using System;
using Microsoft.Xna.Framework;

namespace ArknightsMod.Content.SwingHelper;

/// <summary>把平面挥动轨迹旋转成 3D 平面并以透视相机投影回屏幕。</summary>
public static class SwingProjection
{
    /// <summary>
    /// 先绕 X 轴倾斜投影平面，再绕 Z 轴调整朝向，最后按相机视距做透视除法。
    /// rot1 和 rot2 均为弧度，旋转方向与图片中的 Rodrigues 公式一致。
    /// </summary>
    public static Vector2 ProjectPoint(Vector2 point, float rot1, float rot2 = 0f,
        float viewZ = 500f)
    {
        ValidateViewDistance(viewZ);
        Vector3 projected = new Vector3(point, 0f);
        projected = RotateX(projected, -rot1);
        if (rot2 != 0f)
            projected = RotateZ(projected, -rot2);
        return PerspectiveDivide(projected, viewZ);
    }

    /// <summary>
    /// 投影圆周上的一个点。rot0 是圆周角，rot1 是绕 X 轴的倾斜角，
    /// rot2 是最终绕 Z 轴的朝向，viewZ 是相机视距。
    /// </summary>
    public static Vector2 ProjectEllipsePoint(float radius, float rot0, float rot1,
        float rot2 = 0f, float viewZ = 500f)
    {
        Vector2 point = new Vector2(MathF.Cos(rot0), MathF.Sin(rot0)) * radius;
        return ProjectPoint(point, rot1, rot2, viewZ);
    }

    /// <summary>
    /// 按攻击轴局部坐标应用长短轴比例，再使用 X 轴倾斜和 Z 轴转向完成透视投影。
    /// 远距离时与非均匀压缩近似相同，有限视距会产生近大远小效果。
    /// </summary>
    public static Vector2 ProjectByScale(Vector2 offset, Vector2 scale,
        float attackAxisRotation, float viewZ = 500f)
        => ProjectByScale(offset, scale, attackAxisRotation, viewZ,
            MathF.Cos(attackAxisRotation) < 0f ? -1 : 1);

    /// <summary>与普通投影相同，但显式指定角色朝向以保持左右挥砍镜像。</summary>
    public static Vector2 ProjectByScale(Vector2 offset, Vector2 scale,
        float attackAxisRotation, float viewZ, int facing)
        => ProjectByScale(offset, scale, attackAxisRotation, viewZ, facing, null);

    /// <summary>可选地用指定弧度覆盖由 scale 比例推导出的平面倾斜角。</summary>
    public static Vector2 ProjectByScale(Vector2 offset, Vector2 scale,
        float attackAxisRotation, float viewZ, int facing, float? tiltOverride)
    {
        Vector3 projected = ProjectByScaleWithDepth(offset, scale, attackAxisRotation,
            viewZ, facing, tiltOverride);
        return new Vector2(projected.X, projected.Y);
    }

    /// <summary>返回屏幕坐标 X/Y 与相对玩家平面的相机深度 Z。</summary>
    public static Vector3 ProjectByScaleWithDepth(Vector2 offset, Vector2 scale,
        float attackAxisRotation, float viewZ, int facing, float? tiltOverride = null)
    {
        ValidateViewDistance(viewZ);
        if (tiltOverride.HasValue && !float.IsFinite(tiltOverride.Value))
            throw new ArgumentOutOfRangeException(nameof(tiltOverride), "倾斜角必须是有限弧度值。");

        facing = facing < 0 ? -1 : 1;
        float scaleX = SafeScale(scale.X);
        float scaleY = SafeScale(scale.Y);
        float axisSin = MathF.Sin(attackAxisRotation);
        float axisCos = MathF.Cos(attackAxisRotation);
        Vector2 local = new Vector2(
            offset.X * axisCos + offset.Y * axisSin,
            -offset.X * axisSin + offset.Y * axisCos);
        float majorScale = Math.Max(scaleX, scaleY);
        float minorScale = Math.Min(scaleX, scaleY);
        float tilt = tiltOverride ?? MathF.Acos(MathHelper.Clamp(minorScale / majorScale, 0f, 1f));
        tilt *= facing;

        float finalRotation;
        if (scaleX >= scaleY)
        {
            local *= scaleX;
            finalRotation = attackAxisRotation;
        }
        else
        {
            // 将“绕 Y 轴压缩攻击轴”改写成“坐标转 90 度、绕 X 轴倾斜、再转回”。
            local = new Vector2(-local.Y, local.X) * scaleY;
            finalRotation = attackAxisRotation - MathF.PI * 0.5f;
        }

        Vector3 point = RotateX(new Vector3(local, 0f), -tilt);
        point = RotateZ(point, finalRotation);
        float denominator = Math.Max(viewZ * 0.05f, viewZ - point.Z);
        float perspective = viewZ / denominator;
        return new Vector3(point.X * perspective, point.Y * perspective, point.Z);
    }

    private static float SafeScale(float value)
        => !float.IsFinite(value) || MathF.Abs(value) < 0.0001f ? 1f : MathF.Abs(value);

    private static void ValidateViewDistance(float viewZ)
    {
        if (!float.IsFinite(viewZ) || viewZ <= 0f)
            throw new ArgumentOutOfRangeException(nameof(viewZ), "视距必须是有限正数。");
    }

    private static Vector2 PerspectiveDivide(Vector3 point, float viewZ)
    {
        float denominator = Math.Max(viewZ * 0.05f, viewZ - point.Z);
        float perspective = viewZ / denominator;
        return new Vector2(point.X, point.Y) * perspective;
    }

    private static Vector3 RotateX(Vector3 point, float angle)
    {
        float sin = MathF.Sin(angle);
        float cos = MathF.Cos(angle);
        return new Vector3(point.X, point.Y * cos - point.Z * sin,
            point.Y * sin + point.Z * cos);
    }

    private static Vector3 RotateZ(Vector3 point, float angle)
    {
        float sin = MathF.Sin(angle);
        float cos = MathF.Cos(angle);
        return new Vector3(point.X * cos - point.Y * sin,
            point.X * sin + point.Y * cos, point.Z);
    }
}
