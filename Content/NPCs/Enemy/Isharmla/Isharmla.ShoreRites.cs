using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    // The wide shore rectangle is 40 tiles across and 20 tiles high.
    // No tile, liquid or world data is changed. The encounter clock is
    // already synced, so joining clients only need the start and centre.
    private const int TearWidth = 40 * 16, TearHeight = 20 * 16;
    internal const int TearDuration = 600, ShoreCastLength = 60;
    private const int TearPeriod = 720, TearRelease = 40;
    private Vector2 tearCenter;
    private int tearAt = -1;

    internal int ShoreCastAge => Timer < 0 ? -1 : Timer % TearPeriod < ShoreCastLength ? Timer % TearPeriod :
        Cast is >= 84 and < 144 ? Cast - 84 : Cast is >= 232 and < 292 ? Cast - 232 : -1;
    private int TearAge => tearAt >= 0 ? Timer - tearAt : int.MaxValue;
    internal bool InTear(Vector2 point) => NPC.active && MissingPlayers == 0 && Stage == TideStage.Cantor && Transition == 0 &&
        TearAge is >= 0 and < TearDuration && Math.Abs(point.X - tearCenter.X) <= TearWidth * .5f &&
        Math.Abs(point.Y - tearCenter.Y) <= TearHeight * .5f;

    private void ShoreRites(Player player)
    {
        if (TearAge is >= 0 and < TearDuration) ShoreFrenzy.Source = this;
        if (ShoreCastAge >= 0)
            Gesture = IsharmlaRules.Envelope(ShoreCastAge, 0, ShoreCastLength, 12);
        if (Timer % TearPeriod == 0 && Authority)
        {
            tearCenter = IsharmlaRules.BoundedAim(player.Center);
            tearAt = Timer + TearRelease;
            NPC.netUpdate = true;
        }
        if (!Main.dedServ && TearAge == 0)
        {
            TidalParticles.Splash(tearCenter, false, .8f);
            IsharmlaPresentation.Cue(1, tearCenter);
        }
        if (Cast is not (124 or 272)) return;
        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item21 with { Volume = .48f, Pitch = .34f }, NPC.Center);
        if (!Authority) return;
        int n = 0;
        foreach (NPC target in Main.ActiveNPCs)
        {
            if (!SupportTarget(target) || target.life >= target.lifeMax) continue;
            // The launch angle fans out. Only the server resolves healing.
            Vector2 velocity = new Vector2((n % 5 - 2) * 2.6f, -8 - n % 3);
            var spray = SpawnShot(TideShot.HealingSpray, NPC.Center, velocity, 0, 0, duration: 115,
                style: target.whoAmI);
            if (spray != null) spray.Projectile.ai[0] = target.type;
            n++;
        }
    }

    internal bool SupportTarget(NPC n)
    {
        if (!n.active || n.life <= 0 || n.friendly || n.townNPC || n.dontTakeDamage || n.immortal ||
            n.boss || n.realLife >= 0 || n.lifeMax <= 5 || n.type == NPCID.TargetDummy ||
            n.ModNPC is Isharmla or IsharmlaDragon or IsharmlaSegment) return false;
        return n.ModNPC switch
        {
            IsharmlaSeaborn s => s.Boss == this,
            IsharmlaDrifter d => d.Encounter == Encounter && d.OwnerIndex == NPC.whoAmI,
            _ => n.CanBeChasedBy() && n.DistanceSQ(NPC.Center) <= 1500 * 1500
        };
    }

    private void PlungeVolley(Player p, int cycle)
    {
        int count = Cast == 147 ? 3 : 5;
        int handed = ((Cast / 100 + cycle) & 1) == 0 ? 1 : -1;
        Vector2 lockPoint = IsharmlaRules.BoundedAim(p.Center + Vector2.Clamp(p.velocity * 9f, new(-100), new(100)));
        for (int j = -count / 2; j <= count / 2; j++)
        {
            Vector2 aim = lockPoint + Vector2.UnitX * (j * 117);
            Vector2 top = aim + new Vector2(j * 49 - handed * 132, -820);
            // Ignore cramped lanes at a world edge, never clamp several onto the same point.
            if (top.X < 50 || top.X > Main.maxTilesX * 16 - 50) continue;
            int variant = j == 0 ? 2 : Math.Abs(j) - 1;
            SpawnShot(TideShot.Plunge, top, (aim - top).SafeNormalize(Vector2.UnitY), TideDamage.Volley,
                26 + (j * handed + count / 2) * 4, duration: 112, style: variant, target: aim);
        }
    }

    private static readonly Color Blight = new(189, 109, 255, 0);
    private static readonly Color Restoring = new(75, 255, 198, 0);

    private void DrawShoreCast()
    {
        if (ShoreCastAge >= 0)
        {
            bool tear = Timer % TearPeriod < ShoreCastLength;
            Vector2 focus = NPC.Center + new Vector2(NPC.spriteDirection * 29, -34);
            float wind = IsharmlaRules.Envelope(ShoreCastAge, 0, ShoreCastLength, 14);
            Color light = tear ? Blight : Restoring;
            CombatLight.Glint(focus, -1.2f, 49, light, wind);
            float radius = 12 + Math.Abs(ShoreCastAge - TearRelease) * .79f;
            for (int j = 0; j < 3; j++)
                CombatLight.Arc(focus, 0, radius, radius, j * 2.094f + .085f * Timer, 1.7f, 5, light, wind, 8);
        }

        int t = TearAge;
        if (t < -TearRelease || t >= TearDuration) return;
        float amount = Math.Min(1, Math.Min((t + TearRelease) / 28f, (TearDuration - t) / 30f));
        float pulse = .8f + .15f * MathF.Sin(t * .08f);
        Color color = Blight * (amount * pulse);
        Vector2 corner = tearCenter - new Vector2(TearWidth, TearHeight) * .5f;
        if (t < 0)
        {
            float u = (t + TearRelease) / (float)TearRelease;
            Vector2 drop = Vector2.Lerp(NPC.Center, tearCenter, u) - Vector2.UnitY * (132 * MathF.Sin(u * MathHelper.Pi));
            CombatLight.Glint(drop, -1.4f, 64, Blight, amount);
            IsharmlaVisuals.Ring(tearCenter, 68 - u * 56, color, 2);
        }
        else
        {
            // A faint film with a dark violet floor. The edge and its
            // receding waterline show the exact area and remaining time.
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle((int)(corner.X - Main.screenPosition.X), (int)(corner.Y - Main.screenPosition.Y),
                    TearWidth, TearHeight), new Rectangle(0, 0, 1, 1), new Color(26, 5, 43, 48) * amount);
            for (int j = 0; j < 32; j++)
            {
                float fraction = (j * .618f + t * (.003f + j % 4 * .0006f)) % 1;
                Vector2 mote = corner + new Vector2(16 + (j * 107 % (TearWidth - 32)) + 12 * MathF.Sin(t * .03f + j),
                    (1 - fraction) * TearHeight);
                CombatLight.Glint(mote, MathHelper.PiOver2, 13 + j % 5 * 4, Blight,
                    amount * MathF.Sin(fraction * MathHelper.Pi) * .65f);
            }
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 x = new(sign * TearWidth * .5f, 0), y = new(0, sign * TearHeight * .5f);
            IsharmlaVisuals.Line(tearCenter + x - y, tearCenter + x + y, color * .7f, 1.7f);
            IsharmlaVisuals.Line(tearCenter - x + y, tearCenter + x + y, color * .7f, 1.7f);
            Vector2 bar = x * (1 - Math.Max(0, t) / (float)TearDuration);
            CombatLight.Beam(tearCenter - bar + y, tearCenter + bar + y, 9, Blight, amount);
            CombatLight.Glint(tearCenter + bar + y, .7f, 29, Color.White, amount * .81f);
            CombatLight.Glint(tearCenter - bar + y, .7f, 29, Color.White, amount * .81f);
        }
    }
}

// Use the normal AI gate, so hard controls which suppress PreAI still
// suppress frenzy. Never replay a full NPC update (buffs, drops, networking).
public sealed class ShoreFrenzy : GlobalNPC
{
    internal static Isharmla Source;
    public override void Unload() => Source = null;

    public override void AI(NPC npc)
    {
        var boss = Source;
        if (boss == null || !boss.InTear(npc.Center) || !boss.SupportTarget(npc)) return;
        // The singer's own adds have explicit movement and attack clocks.
        // Other ordinary enemies in the field get one extra movement/AI
        // step. Preserve collision and don't feed doubled velocity back.
        if (npc.ModNPC is not IsharmlaSeaborn)
        {
            int type = npc.type;
            npc.position += npc.noTileCollide ? npc.velocity :
                Collision.TileCollision(npc.position, npc.velocity, npc.width, npc.height);
            if (npc.aiStyle >= 0) npc.VanillaAI();
            if (npc.active && npc.type == type) npc.ModNPC?.AI();
        }
        if (!Main.dedServ && npc.active && !npc.hide && npc.ModNPC is not IsharmlaReefBrood)
            Lighting.AddLight(npc.Center, .28f, .04f, .41f);
    }
}
