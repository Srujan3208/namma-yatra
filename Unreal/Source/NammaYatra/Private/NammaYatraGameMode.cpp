#include "NammaYatraGameMode.h"
#include "NammaYatraPlayerController.h"
#include "NammaYatraVehiclePawn.h"
ANammaYatraGameMode::ANammaYatraGameMode()
{
    DefaultPawnClass = ANammaYatraVehiclePawn::StaticClass();
    PlayerControllerClass = ANammaYatraPlayerController::StaticClass();
}
