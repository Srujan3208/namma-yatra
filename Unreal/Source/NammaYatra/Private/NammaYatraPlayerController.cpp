#include "NammaYatraPlayerController.h"
#include "Kismet/GameplayStatics.h"
void ANammaYatraPlayerController::BeginPlay()
{
    Super::BeginPlay();
    bShowMouseCursor = false;
    SetInputMode(FInputModeGameOnly());
}
void ANammaYatraPlayerController::RestartJourney()
{
    if (UWorld* World = GetWorld())
    {
        const FName CurrentLevel(*UGameplayStatics::GetCurrentLevelName(World, true));
        UGameplayStatics::OpenLevel(World, CurrentLevel);
    }
}
void ANammaYatraPlayerController::TogglePause()
{
    const bool bPause = !UGameplayStatics::IsGamePaused(this);
    UGameplayStatics::SetGamePaused(this, bPause);
    SetShowMouseCursor(bPause);
    if (bPause) SetInputMode(FInputModeGameAndUI());
    else SetInputMode(FInputModeGameOnly());
}
void ANammaYatraPlayerController::ReturnToMainMenu()
{
    UGameplayStatics::OpenLevel(this, FName(TEXT("NY_MainMenu")));
}
