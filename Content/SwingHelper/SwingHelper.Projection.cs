using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.SwingHelper;

public partial class SwingHelper
{
    private bool swingProjectionEnabled;
    private bool hasProjectedSwingPose;
    private float? projectionTiltOverride;
    private float projectedSwordRotation;
    private float projectedSwordLength;
    private Vertex[] projectedBladeVertices;
    private ulong behindBladeFrame = ulong.MaxValue;

    internal bool HasProjectedSwingPose => hasProjectedSwingPose;

    /// <summary>透视相机距离。距离越小，刀身近大远小的变化越明显。</summary>
    public float ProjectionViewDistance { get; private set; } = 500f;

    /// <summary>为本实例的准备与挥砍姿势开启 3D 投影，默认关闭。</summary>
    public SwingHelper SetSwingProjection(bool enabled = true)
    {
        swingProjectionEnabled = enabled;
        return this;
    }

    /// <summary>设置透视相机距离，单位与刀身长度相同。</summary>
    public SwingHelper SetProjectionViewDistance(float viewDistance)
    {
        if (!float.IsFinite(viewDistance) || viewDistance <= 0f)
            throw new ArgumentOutOfRangeException(nameof(viewDistance));
        ProjectionViewDistance = viewDistance;
        return this;
    }

    /// <summary>设置挥砍平面倾角，单位为弧度，左右朝向自动镜像。</summary>
    public SwingHelper SetProjectionTilt(float tiltRadians)
    {
        if (!float.IsFinite(tiltRadians))
            throw new ArgumentOutOfRangeException(nameof(tiltRadians));
        projectionTiltOverride = tiltRadians;
        return this;
    }

    /// <summary>根据 SetScale(Vector2) 的长短轴比例推导倾角。</summary>
    public SwingHelper UseScaleProjectionTilt()
    {
        projectionTiltOverride = null;
        return this;
    }

    /// <summary>更新挥砍姿势，自定义挥砍可通过此入口使用投影。</summary>
    protected void ApplySwingPose(float swordToHand, float hand, bool savePos = false)
    {
        if (!swingProjectionEnabled)
        {
            SwordAHandCon(swordToHand, hand, texLength.Length(), handleLength.Length(), swordLength.Length(), savePos);
            return;
        }

        hasProjectedSwingPose = true;
        ApplySwordPose(swordToHand, hand, texLength.Length(), handleLength.Length(), swordLength.Length(),
            savePos, Player.CompositeArmStretchAmount.Full);
    }

    private void DrawProjectedBlade(SpriteBatch spriteBatch)
    {
        Span<SwingBladePoint> corners = stackalloc SwingBladePoint[4];
        GetProjectedBladeCorners(corners);
        swordPos_Draw[0] = corners[0].Screen;
        swordPos_Draw[1] = corners[2].Screen;
        swordPos_Draw[2] = corners[1].Screen;
        swordPos_Draw[3] = corners[3].Screen;

        projectedBladeVertices ??= new Vertex[SwingBladeMesh.MaxVertices];
        bool behindDrawn = behindBladeFrame == SwingPlayerOcclusionSystem.DrawFrame;
        int count = SwingBladeMesh.Build(corners, projectedBladeVertices, behindDrawn ? true : null);
        sword.Clear();
        for (int i = 0; i < count; i++)
            sword.Add(projectedBladeVertices[i]);

        spriteBatch.End();
        try
        {
            SwingBladeRenderer.Draw(Main.instance.GraphicsDevice, projTexture, projectedBladeVertices,
                count, Main.GameViewMatrix.TransformationMatrix);
        }
        finally
        {
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }

    internal void DrawBehindPlayerBlade(Matrix view, ulong frame)
    {
        if (!hasProjectedSwingPose || behindBladeFrame == frame || projTexture == null)
            return;

        Span<SwingBladePoint> corners = stackalloc SwingBladePoint[4];
        GetProjectedBladeCorners(corners);
        projectedBladeVertices ??= new Vertex[SwingBladeMesh.MaxVertices];
        int count = SwingBladeMesh.Build(corners, projectedBladeVertices, false);
        if (count == 0)
            return;

        SwingBladeRenderer.Draw(Main.instance.GraphicsDevice, projTexture, projectedBladeVertices, count, view);
        behindBladeFrame = frame;
    }

    private void GetProjectedBladeCorners(Span<SwingBladePoint> corners)
    {
        Vector2 blade = Vector2.UnitX.RotatedBy(projectedSwordRotation) * projectedSwordLength;
        Vector2 halfBlade = blade * 0.5f;
        Vector2 halfWidth = new Vector2(-halfBlade.Y, halfBlade.X) * player.direction * swordDir;
        Vector2 anchor = handlePos + setoff.RotatedBy(swordRot) - Main.screenPosition;

        SwingBladePoint Project(Vector2 offset, Vector2 uv)
        {
            Vector3 point = SwingProjection.ProjectByScaleWithDepth(offset, scale, mouseRad,
                ProjectionViewDistance, swingFacing, projectionTiltOverride);
            float w = Math.Max(0.05f, 1f - point.Z / ProjectionViewDistance);
            return new SwingBladePoint(anchor + new Vector2(point.X, point.Y), point.Z / w, uv);
        }

        corners[0] = Project(halfBlade - halfWidth, Vector2.Zero);
        corners[1] = Project(Vector2.Zero, Vector2.UnitY);
        corners[2] = Project(blade, Vector2.UnitX);
        corners[3] = Project(halfBlade + halfWidth, Vector2.One);
    }
}
