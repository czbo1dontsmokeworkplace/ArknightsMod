using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using InnoVault.Scenarios;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;

using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>These residents are runtime props of the original landship, never saved as town NPCs.</summary>
internal sealed class RhodesHomeCrew : ModSystem
{
    // Blueprint-local standing surfaces: command screen, infirmary, workshop and bunks.
    private static readonly Point[] ZoneFloors = [new(506, 128), new(569, 170), new(681, 212), new(603, 297)];
    private static readonly Point EntryFloor = new(RhodesIslandLandship.EntryX - RhodesIslandLandship.OriginX,
        RhodesIslandLandship.EntryY + 1 - RhodesIslandLandship.OriginY);
    private const int CrewLimit = 5 + RhodesHomePlayer.Beds;
    private const int VisitorSeparation = 80;
    private const int ScanInterval = 30;
    private uint untilScan;

    internal static bool IsPresent(int operatorId) => TryLocate(operatorId, out _);

    internal static bool TryLocate(int operatorId, out Vector2 position)
    {
        position = default;
        if (!RhodesIslandShip.AboardLandship || ScenarioDirector.IsTraveling) return false;
        int identity = OperatorCatalog.Identity(operatorId);
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is RhodesHomeResident { Configured: true } r &&
                OperatorCatalog.Identity(r.OperatorId) == identity)
            {
                position = npc.Center;
                return true;
            }
        return false;
    }

    public override void OnWorldLoad() => untilScan = 0;
    public override void OnWorldUnload() => untilScan = 0;

    public override void PostUpdateNPCs()
    {
        if (Main.netMode != NetmodeID.SinglePlayer || Main.gameMenu) return;
        if (!RhodesIslandShip.AboardLandship || ScenarioDirector.IsTraveling)
        {
            if (untilScan == 0) return;
            untilScan = 0;
            foreach (NPC npc in Main.ActiveNPCs)
                if (npc.ModNPC is RhodesHomeResident) npc.active = false;
            return;
        }

        Player player = Main.LocalPlayer;
        if (!player.active || player.dead) return;
        if (untilScan > 0) { untilScan--; return; }
        untilScan = ScanInterval - 1;
        var roster = player.GetModPlayer<RhodesHomePlayer>().Crew;
        Span<int> slots = stackalloc int[CrewLimit];
        slots.Fill(-1);
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not RhodesHomeResident resident) continue;
            int row = resident.Row;
            if (resident.Configured && (uint)row < CrewLimit && slots[row] < 0)
            {
                foreach (RhodesCrewEntry entry in roster)
                {
                    if (entry.Slot != row || entry.Id != resident.OperatorId) continue;
                    slots[row] = npc.whoAmI;
                    break;
                }
                if (slots[row] == npc.whoAmI) continue;
            }
            npc.active = false;
        }

        Span<int> occupancy = stackalloc int[ZoneFloors.Length];
        occupancy.Clear();
        // Keep occupants in place when the roster has not changed; reserved positions avoid overlap.
        foreach (RhodesCrewEntry entry in roster)
        {
            if ((uint)entry.Slot >= CrewLimit) continue;
            int order = occupancy[entry.Zone]++;
            int index = slots[entry.Slot];
            var old = index < 0 ? null : Main.npc[index].ModNPC as RhodesHomeResident;
            if (old != null && old.Zone == entry.Zone && IsStandPoint(old.NPC.Bottom))
                continue;
            if (!TryPlace(order, entry.Zone, index, out Vector2 feet))
            {
                if (old != null && !IsStandPoint(old.NPC.Bottom)) old.NPC.active = false;
                continue;
            }
            if (old != null)
            {
                old.Configure(entry, feet);
                continue;
            }

            int created = NPC.NewNPC(new EntitySource_Misc("RhodesIsland.HomeCrew"),
                (int)feet.X, (int)feet.Y, ModContent.NPCType<RhodesHomeResident>());
            if (created >= 0 && created < Main.maxNPCs && Main.npc[created].ModNPC is RhodesHomeResident fresh)
                fresh.Configure(entry, feet);
        }
    }

    // Require clear headroom and solid ground, so early custom saves need no migration.
    // Candidates first stay in their original department, then use the corridor by the arrival point.
    internal static bool TryPlace(int row, int zone, int ignoreNpc, out Vector2 feet)
    {
        int originX = RhodesIslandLandship.OriginX;
        int originY = RhodesIslandLandship.OriginY;
        Point center = ZoneFloors[Math.Clamp(zone, 0, ZoneFloors.Length - 1)];
        for (int pass = 0; pass < 2; pass++)
        {
            Point sample = pass == 0 ? center : EntryFloor;
            int x = originX + sample.X + Shift(row) * 6;
            int y = originY + sample.Y;
            int range = pass == 0 ? 12 : 30;
            for (int offset = 0; offset <= range * 2; offset++)
            {
                int dx = Shift(offset);
                for (int j = 0; j <= 8; j++)
                {
                    int dy = Shift(j);
                    Vector2 candidate = new((x + dx + .5f) * 16f, (y + dy) * 16f);
                    if (pass == 0 && !InsideRoom(zone, candidate)) continue;
                    if (!IsStandPoint(candidate) || IsOccupied(candidate, ignoreNpc)) continue;
                    feet = candidate;
                    return true;
                }
            }
        }
        feet = default;
        return false;
    }

    private static int Shift(int index) => index == 0 ? 0 : (index + 1) / 2 * ((index & 1) == 0 ? -1 : 1);

    // The invisible strip between painted rooms has solid floor as well.
    internal static bool InsideRoom(int zone, Vector2 feet)
    {
        float middle = (RhodesIslandLandship.OriginX + ZoneFloors[zone].X + .5f) * 16f;
        return Math.Abs(feet.X - middle) <= (zone == 3 ? 13 : 11) * 16f;
    }

    internal static bool IsStandPoint(Vector2 feet)
    {
        int x = (int)(feet.X / 16f), y = (int)(feet.Y / 16f);
        if (!WorldGen.InWorld(x, y, 5)) return false;
        // Width 18 centred on a tile touches both neighbours, but only the middle tile must support it.
        Tile floor = Main.tile[x, y];
        if (!floor.HasUnactuatedTile || floor.IsHalfBlock || floor.Slope != SlopeType.Solid ||
            !Main.tileSolid[floor.TileType] || Main.tileSolidTop[floor.TileType])
            return false;
        for (int i = x - 1; i <= x + 1; i++)
            for (int j = y - 3; j < y; j++)
            {
                Tile t = Main.tile[i, j];
                if (t.LiquidAmount > 0 || (t.HasUnactuatedTile && Main.tileSolid[t.TileType] &&
                    !Main.tileSolidTop[t.TileType])) return false;
            }
        return true;
    }

    private static bool IsOccupied(Vector2 feet, int ignoreNpc)
    {
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.whoAmI != ignoreNpc && npc.ModNPC is RhodesHomeResident && MathF.Abs(npc.Bottom.Y - feet.Y) < 42f &&
                MathF.Abs(npc.Bottom.X - feet.X) < VisitorSeparation)
                return true;
        return false;
    }
}

internal sealed class RhodesHomeResident : ModNPC
{
    internal bool Configured { get; private set; }
    internal int OperatorId { get; private set; }
    internal int Row { get; private set; } = -1;
    internal int Zone { get; set; }
    private Player model;
    private int nativeTextureType;
    private ulong lastVisualTick = ulong.MaxValue;
    private Vector2 anchor;
    private int walking, pause, direction, stepFrame;

    public override string Texture => "ArknightsMod/Content/NPCs/Friendly/Closure";

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 22;
        NPCID.Sets.NPCBestiaryDrawModifiers hide = new() { Hide = true };
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, hide);
    }

    public override void SetDefaults()
    {
        NPC.friendly = true;
        NPC.townNPC = false;
        NPC.aiStyle = -1;
        NPC.width = 18;
        NPC.height = 40;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.dontTakeDamage = true;
        NPC.lifeMax = 250;
        NPC.knockBackResist = 0f;
        NPC.damage = 0;
        NPC.direction = NPC.spriteDirection = -1;
    }

    public override bool CheckActive() => false;
    public override bool NeedSaving() => false;

    internal void Configure(RhodesCrewEntry entry, Vector2 feet)
    {
        OperatorId = entry.Id;
        Row = entry.Slot;
        Zone = entry.Zone;
        anchor = NPC.Bottom = feet;
        walking = 0;
        pause = 30 + Row * 17;
        direction = Row % 2 == 0 ? 1 : -1;
        NPC.GivenName = RhodesHomePlayer.Name(OperatorId);
        Configured = true;
    }

    private static OperatorProfile AmiyaLook => new(-1, 0, 0, false, 0, OperatorAttack.Bolt, "")
    {
        Identity = -1,
        HeadItemName = "AmiyaHead",
        BodyItemName = "AmiyaBody",
        LegsItemName = "AmiyaLegs"
    };

    private int greeting;
    internal static void React(int id)
    {
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is RhodesHomeResident resident && resident.OperatorId == id)
            {
                resident.greeting = 48;
                resident.pause = 75;
                resident.walking = 0;
                return;
            }
    }

    public override void AI()
    {
        if (!Configured || !RhodesIslandShip.AboardLandship || ScenarioDirector.IsTraveling)
        {
            NPC.active = false;
            return;
        }

        NPC.velocity = Vector2.Zero;
        Player viewer = Main.LocalPlayer;
        if (viewer.active && Vector2.DistanceSquared(viewer.Center, NPC.Center) < 112f * 112f)
        {
            float difference = viewer.Center.X - NPC.Center.X;
            if (MathF.Abs(difference) > 9f)
                NPC.direction = NPC.spriteDirection = difference > 0f ? 1 : -1;
            pause = 40;
            walking = 0;
        }
        else Roam();
        if (Main.dedServ || lastVisualTick == Main.GameUpdateCount) return;
        lastVisualTick = Main.GameUpdateCount;
        if (greeting > 0) greeting--;
        if (model == null && nativeTextureType == 0)
        {
            if (OperatorId == 62)
                nativeTextureType = ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Closure>();
            else if (OperatorId == 61)
                nativeTextureType = ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Kaltsit>();
            else if (OperatorId == -1)
                model = OperatorVisual.Create(Mod, AmiyaLook);
            else if (OperatorCatalog.TryGet(OperatorId, out OperatorProfile profile))
            {
                model = OperatorVisual.Create(Mod, profile with { WeaponType = 0 });
                if (profile.AppearancePath == null)
                {
                    // Clothing does not yet exist for every catalogue entry. Keep a visible
                    // uniformed stand-in until the corresponding set is added; the name is exact.
                    model.hair = 2 + (Math.Abs(OperatorId) % 20);
                    model.hairColor = Color.Lerp(new Color(43, 37, 54), new Color(179, 167, 189), Math.Abs(OperatorId % 13) / 12f);
                }
            }
        }
        if (model != null)
        {
            model.Bottom = NPC.Bottom;
            model.direction = NPC.direction;
            model.velocity = NPC.velocity;
            model.SetCompositeArmFront(greeting > 0, Player.CompositeArmStretchAmount.Full,
                -NPC.direction * (2.15f + .38f * MathF.Sin(greeting * .32f)));
            model.PlayerFrame();
        }
    }

    private void Roam()
    {
        if (pause > 0) { pause--; return; }
        if (walking == 0)
        {
            walking = Main.rand.Next(54, 151);
            if (MathF.Abs(NPC.Bottom.X - anchor.X) > 38)
                direction = Math.Sign(anchor.X - NPC.Bottom.X);
            else if (Main.rand.NextBool()) direction *= -1;
        }
        float dx = direction * .68f;
        Vector2 next = NPC.Bottom + new Vector2(dx, 0);
        bool blocked = (RhodesHomeCrew.InsideRoom(Zone, anchor) && !RhodesHomeCrew.InsideRoom(Zone, next)) ||
            MathF.Abs(next.X - anchor.X) > (Zone == 3 ? 132 : 90) ||
            !RhodesHomeCrew.IsStandPoint(next) || !RhodesHomeCrew.IsStandPoint(next + new Vector2(direction * 7, 0));
        if (!blocked)
            foreach (NPC neighbor in Main.ActiveNPCs)
            {
                if (neighbor.whoAmI == NPC.whoAmI || neighbor.ModNPC is not RhodesHomeResident) continue;
                Vector2 delta = neighbor.Bottom - next;
                if (MathF.Abs(delta.Y) < 42 && delta.X * direction is > 0 and < 38)
                { blocked = true; break; }
            }
        if (blocked || --walking <= 0)
        {
            walking = 0;
            pause = Main.rand.Next(55, 142);
            direction *= -1;
            return;
        }
        NPC.velocity.X = dx;
        NPC.direction = NPC.spriteDirection = direction;
        stepFrame++;
    }

    public override bool CanChat() => Configured && RhodesIslandShip.AboardLandship && !ScenarioDirector.IsTraveling;

    public override bool PreHoverInteract(bool mouseIntersects)
    {
        if (!CanChat()) return false;
        Player viewer = Main.LocalPlayer;
        const float reach = 7 * 16f;
        if (viewer.dead || Main.playerInventory || Main.mapFullscreen || Main.blockMouse || viewer.mouseInterface ||
            Vector2.DistanceSquared(viewer.Center, NPC.Center) > reach * reach ||
            !Collision.CanHitLine(viewer.position, viewer.width, viewer.height, NPC.position, NPC.width, NPC.height))
            return false;

        Main.instance.MouseText(RhodesHomePlayer.Name(OperatorId));
        viewer.cursorItemIconEnabled = false;
        viewer.noThrow = 2;
        if (Main.mouseRight && Main.mouseRightRelease && viewer.GetModPlayer<RhodesHomePlayer>().Meet(OperatorId))
        {
            Main.mouseRightRelease = false;
            RhodesHomePanel.Converse(OperatorId);
        }
        return false;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (!Configured) return false;
        if (model != null)
        {
            model.Bottom = NPC.Bottom;
            Main.PlayerRenderer.DrawPlayer(Main.Camera, model, model.position, 0f, Vector2.Zero);
            return false;
        }
        if (nativeTextureType == 0) return false;
        Main.instance.LoadNPC(nativeTextureType);
        Texture2D texture = TextureAssets.Npc[nativeTextureType].Value;
        int frames = Main.npcFrameCount[nativeTextureType];
        int row = NPC.velocity.X != 0 && frames >= 15 ? 2 + stepFrame / 8 % 12 : 0;
        var frame = texture.Frame(1, frames, 0, row);
        spriteBatch.Draw(texture, NPC.Bottom - screenPos + new Vector2(0f, 2f + 3f * MathF.Sin(greeting * MathF.PI / 48f)), frame, drawColor, 0f,
            new Vector2(frame.Width * .5f, frame.Height), 1f,
            NPC.spriteDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        return false;
    }
}


