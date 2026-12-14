using UnrealBuildTool;
public class SkinCorridor:ModuleRules {
 public SkinCorridor(ReadOnlyTargetRules Target):base(Target){PCHUsage=PCHUsageMode.UseExplicitOrSharedPCHs;PublicDependencyModuleNames.AddRange(new[]{"Core","CoreUObject","Engine","InputCore","ProceduralMeshComponent","Json","RenderCore","RHI"});}
}
