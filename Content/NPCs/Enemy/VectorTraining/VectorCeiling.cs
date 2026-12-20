using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed class VectorCeiling : ModPlayer
{
    internal RosmontisTrial Arena { get; private set; }
    private int serial;
    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer) return;
        if (Player.dead || !Player.active) { Arena = null; return; }
        if (Arena == null || !Arena.Active || Arena.Serial != serial)
        {
            Arena = null;
            foreach (NPC n in Main.ActiveNPCs)
                if (n.ModNPC is RosmontisTrial b && b.Active && Player.DistanceSQ(n.Center) < 2200 * 2200)
                {
                    Arena = b;
                    serial = b.Serial;
                    break;
                }
        }
        if (Arena == null) return;
        float top = Arena.Ceiling, bottom = Arena.ArenaFloor - Player.height;
        if (Player.position.Y >= top && Player.position.Y <= bottom) return;
        bool above = Player.position.Y < top;
        Vector2 pos = new(Player.position.X, above ? top : bottom);
        // Search inward in the same column. Never place a player inside solid blocks
        // or push them through the opposite boundary when the terrain is uneven.
        for (; pos.Y >= top && pos.Y <= bottom; pos.Y += above ? 8 : -8)
        {
            if (Collision.SolidCollision(pos, Player.width, Player.height)) continue;
            bool notify = Math.Abs(Player.position.Y - pos.Y) > 16 || Player.grappling[0] >= 0;
            Player.position.Y = pos.Y;
            if (above ? Player.velocity.Y < 0 : Player.velocity.Y > 0)
                Player.velocity.Y = 0;
            if (above == (Player.gravDir > 0)) Player.jump = 0;
            Player.fallStart = (int)(pos.Y / 16);
            if (Player.grappling[0] >= 0) Player.RemoveAllGrapplingHooks();
            if (notify && Main.netMode != NetmodeID.SinglePlayer)
                NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, Player.whoAmI);
            return;
        }
    }
}

public sealed class VectorSkyline : ModSystem
{
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu) return;
        var boss = Main.LocalPlayer.GetModPlayer<VectorCeiling>().Arena;
        if (boss == null || !boss.Active) return;
        float half = Main.screenWidth * .5f / Main.GameViewMatrix.Zoom.X + 110f;
        float center = Main.screenWidth * .5f;
        float left = center - half, right = center + half;
        var sb = Main.spriteBatch;
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            DrawBoundary(boss.Ceiling, Main.LocalPlayer.Top.Y - boss.Ceiling, 1);
            DrawBoundary(boss.ArenaFloor, boss.ArenaFloor - Main.LocalPlayer.Bottom.Y, -1);
        }
        finally { sb.End(); }

        void DrawBoundary(float level, float distance, int inward)
        {
            float y = level - Main.screenPosition.Y;
            if (Math.Abs(y - Main.screenHeight * .5f) > Main.screenHeight * .5f / Main.GameViewMatrix.Zoom.Y + 24) return;
            float intensity = .48f + .45f * RosmontisTrial.Smooth(1f - Math.Clamp(distance / 170f, 0, 1));
            Color blue = new(30, 138, 242, 125);
            Color ice = new(111, 224, 255, 245);
            Vector2 a = new(left,y), b = new(right,y);
            VectorOrdnance.Line(sb, a, b, 10, new Color(7, 39, 84) * .86f);
            for (int i = 1; i <= 6; i++)
                VectorOrdnance.Line(sb, a, b, 6*i, blue * (intensity * .088f));
            VectorOrdnance.Line(sb, a, b, 3, ice * intensity);
            float first = left - ((Main.screenPosition.X + left) % 96);
            for (float x = first; x <= right; x += 96)
            {
                float pulse = .62f + .38f * MathF.Sin((x + Main.screenPosition.X) * .012f - Main.GameUpdateCount * .065f);
                Vector2 mid = new(x,y);
                Vector2 tip = mid + new Vector2(0,11 * inward);
                VectorOrdnance.Line(sb, mid + new Vector2(-12,0), tip, 2, ice * (intensity * pulse));
                VectorOrdnance.Line(sb, mid + new Vector2(12,0), tip, 2, ice * (intensity * pulse));
                VectorOrdnance.Line(sb, mid + new Vector2(21,-7 * inward), mid + new Vector2(75,-7 * inward), 2, blue * intensity);
                for (int k = 0; k < 4; k++)
                    VectorOrdnance.Line(sb, mid + new Vector2(30+12*k,0), mid + new Vector2(30+12*k,4), 2, ice * (.6f * intensity));
            }
        }
    }
}
