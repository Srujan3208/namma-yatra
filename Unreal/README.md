# Namma Yatra — Unreal Engine 5.9 workspace

This folder is the new Unreal Engine migration workspace. The Unity project remains at the repository root and is not deleted.

## Open the project

1. Install Epic Games Launcher and Unreal Engine 5.9.
2. Install the matching C++ toolchain (Visual Studio 2022/2026 components supported by the selected UE 5.9 build) and Windows SDK.
3. Open Unreal/NammaYatra.uproject directly in Unreal Editor.
4. Allow project files to regenerate, then compile the NammaYatra editor target.
5. Enable/install the Android SDK/NDK through the Unreal Android setup before attempting Android packaging.

## Current state

The repository contains an Unreal C++ project scaffold, Chaos vehicle pawn base, explicit D/N/R gear API, player controller restart/pause API, and renderer configuration. It is not yet a complete game. It has no Unreal levels, imported Unreal assets, vehicle skeletal mesh/wheel bones, Chaos wheel setup, Enhanced Input mapping assets, UMG widgets, audio, landscape or packaged output.

## Existing art sources

The Unity branch contains Blender source files and OBJ exports under Blender/ and Assets/Resources/Models/. These are source material for migration, not automatically Unreal-ready assets. In particular, the current rickshaw export is joined geometry and needs a separate-part / skeletal re-authoring pass for animated wheels, steering, suspension, doors and accessories.

## Build and release policy

Do not claim a build is playable until the project compiles in Unreal 5.9, levels and assets are imported, target builds package, and actual devices/browsers are tested. WebAssembly/WebGPU support in UE 5.9 is experimental. Pixel Streaming needs an independently provisioned GPU host; Cloudflare Worker alone cannot host the Unreal renderer.
