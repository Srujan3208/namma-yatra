#pragma once
#include "CoreMinimal.h"
#include "GameFramework/PlayerController.h"
#include "NammaYatraPlayerController.generated.h"
UCLASS()
class NAMMAYATRA_API ANammaYatraPlayerController : public APlayerController
{
    GENERATED_BODY()
public:
    virtual void BeginPlay() override;
    UFUNCTION(BlueprintCallable, Category="Session") void RestartJourney();
    UFUNCTION(BlueprintCallable, Category="Session") void TogglePause();
    UFUNCTION(BlueprintCallable, Category="Session") void ReturnToMainMenu();
};
