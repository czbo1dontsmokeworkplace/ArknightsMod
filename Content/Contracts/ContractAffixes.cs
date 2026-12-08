using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Reunion = ArknightsMod.Content.NPCs.Enemy.ThroughChapter4;
using Tundra = ArknightsMod.Content.NPCs.Enemy.Chapter6;
using Sea = ArknightsMod.Content.NPCs.Enemy.Seamonster;
using Eraser = ArknightsMod.Content.NPCs.Enemy.OF.Red_label_Erase.Red_label_Erasee;
using Penetrator = ArknightsMod.Content.NPCs.Enemy.OF.Red_Label_Penetration.Red_Label_Penetration;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractAffixes : GlobalNPC
{
    public override bool InstancePerEntity => true;

    internal enum Kind : byte { None, Charge, Crossbow, Frost, Sea }
    internal const int MissileCap = 12;
    private const int ChargeTell = 39, RangedTell = 43, InvalidRetry = 35;
    private const byte Ready = 0, Telling = 1, Charging = 2;
    private Kind kind;
    private bool evaluated;
    private byte phase;
    private int countdown, cooldown;
    private Vector2 anchor, aim, start;
    private static int lastEncounter, lastWave;
    private static ulong retryAt;

    public override void SetDefaults(NPC npc)
    {
        kind = Kind.None;
        evaluated = false;
        phase = Ready;
        countdown = cooldown = 0;
        anchor = aim = start = Vector2.Zero;
    }

    internal static Kind Select(int stage, int wave, int type)
    {
        if (stage <= 0 || (stage == 1 && wave < 3) || (stage == 2 && wave < 2))
            return Kind.None;
        if (Is<Reunion.Soldier>(type) || Is<Reunion.SoldierLeader>(type) ||
            Is<Reunion.DoubleSword>(type) || Is<Tundra.SnowSoldier>(type) ||
            Is<Eraser>(type) || Is<Sea.ShellSeaRunner>(type))
            return Kind.Charge;
        if (Is<Reunion.CrossbowmanLeader>(type) || Is<Penetrator>(type))
            return Kind.Crossbow;
        if (stage >= 2 && (Is<Tundra.SnowSniper>(type) || Is<Tundra.SnowCaster>(type)))
            return Kind.Frost;
        if (stage >= 2 && (Is<Sea.NourishedPiercer>(type) || Is<Sea.PrimalSeaPiercer>(type) ||
            Is<Sea.FloatingSeaDrifter>(type)))
            return Kind.Sea;
        return Kind.None;
    }

    private static bool Is<T>(int type) where T : ModNPC => type == ModContent.NPCType<T>();
    private static bool Valid(NPC npc, ContractNpc mark) =>
        mark.Primary && !mark.Resolved && ContractRun.Owns(mark.Encounter) &&
        npc.active && npc.life > 1 && !npc.friendly && !npc.dontTakeDamage;

    public override void PostAI(NPC npc) => Update(npc, npc.GetGlobalNPC<ContractNpc>());

    internal void Update(NPC npc, ContractNpc mark)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Valid(npc, mark))
        {
            phase = Ready;
            return;
        }
        if (!evaluated)
        {
            evaluated = true;
            kind = Select(ContractRun.Stage, ContractRun.Wave, npc.type);
            cooldown = 70 + (npc.whoAmI * 17 % 74);
        }
        if (kind == Kind.None) return;
        Player player = Main.player[ContractRun.Owner];
        if (!player.active || player.dead)
        {
            phase = Ready;
            return;
        }

        if (phase == Telling)
        {
            if (kind == Kind.Charge)
            {
                if (npc.noGravity || Math.Abs(npc.Center.Y - start.Y) > 22 ||
                    Math.Abs(npc.Center.X - start.X) > 28)
                { Cancel(); return; }
                npc.velocity.X *= .18f;
            }
            else if (Vector2.DistanceSquared(npc.Center, start) > 112f * 112f ||
                !Clear(npc.Center, anchor))
            { Cancel(); return; }

            if (--countdown > 0) return;
            if (kind == Kind.Charge)
            {
                PlayCue(npc, SoundID.DD2_MonkStaffSwing);
                phase = Charging;
                countdown = 23;
                return;
            }
            Fire(npc, mark);
            return;
        }
        if (phase == Charging)
        {
            if (--countdown <= 0 || npc.collideX || npc.noGravity ||
                Math.Abs(npc.Center.Y - start.Y) > 38 ||
                (anchor.X - npc.Center.X) * aim.X <= 9)
            {
                npc.velocity.X *= .38f;
                retryAt = Main.GameUpdateCount + 38;
                Cancel(230);
                return;
            }
            npc.velocity.X = MathHelper.Lerp(npc.velocity.X, 10.5f * aim.X, .75f);
            if (!Main.dedServ && countdown % 3 == 0)
            {
                var motes = Dust.NewDustPerfect(npc.Bottom - 4 * Vector2.UnitY, DustID.Smoke,
                    new Vector2(-aim.X * 1.8f, -.8f), 100, default, .9f);
                motes.noGravity = true;
            }
            return;
        }

        if (--cooldown > 0) return;
        cooldown = InvalidRetry + npc.whoAmI % 19;
        if (!CanSchedule(mark.Encounter, npc.whoAmI)) return;
        start = npc.Center;
        Vector2 d = player.Center - start;
        if (kind == Kind.Charge)
        {
            if (npc.noGravity || !npc.collideY || Math.Abs(d.Y) > 55 || Math.Abs(d.X) < 85 || Math.Abs(d.X) > 227) return;
            float dir = Math.Sign(d.X);
            aim = new Vector2(dir, 0);
            anchor = start + aim * MathHelper.Clamp(Math.Abs(d.X) + 20, 110, 212);
            if (!GroundLane(npc, anchor.X)) return;
        }
        else
        {
            if (d.LengthSquared() < 150f * 150f || d.LengthSquared() > 560f * 560f || !Clear(start, player.Center))
                return;
            aim = d.SafeNormalize(Vector2.UnitX);
            anchor = player.Center;
        }
        phase = Telling;
        countdown = kind == Kind.Charge ? ChargeTell : RangedTell;
        retryAt = Main.GameUpdateCount + (ulong)countdown;
        PlayCue(npc, kind == Kind.Charge ? SoundID.DD2_MonkStaffGroundMiss : SoundID.Item8, .30f);
    }

    private void Cancel(int rest = InvalidRetry)
    {
        phase = Ready;
        countdown = 0;
        cooldown = rest;
    }

    private static bool GroundLane(NPC npc, float destinationX)
    {
        // CanHitLine deliberately rejects an edge ray with adjacent solid
        // tiles; a grounded lane always has those neighbors. Check a swept
        // body hull above the feet and test continuous support separately.
        Vector2 foot = npc.Bottom;
        int width = Math.Max(8, npc.width - 2);
        int height = Math.Max(8, npc.height - 6);
        int steps = (int)Math.Ceiling(Math.Abs(destinationX - foot.X) / 7f);
        for (int i = 1; i <= steps; i++)
        {
            float x = MathHelper.Lerp(foot.X, destinationX, i / (float)steps);
            if (Collision.SolidCollision(new Vector2(x - width * .5f, foot.Y - height - 3f), width, height))
                return false;
            if (!Collision.SolidCollision(new Vector2(x - 2f, foot.Y + 2f), 4, 12))
                return false;
        }
        return steps > 0;
    }
    private static bool Clear(Vector2 a, Vector2 b) => Collision.CanHitLine(a, 4, 4, b, 4, 4);

    private static bool CanSchedule(int encounter, int who)
    {
        int wave = ContractRun.Wave;
        if (lastEncounter != encounter || lastWave != wave)
        {
            lastEncounter = encounter;
            lastWave = wave;
            retryAt = 0;
        }
        if (Main.GameUpdateCount < retryAt) return false;
        foreach (NPC other in Main.ActiveNPCs)
        {
            if (other.whoAmI == who) continue;
            var otherMark = other.GetGlobalNPC<ContractNpc>();
            if (otherMark.Encounter == encounter && Valid(other, otherMark) &&
                other.GetGlobalNPC<ContractAffixes>().phase != Ready)
                return false;
        }
        return true;
    }

    private static int LiveMissiles(int encounter)
    {
        int count = 0;
        int type = ModContent.ProjectileType<ContractAffixMissile>();
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.type == type && shot.GetGlobalProjectile<ContractProjectile>().Encounter == encounter)
                count++;
        return count;
    }

    private void Fire(NPC npc, ContractNpc mark)
    {
        int count = ContractRun.Stage == 3 && kind != Kind.Crossbow ? 5 : 3;
        if (LiveMissiles(mark.Encounter) + count > MissileCap)
        {
            Cancel(100);
            return;
        }
        Vector2 fireAim = (anchor - npc.Center).SafeNormalize(aim);
        float speed = kind == Kind.Crossbow ? 9.5f : kind == Kind.Frost ? 7.7f : 7.1f;
        float spread = Spread(kind, count);
        int raw = kind switch { Kind.Crossbow => 16, Kind.Frost => 18, _ => 20 };
        int type = ModContent.ProjectileType<ContractAffixMissile>();
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0 : MathHelper.Lerp(-spread, spread, i / (count - 1f));
            int slot = Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center,
                fireAim.RotatedBy(angle) * speed, type, raw, 0f, ContractRun.Owner, (int)kind);
            if ((uint)slot < (uint)Main.maxProjectiles)
                Main.projectile[slot].GetGlobalProjectile<ContractProjectile>().Encounter = mark.Encounter;
        }
        retryAt = Main.GameUpdateCount + (ulong)(ContractRun.Stage == 3 ? 54 : 76);
        PlayCue(npc, kind == Kind.Crossbow ? SoundID.Item5 : SoundID.Item28, .45f);
        Cancel(210 + npc.whoAmI % 70);
    }

    private static float Spread(Kind kind, int count) => kind switch
    {
        Kind.Crossbow => .125f, Kind.Frost => count == 5 ? .26f : .18f, _ => count == 5 ? .34f : .23f
    };

    private static void PlayCue(NPC npc, SoundStyle sound, float volume = .48f)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(sound with { Volume = volume }, npc.Center);
    }

    internal static Color Tint(Kind kind) => kind switch
    {
        Kind.Charge => new(255, 181, 86), Kind.Crossbow => new(246, 120, 101),
        Kind.Frost => new(173, 228, 255), _ => new(108, 238, 218)
    };

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (phase != Telling || !Valid(npc, npc.GetGlobalNPC<ContractNpc>())) return;
        Color tint = Tint(kind);
        float grow = 1f - countdown / (float)(kind == Kind.Charge ? ChargeTell : RangedTell);
        float opacity = .4f + .48f * grow;
        if (kind == Kind.Charge)
        {
            Vector2 baseStart = new(start.X, npc.Bottom.Y - 4f);
            Vector2 end = new(anchor.X, baseStart.Y);
            Vector2 a = baseStart - screenPos, b = end - screenPos;
            Line(spriteBatch, a, b, new Color(20, 15, 20) * opacity, 8f);
            Line(spriteBatch, a, b, tint * opacity, 3f);
            float phaseOffset = grow * 30;
            for (float x = phaseOffset; x <= Vector2.Distance(a, b) - 13; x += 30)
            {
                Vector2 p = a + aim * x, q = p + aim * 10;
                Line(spriteBatch, p + Vector2.UnitY * 6f, q, tint * opacity, 2f);
                Line(spriteBatch, p - Vector2.UnitY * 6f, q, tint * opacity, 2f);
            }
            Line(spriteBatch, b - 9 * Vector2.UnitY, b + 9 * Vector2.UnitY, Color.White * opacity, 2f);
            return;
        }

        Vector2 c = npc.Center - screenPos;
        Vector2 dir = (anchor - npc.Center).SafeNormalize(aim);
        int count = ContractRun.Stage == 3 && kind != Kind.Crossbow ? 5 : 3;
        float reach = (anchor - npc.Center).Length();
        // Readable guides show every actual launch direction. The center line
        // reaches the locked target; the side guides remain fainter.
        for (int i = 0; i < count; i++)
        {
            bool middle = i == count / 2;
            Vector2 end = c + dir.RotatedBy(MathHelper.Lerp(-Spread(kind, count), Spread(kind, count), i / (count - 1f)))
                * Math.Min(reach, middle ? 420f : 245f);
            Line(spriteBatch, c, end, new Color(16, 16, 27) * opacity, middle ? 4f : 2.5f);
            Line(spriteBatch, c, end, tint * (opacity * (middle ? .88f : .55f)), middle ? 1.6f : 1f);
        }
        float spark = 3f + grow * 4f;
        Line(spriteBatch, c - Vector2.UnitY * spark, c + Vector2.UnitY * spark, Color.White * opacity, 2f);
        Line(spriteBatch, c - Vector2.UnitX * spark, c + Vector2.UnitX * spark, tint * opacity, 2f);
    }

    internal static void Line(SpriteBatch b, Vector2 from, Vector2 to, Color color, float thickness)
    {
        Vector2 delta = to - from;
        b.Draw(TextureAssets.MagicPixel.Value, from, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(),
            new Vector2(0, .5f), new Vector2(delta.Length(), thickness), SpriteEffects.None, 0f);
    }
}

public sealed class ContractAffixMissile : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;
    private ContractAffixes.Kind Theme => (ContractAffixes.Kind)(int)Projectile.ai[0];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 7;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 85;
    }

    public override void AI()
    {
        if (!ContractRun.Owns(Projectile.GetGlobalProjectile<ContractProjectile>().Encounter))
        {
            Projectile.active = false;
            return;
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Theme == ContractAffixes.Kind.Sea && Projectile.velocity.LengthSquared() < 118)
            Projectile.velocity *= 1.014f;
        Color tint = ContractAffixes.Tint(Theme);
        Lighting.AddLight(Projectile.Center, tint.ToVector3() * .32f);
        if (!Main.dedServ && Projectile.timeLeft % 3 == 0)
            Mote(Projectile.Center - Projectile.velocity * .35f, Projectile.velocity * -.12f, .8f);
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ || !ContractRun.Owns(Projectile.GetGlobalProjectile<ContractProjectile>().Encounter)) return;
        for (int i = 0; i < 6; i++)
            Mote(Projectile.Center, Main.rand.NextVector2Circular(2.2f, 2.2f), 1f);
    }

    private void Mote(Vector2 where, Vector2 velocity, float scale)
    {
        int dust = Theme switch
        {
            ContractAffixes.Kind.Crossbow => DustID.Torch,
            ContractAffixes.Kind.Frost => DustID.IceTorch,
            _ => DustID.Water
        };
        Dust d = Dust.NewDustPerfect(where, dust, velocity, 80, default, scale);
        d.noGravity = true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        SpriteBatch b = Main.spriteBatch;
        Vector2 c = Projectile.Center - Main.screenPosition;
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 side = new(-dir.Y, dir.X);
        Color tint = ContractAffixes.Tint(Theme);
        Vector2 previous = c;
        for (int i = 0; i < Projectile.oldPos.Length; i++)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) break;
            Vector2 point = Projectile.oldPos[i] + Projectile.Size * .5f - Main.screenPosition;
            float fade = 1f - (i + 1f) / (Projectile.oldPos.Length + 1);
            ContractAffixes.Line(b, previous, point, tint * (.55f * fade), 3.8f * fade);
            previous = point;
        }
        Vector2 tip = c + dir * 7.5f, back = c - dir * 6.5f;
        ContractAffixes.Line(b, back, tip, new Color(18, 20, 31), 7f);
        ContractAffixes.Line(b, back + dir * 1.5f, tip, tint, 4.2f);
        ContractAffixes.Line(b, c - dir * 2f, tip, Color.White, 1.5f);
        if (Theme != ContractAffixes.Kind.Crossbow)
        {
            ContractAffixes.Line(b, c - dir * 4f + side * 5f, tip, tint * .8f, 1.8f);
            ContractAffixes.Line(b, c - dir * 4f - side * 5f, tip, tint * .8f, 1.8f);
        }
        return false;
    }
}
