#pragma once
#include "CoreMinimal.h"
#include "WheeledVehiclePawn.h"
#include "NammaYatraVehiclePawn.generated.h"

UCLASS()
class NAMMAYATRA_API ANammaYatraVehiclePawn : public AWheeledVehiclePawn
{
    GENERATED_BODY()
public:
    ANammaYatraVehiclePawn();
    UFUNCTION(BlueprintCallable, Category="Driving") void SetDriveInput(float Value);
    UFUNCTION(BlueprintCallable, Category="Driving") void SetBrakeInput(float Value);
    UFUNCTION(BlueprintCallable, Category="Driving") void SetSteeringInput(float Value);
    UFUNCTION(BlueprintCallable, Category="Driving") void SelectGear(int32 GearIndex);
    UFUNCTION(BlueprintPure, Category="Driving") int32 GetSelectedGear() const { return SelectedGear; }
protected:
    virtual void BeginPlay() override;
private:
    // 0 Drive, 1 Neutral, 2 Reverse. Direction is selected explicitly.
    UPROPERTY(VisibleAnywhere, Category="Driving") int32 SelectedGear = 0;
};
