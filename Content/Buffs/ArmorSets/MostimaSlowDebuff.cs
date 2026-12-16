using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Buffs.ArmorSets
{
	public class MostimaSlowDebuff : ModBuff
	{
		public const int DurationTicks = 2 * 60;
		public const float SlowRatio = 0.15f;

		public override void SetStaticDefaults() {
			Main.debuff[Type] = true;
			Main.pvpBuff[Type] = true;
		}
	}
}
