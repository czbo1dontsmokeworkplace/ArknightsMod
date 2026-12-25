using ArknightsMod.Content.Items.Armor.NeoArmorReforge;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

// Both layers participate in the normal player DrawData pass. No world lighting,
// global random calls, Dust slots, gameplay projectiles or extra network state.
internal sealed class SetLightBack : PlayerDrawLayer
{
	public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Wings);
	protected override void Draw(ref PlayerDrawSet info) => SetLight.Draw(ref info, true);
}

internal sealed class SetLightFront : PlayerDrawLayer
{
	public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.ArmOverItem);
	public override void Load() {
		if (!Main.dedServ)
			SetLight.Bloom = ModContent.Request<Texture2D>("ArknightsMod/Content/Astrology/Art/BloomCircle");
	}
	public override void Unload() => SetLight.Bloom = null;
	protected override void Draw(ref PlayerDrawSet info) => SetLight.Draw(ref info, false);
}

internal readonly partial struct SetLight
{
	// Visual clock only. A short tail also makes an instant skill visible. Equipping
	// a different suit never replays the previous skill or carries over its light.
	private sealed class Exposure
	{
		public int Head;
		public uint Last, Activation, Start;
		public bool Active;
		public float Power;

		public void Sample(int head, WeaponPlayer skill, uint now) {
			uint elapsed = now - Last;
			bool on = skill.SkillActive;
			if (head != Head || elapsed > 60) {
				Head = head;
				Start = now - 60;
				Power = on ? 1 : 0;
			}
			else if (skill.SkillActivationId != Activation || (on && !Active))
				Start = now;
			float target = on || now - Start < 13 ? 1 : 0;
			Power += MathHelper.Clamp(target - Power, -.059f * elapsed, .135f * elapsed);
			Activation = skill.SkillActivationId;
			Active = on;
			Last = now;
		}
	}

	internal static Asset<Texture2D> Bloom;
	private static readonly ConditionalWeakTable<Player, Exposure> History = new();
	private readonly Player p;
	private readonly List<DrawData> list;
	private readonly Vector2 center;
	private readonly bool back;
	private readonly float t, power, flash, opacity;
	private const float Tau = MathHelper.TwoPi;
	private static readonly Color Ink = new(21, 17, 36);
	private static readonly Color Snow = new(245, 251, 255);

	internal static void Draw(ref PlayerDrawSet info, bool behind) {
		Player player = info.drawPlayer;
		if (Main.dedServ || Main.gameMenu || info.shadow != 0 ||
			!player.active || player.dead || player.invis || player.ghost || player.armor[0].IsAir)
			return;
		int type = player.armor[0].type;
		if (NeoArmorReforgeSetLoader.GetVanity(type) is not NeoArmorReforgeVanityHead head ||
			!NeoArmorReforgeSetLoader.IsFullSetEquipped(player, head))
			return;
		Exposure e = History.GetOrCreateValue(player);
		uint tick = Main.GameUpdateCount;
		e.Sample(type, player.GetModPlayer<WeaponPlayer>(), tick);
		new SetLight(ref info, behind, e, tick).Paint(head.Name);
	}

	private SetLight(ref PlayerDrawSet info, bool behind, Exposure e, uint tick) {
		p = info.drawPlayer;
		list = info.DrawDataCache;
		center = (info.Position - Main.screenPosition + p.Size * .5f).Floor();
		back = behind;
		t = (tick % 360000u) / 60f + p.whoAmI * .37f;
		power = e.Power;
		flash = MathF.Max(0f, 1f - (tick - e.Start) / 22f);
		opacity = MathHelper.Clamp((255f - p.immuneAlpha) / 255f, 0f, 1f);
	}

	private float Life => MathHelper.Clamp(p.statLife / (float)Math.Max(1, p.statLifeMax2), 0, 1);
	private float Strength => .42f + .46f * power + .12f * flash;
	private static float Sin(float n) => MathF.Sin(n);
	private static float Cos(float n) => MathF.Cos(n);
	private static float Wave(float n) => .5f + .5f * Sin(n);
	private static float Frac(float n) => n - MathF.Floor(n);
	private static float Envelope(float f) => MathF.Max(0, Sin(MathHelper.Pi * f));
	private static Color Hex(int value) => new(value >> 16, (value >> 8) & 255, value & 255);
	private Vector2 At(float x, float y) => center + new Vector2(MathF.Round(x) * p.direction, MathF.Round(y) * p.gravDir);

	// All coordinates are local to a 20 x 42 character, facing right. Alpha-zero
	// premultiplied tints let the sprite batch add a soft light without End/Begin.
	private void Mark(float x, float y, float w, float h, Color color, float alpha, float angle = 0) {
		if (alpha < .025f || w <= 0 || h <= 0)
			return;
		list.Add(new DrawData(TextureAssets.MagicPixel.Value, At(x, y), new Rectangle(0, 0, 1, 1),
			color * (MathF.Min(1, alpha) * opacity), angle * p.direction * p.gravDir, new Vector2(.5f),
			new Vector2(w, h), SpriteEffects.None, 0));
	}

	private void Glow(float x, float y, Color color, float size, float alpha, float stretch = 1) {
		if (alpha < .02f || Bloom?.IsLoaded != true)
			return;
		Texture2D tex = Bloom.Value;
		color.A = 0;
		list.Add(new DrawData(tex, At(x, y), null, color * (alpha * opacity), 0,
			tex.Size() * .5f, new Vector2(size * stretch / tex.Width, size / tex.Height), SpriteEffects.None, 0));
	}

	private void Line(float x, float y, float x2, float y2, Color c, float a, float w = 1) {
		float dx = x2 - x, dy = y2 - y;
		Mark(x + dx * .5f, y + dy * .5f, MathF.Sqrt(dx * dx + dy * dy) + .5f, w, c, a, MathF.Atan2(dy, dx));
	}

	private void Star(float x, float y, Color c, float a, float size = 3) {
		if (!back && y < -3f && MathF.Abs(x) < 11f)
			a *= .18f;
		if (a < .055f)
			return;
		Glow(x, y, c, 6 * size, a * .85f);
		Mark(x, y, 1, 2 * size + 1, c, a);
		Mark(x, y, 1.5f * size, 1, c, a);
		Mark(x, y, 2, 2, Snow, a);
	}

	private void Cross(float x, float y, Color c, float a, float size = 6) {
		Glow(x, y, c, size * 3, a * .78f);
		Mark(x, y, 2, size, c, a);
		Mark(x, y, size, 2, c, a);
		Mark(x, y, 2, 2, Snow, a * .9f);
	}

	private void Shard(float x, float y, Color c, float a, float size = 4, float angle = .7854f) {
		Mark(x, y, size + 1, size + 1, Ink, a * .75f, angle);
		Mark(x, y, size, size, c, a, angle);
		Mark(x, y - 1, size * .5f, 1, Snow, a * .85f, angle);
		Glow(x, y, c, size * 4, a * .57f);
	}

	private void Arc(float x, float y, float rx, float ry, float start, float length, Color c, float a, int count = 9, float w = 1) {
		float ox = x + rx * Cos(start), oy = y + ry * Sin(start);
		for (int i = 1; i <= count; i++) {
			float r = start + length * i / count, nx = x + rx * Cos(r), ny = y + ry * Sin(r);
			Line(ox, oy, nx, ny, c, a * (.24f + .76f * i / count), w);
			ox = nx;
			oy = ny;
		}
	}

	// A finite stream, evaluated directly at draw time. No particles survive
	// swapping sets or changing worlds. Vary the paths, never the gameplay RNG.
	private void Drift(Color c, int count, float a, float spread = 25, float speed = .65f, float lean = 0, bool fall = false) {
		for (int i = 0; i < count; i++) {
			float f = Frac(t * speed * (1f + .12f * (i % 3)) + i * .618f);
			float side = Sin(i * 11.7f + .55f);
			float x = spread * side + lean * (f - .5f) + 3 * Sin(5 * f + i);
			float y = (fall ? -22 + 42 * f : 19 - 44 * f);
			// Leave the face and its expression readable.
			float clearance = MathHelper.SmoothStep(0f, 14f, MathHelper.Clamp((2 - y) / 8f, 0, 1));
			x = side < 0 ? MathF.Min(-clearance, x) : MathF.Max(clearance, x);
			float fade = Envelope(f) * a;
			if (i % 4 == 0)
				Star(x, y, c, fade, 2.2f);
			else
				Mark(x, y, 1 + i % 2, 2 + i % 3, c, fade, lean * .02f + .28f * Sin(i + 5 * f));
		}
	}
}