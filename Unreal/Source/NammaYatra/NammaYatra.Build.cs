using UnrealBuildTool;
public class NammaYatra : ModuleRules
{
    public NammaYatra(ReadOnlyTargetRules Target) : base(Target)
    {
        PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
        PublicDependencyModuleNames.AddRange(new[]
        {
            "Core", "CoreUObject", "Engine", "InputCore",
            "EnhancedInput", "ChaosVehicles", "ChaosVehiclesCore",
            "UMG", "Slate", "SlateCore"
        });
    }
}
