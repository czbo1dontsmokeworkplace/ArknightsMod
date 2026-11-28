using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.OF.Mudstone_Colossus;

public partial class Mudstone_Colossus
{
	// 从小跳开始尝试，防止低顶洞口明明能过，却因固定大跳撞上洞顶。
	private static readonly float[] JumpSpeeds = [2.5f, 3.5f, 4.5f];
	private const int JumpPreviewTicks = 90;
	private const int BlockedRetryTicks = 15;
	// 巨像走得慢，低跳只要求前进半格；仍需完整的落点和头顶空间检查。
	private const float MinimumJumpAdvance = 8f;
	// 只尝试低跳；按脚底比较，目标高出一格且在附近时尝试可行路线。
	private const float TargetJumpHeight = 1f * 16f;
	private const float TargetJumpHorizontalRange = 8f * 16f;


	private const int DropSearchTiles = 16, DropRetryTicks = 15;
	// X 是身体左边缘应对准的位置，Y 是何时可以恢复横向追击的脚底高度。
	private Vector2? dropEntry;
	private int dropRetry;

	private bool FollowDropEntry(Player target, bool grounded) {
		float depth = target.Bottom.Y - NPC.Bottom.Y;
		if (dropRetry > 0) dropRetry--;
		if (IsAuthority && dropEntry == null && grounded && (depth >= target.height || (depth >= 16f && NPC.collideX)) && dropRetry == 0) {
			dropRetry = DropRetryTicks;
			dropEntry = FindDropEntry(target, Math.Min(depth, DropSearchTiles * 16f));
			if (dropEntry.HasValue) NPC.netUpdate = true;
		}

		if (dropEntry is not Vector2 entry) return false;
		float dx = entry.X - NPC.position.X;
		if (NPC.Bottom.Y >= entry.Y - 0.1f || target.Bottom.Y < entry.Y - 16f
			|| (grounded && Math.Abs(dx) < 0.01f && !CanDescendFrom(NPC.position, 1f))
			|| (NPC.collideX && !CanMoveHorizontally(NPC.position, Math.Clamp(dx, -MoveSpeed, MoveSpeed)))) {
			dropEntry = null;
			if (IsAuthority) NPC.netUpdate = true;
			return false;
		}

		// 窄坑入口的横向余量很小，跨过对准位置时可能被另一侧托住。
		if (Math.Abs(dx) > 0.01f) NPC.direction = Math.Sign(dx);
		float desired = Math.Clamp(dx, -MoveSpeed, MoveSpeed);
		float next = Approach(NPC.velocity.X, desired, Acceleration);
		NPC.velocity.X = Math.Clamp(next, -Math.Abs(dx), Math.Abs(dx));
		return true;
	}

	private Vector2? FindDropEntry(Player target, float depth) {
		bool oldUp = Collision.up, oldDown = Collision.down;
		try {
			Vector2 start = NPC.position;
			if (CanDescendFrom(start, depth)) return new Vector2(start.X, NPC.Bottom.Y + depth);
			float bestCost = float.MaxValue;
			Vector2? best = null;
			for (int direction = -1; direction <= 1; direction += 2) {
				Vector2 probe = start;
				int column = direction < 0 ? (int)Math.Ceiling(start.X / 16f) : (int)Math.Floor(start.X / 16f);
				for (int step = 1; step <= DropSearchTiles; step++) {
					float x = (column + step * direction) * 16f;
					if (!CanMoveHorizontally(probe, x - probe.X)) break;
					probe.X = x;
					if (!CanDescendFrom(probe, depth)) continue;
					float toTarget = target.Center.X - (x + NPC.width * 0.5f);
					Vector2 below = probe + new Vector2(0f, depth);
					if (!CanMoveHorizontally(below, Math.Clamp(toTarget, -16f, 16f))) continue;
					float cost = Math.Abs(x - start.X) + Math.Abs(toTarget);
					if (cost < bestCost) {
						best = new Vector2(x, NPC.Bottom.Y + depth);
						bestCost = cost;
					}
					break;
				}
			}
			return best;
		}
		finally {
			Collision.up = oldUp;
			Collision.down = oldDown;
		}
	}

	private bool CanDescendFrom(Vector2 position, float depth) {
		bool fallThrough = CanFallThroughPlatforms() == true;
		while (depth > 0f) {
			float dy = Math.Min(depth, 16f);
			if (Collision.TileCollision(position, new Vector2(0f, dy), NPC.width, NPC.height, fallThrough, fallThrough).Y < dy - 0.01f)
				return false;
			position.Y += dy;
			depth -= dy;
		}
		return true;
	}

	public override void SendExtraAI(BinaryWriter writer) {
		writer.Write(dropEntry.HasValue);
		if (dropEntry is Vector2 entry) {
			writer.Write(entry.X);
			writer.Write(entry.Y);
		}
	}

	public override void ReceiveExtraAI(BinaryReader reader) {
		dropEntry = reader.ReadBoolean() ? new Vector2(reader.ReadSingle(), reader.ReadSingle()) : null;
	}

	/// <summary>落地时处理附近高处的目标；遇到障碍仍先迈台阶，再检查可行的跳跃路线。</summary>
	private void MoveAcrossTerrain() {
		if (NPC.velocity.X * NPC.direction <= 0f) return;
		Vector2 forward = new(NPC.velocity.X, 0f);
		if (CanMoveHorizontally(NPC.position, forward.X)) {
			if (NPC.HasValidTarget) {
				Player target = Main.player[NPC.target];
				if (NPC.Bottom.Y - target.Bottom.Y >= TargetJumpHeight
					&& Math.Abs(target.Center.X - NPC.Center.X) <= TargetJumpHorizontalRange)
					TryJump(TargetJumpHeight);
			}
			return;
		}

		// 原版 StepUp 会识别半砖、斜坡和一格台阶，同时检查头顶空间。
		Vector2 stepPosition = NPC.position, stepVelocity = forward;
		float stepSpeed = NPC.stepSpeed, gfxOffset = NPC.gfxOffY;
		Collision.StepUp(ref stepPosition, ref stepVelocity, NPC.width, NPC.height,
			ref stepSpeed, ref gfxOffset);
		Vector2 lift = stepPosition - NPC.position;
		if (lift.Y < 0f && lift.Y >= -16.1f
			&& Vector2.DistanceSquared(Collision.TileCollision(NPC.position, lift, NPC.width, NPC.height), lift) < 0.01f
			&& CanMoveHorizontally(stepPosition, forward.X)) {
			NPC.position = stepPosition;
			NPC.stepSpeed = stepSpeed;
			NPC.gfxOffY = gfxOffset;
			if (IsAuthority) NPC.netUpdate = true;
			return;
		}

		TryJump();
	}

	private void TryJump(float minimumRise = 0f) {
		if (!IsAuthority || JumpCooldown > 0f) return;
		// 路线不可用时限频重试，避免逐帧预测。
		JumpCooldown = BlockedRetryTicks;
		foreach (float speed in JumpSpeeds) {
			if (!CanCompleteJump(speed, minimumRise)) continue;
			NPC.velocity.Y = -speed;
			JumpCooldown = 45;
			NPC.netUpdate = true;
			return;
		}
	}

	private bool CanMoveHorizontally(Vector2 position, float distance) {
		Vector2 allowed = Collision.TileCollision(position, new Vector2(distance, 0f), NPC.width, NPC.height);
		return Math.Abs(allowed.X - distance) < 0.01f;
	}

	/// <summary>用真实宽高和原版碰撞预测一段抛物线。完整身体要通过洞口，落地后前方也须可走。</summary>
	private bool CanCompleteJump(float speed, float minimumRise) {
		Vector2 start = NPC.position, position = start;
		float peakRise = 0f;
		Vector2 velocity = new(NPC.velocity.X, -speed);
		float gravity = NPC.gravity;
		if (gravity <= 0f) return false;
		bool fallThrough = CanFallThroughPlatforms() == true;
		// 预判不能污染原版碰撞的输出标志；这些标志不是 NPC 自身的 collideX/collideY。
		bool oldUp = Collision.up, oldDown = Collision.down;
		bool oldStair = Collision.stair, oldStairFall = Collision.stairFall, oldSloping = Collision.sloping;
		try {
			for (int tick = 0; tick < JumpPreviewTicks; tick++) {
				if (tick > 0) velocity.X = Approach(velocity.X, NPC.direction * MoveSpeed, Acceleration);
				velocity.Y = Math.Min(velocity.Y + gravity, NPC.maxFallSpeed);
				Vector2 allowed = Collision.TileCollision(position, velocity, NPC.width, NPC.height, fallThrough, fallThrough);
				// 撞顶的路线直接否决，再尝试其他高度，不把“跳到洞顶”当成能通行。
				if (velocity.Y < 0f && allowed.Y > velocity.Y + 0.01f) return false;
				position += allowed;
				bool landed = velocity.Y > 0f && allowed.Y < velocity.Y - 0.01f;
				Vector4 slope = Collision.SlopeCollision(position, allowed, NPC.width, NPC.height, gravity, fallThrough);
				landed |= velocity.Y > 0f && slope.Y < position.Y - 0.01f;
				position = new Vector2(slope.X, slope.Y);
				peakRise = Math.Max(peakRise, start.Y - position.Y);
				velocity = new Vector2(slope.Z, slope.W);
				if (landed) {
					// 达到要求的高度、至少前进半格，且落脚后能继续行走，才允许起跳。
					return peakRise >= minimumRise && (position.X - start.X) * NPC.direction >= MinimumJumpAdvance
						&& CanMoveHorizontally(position, NPC.direction * MoveSpeed);
				}
				if (position.Y > start.Y + 64f) return false;
			}
			return false;
		}
		finally {
			Collision.up = oldUp;
			Collision.down = oldDown;
			Collision.stair = oldStair;
			Collision.stairFall = oldStairFall;
			Collision.sloping = oldSloping;
		}
	}
}
