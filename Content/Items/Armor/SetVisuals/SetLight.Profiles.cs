using Microsoft.Xna.Framework;
using System;
using Terraria;

namespace ArknightsMod.Content.Items.Armor.SetVisuals;

internal readonly partial struct SetLight
{
	private void Paint(string head) {
		switch (head) {
			case nameof(Supporter.Deepcolor.DeepcolorHead):
				PaintTide();
				break;
			case nameof(Sniper.W.WHead):
				Ambush();
				break;
			case nameof(Guard.Melantha.MelanthaHead):
				Fearless();
				break;
			case nameof(Guard.Utage.UtageHead):
				Temper();
				break;
			case nameof(Caster.Haze.HazeHead):
				HexSmoke();
				break;
			case nameof(Defender.Saria.SariaHead):
				Calcify();
				break;
			case nameof(Sniper.KroosAlter.KkdyAlterHead):
				AutumnCrossbow();
				break;
			case nameof(Guard.Matoimaru.MatoimaruHead):
				Oni();
				break;
			case nameof(Defender.Beagle.BeagleHead):
				GuardPlates();
				break;
			case nameof(Sniper.Exusiai.ExusiaiHead):
				Angel(false);
				break;
			case nameof(Caster.Mostima.MostimaHead):
				Clockwork();
				break;
			case nameof(Guard.Skadi.SkadiHead):
				AbyssTide(false);
				break;
			case nameof(Guard.Entelechia.EntelechiaHead):
				Candles();
				break;
			case nameof(Caster.Amiya.AmiyaHead):
				Chimera();
				break;
			case nameof(Caster.Indigo.IndigoHead):
				Lattice();
				break;
			case nameof(Caster.Lava.LavaHead):
				Cinders();
				break;
			case nameof(Caster.Steward.StewardHead):
				Frost();
				break;
			case nameof(Defender.Cardigan.CardiganHead):
				Puppy();
				break;
			case nameof(Defender.Mudrock.MudrockHead):
				Bastion(false);
				break;
			case nameof(Defender.Nian.NianHead):
				Bastion(true);
				break;
			case nameof(Defender.Spot.SpotHead):
				MedicMist();
				break;
			case nameof(Defender.Vulcan.VulcanHead):
				Forge();
				break;
			case nameof(Guard.Chen.ChenHead):
				ChiXiao();
				break;
			case nameof(Guard.LaPluma.LaPlumaHead):
				BlackFeathers();
				break;
			case nameof(Guard.Lappland.LapplandHead):
				WhiteWolf();
				break;
			case nameof(Guard.Midnight.MidnightHead):
				MoonEdge();
				break;
			case nameof(Guard.Mlynar.MlynarHead):
				GoldenFlare();
				break;
			case nameof(Guard.Oblivionis.OblivionisHead):
				Nocturne();
				break;
			case nameof(Guard.Popukar.PopukarHead):
				SawTeeth();
				break;
			case nameof(Guard.Surtr.SurtrHead):
				Twilight();
				break;
			case nameof(Guard.Ulpianus.UlpianusHead):
				AbyssTide(true);
				break;
			case nameof(Medic.Ansel.AnselHead):
				DoubleHeal();
				break;
			case nameof(Medic.Hibiscus.HibiscusHead):
				Petals();
				break;
			case nameof(Medic.Kaltsit.KaltsitHead):
				Catalyst();
				break;
			case nameof(Medic.Warfarin.WarfarinHead):
				Blood();
				break;
			case nameof(Sniper.Adnachiel.AdnachielHead):
				GuideArrow();
				break;
			case nameof(Sniper.Catapult.CatapultHead):
				Fuse();
				break;
			case nameof(Sniper.Fartooth.FartoothHead):
				FarSight();
				break;
			case nameof(Sniper.Fiammetta.FiammettaHead):
				Phoenix();
				break;
			case nameof(Sniper.Kroos.KroosHead):
				TwinBolts();
				break;
			case nameof(Sniper.Melanite.MelaniteHead):
				BlueJet();
				break;
			case nameof(Sniper.Provence.ProvenceHead):
				WolfEye();
				break;
			case nameof(Sniper.Rosmontis.RosmontisHead):
				TacticalSignal();
				break;
			case nameof(Sniper.Typhon.TyphonHead):
				Siege();
				break;
			case nameof(Sniper.Wisadel.WisadelHead):
				Revenants();
				break;
			case nameof(Specialist.Dorothy.DorothyHead):
				Resonance();
				break;
			case nameof(Specialist.ExusiaiAlter.ExusiaiAlterHead):
				Angel(true);
				break;
			case nameof(Specialist.Manticore.ManticoreHead):
				Veil();
				break;
			case nameof(Specialist.Mizuki.MizukiHead):
				Jellyfish();
				break;
			case nameof(Specialist.Mortis.MortisHead):
				Mask();
				break;
			case nameof(Specialist.TexasAlter.TexalterHead):
				RainSwords();
				break;
			case nameof(Supporter.CivilightEterna.CivilightEternaHead):
				Dustlight();
				break;
			case nameof(Supporter.Ling.LingHead):
				InkDragon();
				break;
			case nameof(Supporter.Orchid.OrchidHead):
				Iris();
				break;
			case nameof(Supporter.Radian.RaidianHead):
				Signal();
				break;
			case nameof(Vanguard.Bagpipe.BagpipeHead):
				Turbine();
				break;
			case nameof(Vanguard.Fang.FangHead):
				Recovery();
				break;
			case nameof(Vanguard.Plume.PlumeHead):
				Tailwind();
				break;
			case nameof(Vanguard.Texas.TexasHead):
				TwinSwords();
				break;
			case nameof(Vanguard.Vanilla.VanillaHead):
				DragonScale();
				break;
		}
	}
}