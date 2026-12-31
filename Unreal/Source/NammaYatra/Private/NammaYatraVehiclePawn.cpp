#include "NammaYatraVehiclePawn.h"
#include "ChaosVehicleMovementComponent.h"

ANammaYatraVehiclePawn::ANammaYatraVehiclePawn()
{
    PrimaryActorTick.bCanEverTick = false;
}
void ANammaYatraVehiclePawn::BeginPlay()
{
    Super::BeginPlay();
    SelectGear(0);
}
void ANammaYatraVehiclePawn::SetDriveInput(float Value)
{
    const float Input = FMath::Clamp(Value, 0.0f, 1.0f);
    if (UChaosVehicleMovementComponent* Movement = GetVehicleMovement())
    {
        Movement->SetThrottleInput(SelectedGear == 1 ? 0.0f : Input);
        Movement->SetBrakeInput(0.0f);
        Movement->SetTargetGear(SelectedGear == 2 ? -1 : (SelectedGear == 1 ? 0 : 1), true);
    }
}
void ANammaYatraVehiclePawn::SetBrakeInput(float Value)
{
    if (UChaosVehicleMovementComponent* Movement = GetVehicleMovement())
    {
        Movement->SetBrakeInput(FMath::Clamp(Value, 0.0f, 1.0f));
        if (Value > 0.05f) Movement->SetThrottleInput(0.0f);
    }
}
void ANammaYatraVehiclePawn::SetSteeringInput(float Value)
{
    if (UChaosVehicleMovementComponent* Movement = GetVehicleMovement())
        Movement->SetSteeringInput(FMath::Clamp(Value, -1.0f, 1.0f));
}
void ANammaYatraVehiclePawn::SelectGear(int32 GearIndex)
{
    SelectedGear = FMath::Clamp(GearIndex, 0, 2);
    if (UChaosVehicleMovementComponent* Movement = GetVehicleMovement())
    {
        Movement->SetThrottleInput(0.0f);
        Movement->SetBrakeInput(0.0f);
        Movement->SetTargetGear(SelectedGear == 2 ? -1 : (SelectedGear == 1 ? 0 : 1), true);
        Movement->SetUseAutomaticGears(false);
    }
}
