using UnrealBuildTool;
public class SkinCorridorTarget : TargetRules {
 public SkinCorridorTarget(TargetInfo Target):base(Target){Type=TargetType.Game;DefaultBuildSettings=BuildSettingsVersion.Latest;ExtraModuleNames.Add("SkinCorridor");}
}
