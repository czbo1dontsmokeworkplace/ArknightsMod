using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Supporter.Pramanix;

// 积雪仅是客户端外观。不改动世界方块数据，也不参与寒域伤害计算。
// 雪层按 16×16 的格子在寒域圆形范围内由近及远蔓延；空气格同样结雪，不再依附方块。
// 填充用原版雪块贴图，不透明度表示 1~3 级；外缘是对齐 2×2 美术像素的像素画描边。
public sealed class SaintBellTileFrost : ModSystem
{
    private const int StepTicks = 5;
    private const int FrostArrivalDelay = 36;
    private const int TravelTicksPerTile = 48;
    private const int LayerInterval = 360;
    private const int MeltLayerTicks = 720;
    // 空气格也结雪后，格数从「范围内的实心方块」变成「整个圆」（技能三 45 格半径约 6400 格），
    // 积雪上限、恢复速度和格数上限按面积放大，否则圆要几十秒才能铺满。
    private const int MaxCells = 20000;
    private const int MaxSnow = 600;
    private const int SnowRecovery = 24;
    private const int LayerCost = 1;
    private const int CellSize = 16;
    private const int ArtPixel = 2;                    // 泰拉的一个美术像素 = 2×2 屏幕像素
    private const int ArtCells = CellSize / ArtPixel;  // 一格 8×8 美术像素
    private const int OutlineArtPixels = 2;            // 描边厚度（美术像素）：2 → 4 屏幕像素
    private const int CornerChamfer = 2;               // 外凸角削圆：削掉 x+y 小于该值的角上像素
    // 1/2/3 级雪块贴图的不透明度。
    private static readonly float[] TierOpacity = [0.30f, 0.50f, 0.72f];
    private const float OutlineOpacity = 0.95f;
    private static readonly Color OutlineColor = new(222, 240, 255);
    private const int SnowVariants = 3;                // 原版雪块贴图中间格的 3 种变体
    // 两格以内的轻微走动不重开霜域，避免原地摆动反复重置传播。
    private const float WaveRelocationDistance = 2f * CellSize;

    // 八邻域位：某一侧的邻格已有可见积雪。
    private const byte Up = 1, UpRight = 2, Right = 4, DownRight = 8, Down = 16, DownLeft = 32, Left = 64, UpLeft = 128;

    private static readonly Point[] Offsets = BuildOffsets();

    private readonly Dictionary<Point, Frost> cells = new();
    private readonly List<Point> expired = new();
    private readonly List<DomainDraw> visibleDomains = new();
    private readonly byte[] sourceStates = new byte[Main.maxPlayers];
    private readonly ulong[] sourceSeen = new ulong[Main.maxPlayers];
    private readonly int[] snowValues = new int[Main.maxPlayers];
    private readonly FrostWave[] waves = new FrostWave[Main.maxPlayers];
    private readonly Shape[] shapes = new Shape[256];
    private ulong nextWaveId;

    private sealed class FrostWave
    {
        public ulong Id;
        public Vector2 Anchor;
        public readonly Dictionary<Point, Arrival> Pending = new();
    }

    private readonly record struct Frost(byte Tier, ulong LastCovered, ulong LastLayer, ulong WaveId);
    private readonly record struct Arrival(ulong Due, ulong LastSeen);
    private readonly record struct DomainDraw(Vector2 Center, float Radius, byte Tier);
    // 一格在某种邻接情况下的外形：Inside 是雪块贴图要画的区域，Outline 是描边像素。坐标都在格内（0~15）。
    private sealed record Shape(Rectangle[] Inside, Rectangle[] Outline);

    public override void OnWorldLoad() => Clear();
    public override void OnWorldUnload() => Clear();

    private void Clear()
    {
        cells.Clear();
        expired.Clear();
        visibleDomains.Clear();
        Array.Clear(sourceStates);
        Array.Clear(sourceSeen);
        Array.Clear(waves);
        nextWaveId = 0;
        Array.Fill(snowValues, MaxSnow);
    }

    private static Point[] BuildOffsets()
    {
        int radius = (int)MathF.Ceiling(FrostDomainLogic.GetRadius(FrostDomainLogic.TierMax, true) / CellSize) + 1;
        var points = new List<Point>();
        for (int y = -radius; y <= radius; y++)
        for (int x = -radius; x <= radius; x++)
            points.Add(new Point(x, y));
        points.Sort((a, b) => (a.X * a.X + a.Y * a.Y).CompareTo(b.X * b.X + b.Y * b.Y));
        return points.ToArray();
    }

    private static byte GetSourceState(Player player)
    {
        if (!player.active || player.dead || player.HeldItem.ModItem is not SaintBell)
            return 0;
        var state = player.GetModPlayer<SaintBellPlayer>();
        return (byte)(Math.Clamp(state.FrostTier, 1, FrostDomainLogic.TierMax) | (state.Skill3Active ? 4 : 0));
    }

    // 天地两种寒域表现共用同一个等级、中心和最大半径；技能三扩大半径也一并同步。
    internal static bool TryGetVisualDomain(Player player, out byte tier, out float radius)
    {
        var system = ModContent.GetInstance<SaintBellTileFrost>();
        int index = player.whoAmI;
        byte state = !player.active || player.dead ? (byte)0
            : Main.netMode != NetmodeID.MultiplayerClient ? GetSourceState(player)
            : (uint)index < system.sourceStates.Length && Main.GameUpdateCount - system.sourceSeen[index] <= 180
                ? system.sourceStates[index] : (byte)0;
        tier = (byte)(state & 3);
        radius = FrostDomainLogic.GetRadius(tier, (state & 4) != 0);
        return tier > 0;
    }

    public override void PostUpdateWorld()
    {
        ulong now = Main.GameUpdateCount;
        if (now % StepTicks != 0)
            return;
        if (Main.netMode == NetmodeID.Server) {
            SyncSources(now);
            return;
        }

        expired.Clear();
        foreach (var (p, frost) in cells)
            if (VisibleTier(frost, now) == 0)
                expired.Add(p);
        foreach (Point p in expired)
            cells.Remove(p);

        for (int i = 0; i < sourceStates.Length; i++) {
            Player player = Main.player[i];
            snowValues[i] = Math.Min(MaxSnow, snowValues[i] + SnowRecovery);
            if (!TryGetVisualDomain(player, out byte tier, out float radius)) {
                waves[i] = null;
                continue;
            }

            FrostWave wave = waves[i] ??= new();
            if (wave.Id == 0 || Vector2.DistanceSquared(player.Center, wave.Anchor) >= WaveRelocationDistance * WaveRelocationDistance) {
                wave.Id = ++nextWaveId;
                wave.Anchor = player.Center;
                wave.Pending.Clear();
            }
            Spread(player.Center, tier, radius, now, ref snowValues[i], wave);
        }
    }

    // 服务端只同步持有状态与强度，积雪和冰雪值在观看端模拟，无需为每格发包。
    private void SyncSources(ulong now)
    {
        for (int i = 0; i < sourceStates.Length; i++) {
            byte state = GetSourceState(Main.player[i]);
            if (state == sourceStates[i] && (state == 0 || now % 120 != 0))
                continue;
            sourceStates[i] = state;
            var packet = Mod.GetPacket();
            packet.Write((short)ArknightsMod.ArkMessageID.SaintBellFrostSource);
            packet.Write((byte)i);
            packet.Write(state);
            packet.Send();
        }
    }

    internal static void ReceiveSource(BinaryReader reader)
    {
        int i = reader.ReadByte();
        byte state = reader.ReadByte();
        if (i >= Main.maxPlayers || state > 7 || state == 4)
            return;
        var system = ModContent.GetInstance<SaintBellTileFrost>();
        system.sourceStates[i] = state;
        system.sourceSeen[i] = Main.GameUpdateCount;
    }

    private static byte VisibleTier(Frost frost, ulong now)
    {
        ulong lost = (now - frost.LastCovered) / MeltLayerTicks;
        return lost >= frost.Tier ? (byte)0 : (byte)(frost.Tier - lost);
    }

    private void Spread(Vector2 center, byte tier, float radius, ulong now, ref int snow, FrostWave wave)
    {
        var pending = wave.Pending;
        Point origin = center.ToTileCoordinates();
        int maxOffset = (int)MathF.Ceiling(radius / CellSize) + 1;
        foreach (Point offset in Offsets) {
            if (offset.X * offset.X + offset.Y * offset.Y > maxOffset * maxOffset)
                break;
            Point p = origin + offset;
            float distanceSquared = Vector2.DistanceSquared(center, p.ToWorldCoordinates());
            if (distanceSquared > radius * radius || !WorldGen.InWorld(p.X, p.Y, 1))
                continue;
            // 不再要求该格有方块：空气格照样结雪，雪铺满整个圆形范围。
            if (cells.TryGetValue(p, out Frost frost)) {
                pending.Remove(p);
                // 圆形范围可能重叠，但新一轮（或其他玩家）不能为旧一轮的积雪续期或升阶。
                if (frost.WaveId != wave.Id)
                    continue;
                byte remaining = VisibleTier(frost, now);
                if (remaining != frost.Tier)
                    frost = frost with { Tier = remaining, LastLayer = now };
                if (snow >= LayerCost && frost.Tier < tier && now - frost.LastLayer >= LayerInterval) {
                    snow -= LayerCost;
                    frost = frost with { Tier = (byte)(frost.Tier + 1), LastLayer = now };
                }
                cells[p] = frost with { LastCovered = now };
            }
            else {
                // 每格等霜线走完距离才显现；同一距离的多个格子可以一起结雪。
                if (!pending.TryGetValue(p, out Arrival arrival)) {
                    int travel = (int)MathF.Ceiling(MathF.Sqrt(distanceSquared) * (TravelTicksPerTile / (float)CellSize));
                    arrival = new Arrival(now + (ulong)(FrostArrivalDelay + travel), now);
                }
                if (now >= arrival.Due && snow >= LayerCost && cells.Count < MaxCells) {
                    snow -= LayerCost;
                    pending.Remove(p);
                    cells.Add(p, new Frost(1, now, now, wave.Id));
                }
                else
                    pending[p] = arrival with { LastSeen = now };
            }
        }
        // 玩家已离开范围的待结雪格不继续计时，下次进入时重新从霜线开始。
        expired.Clear();
        foreach (var (p, arrival) in pending)
            if (arrival.LastSeen != now)
                expired.Add(p);
        foreach (Point p in expired)
            pending.Remove(p);
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu)
            return;
        ulong now = Main.GameUpdateCount;
        Vector2 size = new(Main.screenWidth, Main.screenHeight);
        Vector2 half = size / (Main.GameViewMatrix.Zoom * 2f);
        Vector2 viewCenter = Main.screenPosition + size / 2f;
        visibleDomains.Clear();
        foreach (Player player in Main.ActivePlayers) {
            if (!TryGetVisualDomain(player, out byte tier, out float radius))
                continue;
            Vector2 distance = player.Center - viewCenter;
            if (Math.Abs(distance.X) <= half.X + radius + 16f && Math.Abs(distance.Y) <= half.Y + radius + 16f)
                visibleDomains.Add(new DomainDraw(player.Center - Main.screenPosition, radius, tier));
        }
        if (cells.Count == 0 && visibleDomains.Count == 0)
            return;

        // 雪块贴图是原版资源，首次使用前要主动请求加载；没加载好的那几帧只画范围特效。
        Main.instance.LoadTiles(TileID.SnowBlock);
        var snowAsset = TextureAssets.Tile[TileID.SnowBlock];

        var batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        if (cells.Count > 0 && snowAsset.IsLoaded) {
            Texture2D snowTexture = snowAsset.Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            // 屏幕偏移取整，相邻格子的贴图与描边才不会因小数位置错开 1 像素。
            Vector2 screen = new((int)Main.screenPosition.X, (int)Main.screenPosition.Y);
            foreach (var (p, frost) in cells) {
                Vector2 world = p.ToWorldCoordinates(0, 0);
                Vector2 delta = world - viewCenter;
                if (Math.Abs(delta.X) > half.X + 48f || Math.Abs(delta.Y) > half.Y + 48f)
                    continue;
                byte tier = VisibleTier(frost, now);
                if (tier == 0)
                    continue;

                Vector2 pos = world - screen;
                Color light = Lighting.GetColor(p.X, p.Y);
                Color fill = light * TierOpacity[tier - 1];
                // 取原版雪块贴图中间格（不带边缘）的 3 种变体，按坐标固定，镜头移动时不会闪变。
                int sourceX = CellSize + 2 + GetVariant(p) * (CellSize + 2), sourceY = CellSize + 2;
                Shape shape = GetShape(GetFrostNeighbors(p, now));
                foreach (Rectangle run in shape.Inside)
                    batch.Draw(snowTexture, pos + new Vector2(run.X, run.Y),
                        new Rectangle(sourceX + run.X, sourceY + run.Y, run.Width, run.Height), fill);
                if (shape.Outline.Length == 0)
                    continue;
                // 描边略提亮，黑暗处也能看清积雪的范围。
                Color edge = OutlineColor.MultiplyRGBA(Color.Lerp(light, Color.White, 0.25f)) * OutlineOpacity;
                foreach (Rectangle run in shape.Outline)
                    batch.Draw(pixel, new Rectangle((int)pos.X + run.X, (int)pos.Y + run.Y, run.Width, run.Height),
                        new Rectangle(0, 0, 1, 1), edge);
            }
        }
        // 范围特效独立于积雪格，霜线尚未到达时也照常显示。
        foreach (var domain in visibleDomains)
            PramanixFrostDomainVisuals.Draw(batch, domain.Center, domain.Tier, domain.Radius);
        batch.End();
    }

    private bool HasVisibleFrost(Point p, ulong now)
        => cells.TryGetValue(p, out Frost frost) && VisibleTier(frost, now) > 0;

    private byte GetFrostNeighbors(Point p, ulong now)
    {
        byte mask = 0;
        if (HasVisibleFrost(new Point(p.X, p.Y - 1), now)) mask |= Up;
        if (HasVisibleFrost(new Point(p.X + 1, p.Y - 1), now)) mask |= UpRight;
        if (HasVisibleFrost(new Point(p.X + 1, p.Y), now)) mask |= Right;
        if (HasVisibleFrost(new Point(p.X + 1, p.Y + 1), now)) mask |= DownRight;
        if (HasVisibleFrost(new Point(p.X, p.Y + 1), now)) mask |= Down;
        if (HasVisibleFrost(new Point(p.X - 1, p.Y + 1), now)) mask |= DownLeft;
        if (HasVisibleFrost(new Point(p.X - 1, p.Y), now)) mask |= Left;
        if (HasVisibleFrost(new Point(p.X - 1, p.Y - 1), now)) mask |= UpLeft;
        return mask;
    }

    private Shape GetShape(byte neighbors) => shapes[neighbors] ??= BuildShape(neighbors);

    // cx、cy 是相对当前格的邻格偏移（-1~1）；范围之外一律当作没有雪。
    private static bool NeighborFrosted(byte neighbors, int cx, int cy)
    {
        if (cx == 0 && cy == 0)
            return true;
        if (cx < -1 || cx > 1 || cy < -1 || cy > 1)
            return false;
        int bit = (cx, cy) switch {
            (0, -1) => Up, (1, -1) => UpRight, (1, 0) => Right, (1, 1) => DownRight,
            (0, 1) => Down, (-1, 1) => DownLeft, (-1, 0) => Left, _ => UpLeft
        };
        return (neighbors & bit) != 0;
    }

    // 在 3×3 格（24×24 美术像素）的范围内先算出「哪些美术像素有雪」，再取中间格：
    // 有雪且离「无雪像素」不超过描边厚度的就是描边。邻接情况只有 256 种，结果缓存。
    private static Shape BuildShape(byte neighbors)
    {
        const int grid = ArtCells * 3;
        var inside = new bool[grid, grid];
        for (int gy = 0; gy < grid; gy++)
        for (int gx = 0; gx < grid; gx++) {
            int cx = gx / ArtCells - 1, cy = gy / ArtCells - 1;
            int lx = gx % ArtCells, ly = gy % ArtCells;
            if (!NeighborFrosted(neighbors, cx, cy))
                continue;
            bool left = NeighborFrosted(neighbors, cx - 1, cy), right = NeighborFrosted(neighbors, cx + 1, cy);
            bool up = NeighborFrosted(neighbors, cx, cy - 1), down = NeighborFrosted(neighbors, cx, cy + 1);
            int far = ArtCells - 1;
            // 外凸角削圆：某个角相邻的两侧都没有雪时，削掉角上的几个美术像素，边缘呈像素画的圆角台阶。
            bool chamfered =
                (!left && !up && lx + ly < CornerChamfer)
                || (!right && !up && far - lx + ly < CornerChamfer)
                || (!left && !down && lx + far - ly < CornerChamfer)
                || (!right && !down && far - lx + far - ly < CornerChamfer);
            inside[gx, gy] = !chamfered;
        }

        var insideMap = new bool[ArtCells, ArtCells];
        var outlineMap = new bool[ArtCells, ArtCells];
        for (int ly = 0; ly < ArtCells; ly++)
        for (int lx = 0; lx < ArtCells; lx++) {
            int gx = ArtCells + lx, gy = ArtCells + ly;
            if (!inside[gx, gy])
                continue;
            insideMap[lx, ly] = true;
            outlineMap[lx, ly] = NearOutside(inside, gx, gy);
        }
        return new Shape(MergeRuns(insideMap), MergeRuns(outlineMap));
    }

    // 曼哈顿距离不超过描边厚度的范围内有无雪的像素：直边上恰好是 OutlineArtPixels 像素厚，拐角自然呈台阶。
    private static bool NearOutside(bool[,] inside, int gx, int gy)
    {
        for (int dy = -OutlineArtPixels; dy <= OutlineArtPixels; dy++) {
            int span = OutlineArtPixels - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
                if (!inside[gx + dx, gy + dy])
                    return true;
        }
        return false;
    }

    // 美术像素图 → 屏幕像素矩形；同一行连续的合并成一条，上下相邻且同列同宽的再合并，减少绘制次数。
    private static Rectangle[] MergeRuns(bool[,] map)
    {
        var rects = new List<Rectangle>();
        for (int y = 0; y < ArtCells; y++)
        for (int x = 0; x < ArtCells; x++) {
            if (!map[x, y])
                continue;
            int start = x;
            while (x + 1 < ArtCells && map[x + 1, y])
                x++;
            int rowX = start * ArtPixel, rowWidth = (x - start + 1) * ArtPixel, rowY = y * ArtPixel;
            int above = rects.FindIndex(r => r.X == rowX && r.Width == rowWidth && r.Bottom == rowY);
            if (above >= 0) {
                Rectangle r = rects[above];
                rects[above] = new Rectangle(r.X, r.Y, r.Width, r.Height + ArtPixel);
            }
            else
                rects.Add(new Rectangle(rowX, rowY, rowWidth, ArtPixel));
        }
        return rects.ToArray();
    }

    private static int GetVariant(Point p)
    {
        uint hash = unchecked((uint)p.X * 0x9e3779b1u ^ (uint)p.Y * 0x85ebca77u);
        hash ^= hash >> 16;
        hash = unchecked(hash * 0x7feb352du);
        hash ^= hash >> 15;
        return (int)((hash >> 5) % SnowVariants);
    }
}
