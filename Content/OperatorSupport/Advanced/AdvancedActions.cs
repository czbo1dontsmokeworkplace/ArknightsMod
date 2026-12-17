using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedPerformance
{
    private string Rest() => (id, mode) switch
    {
        (Mudrock, 3) => "Skill_2_Sleep",
        (Reed, 3) => "Skill_3_Loop",
        (Entelechia or Lin or Typhon or Necrass, 3) => "Skill_3_Idle",
        (Fiammetta or Gavial or Ulpianus or Nian or Mudrock or Carnelian, 2) => "Skill_2_Idle",
        (Carnelian, 1) or (Fiammetta, 3) => "Skill_Idle",
        (Typhon, 2) => "Skill_2_2_Idle",
        (Blaze or Lin, 1) => "Skill_1_Idle",
        (Lin, 2) => "Skill_3_Idle",
        (Wisadel, 3) => downward ? "Skill_Down_3_Idle" : "Skill_3_Idle",
        (Rosmontis or Tragodia, 3) => "Skill_3_Loop",
        (Oblivionis, 2) => "Skill_2_Idle_A",
        (Oblivionis, 3) => "Skill_2_Idle_B",
        (Oblivionis, 4) or (Closure, 3) => "Skill_3_Idle",
        (Closure or Tragodia, 2) => "Skill_2_Idle",
        (Ebenholz, 1) => "Skill_1_Idle",
        (Wisadel, 2) when cooldown > 0 => "Skill_2_Idle",
        _ => "Idle"
    };


    private string Attack() => id switch
    {
        Wisadel => WisadelAction(),
        Rosmontis => RosmontisAction(),
        Tragodia => TragodiaAction(),
        Closure => ClosureAction(),
        Ebenholz => EbenholzAction(),
        Oblivionis => OblivionisAction(),
        TexasAlter => TexasAlterAction(),
        Entelechia => EntelechiaAction(),
        Fiammetta => FiammettaAction(),
        Chen => ChenAction(),
        Gavial => GavialAction(),
        Reed => ReedAction(),
        Necrass => NecrassAction(),
        Carnelian => CarnelianAction(),
        Typhon => TyphonAction(),
        Bagpipe => BagpipeAction(),
        Ulpianus => UlpianusAction(),
        Lin => LinAction(),
        Nian => NianAction(),
        Blaze => BlazeAction(),
        Mudrock => MudrockAction(),
        _ => "Idle"
    };

}
