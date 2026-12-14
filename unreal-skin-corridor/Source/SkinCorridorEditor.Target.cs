using UnrealBuildTool;
public class SkinCorridorEditorTarget : TargetRules {
 public SkinCorridorEditorTarget(TargetInfo Target):base(Target){Type=TargetType.Editor;DefaultBuildSettings=BuildSettingsVersion.Latest;ExtraModuleNames.Add("SkinCorridor");}
}
