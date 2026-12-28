# CrazyGames WebGL release checklist

## Platform integration
- `Assets/Plugins/WebGL/CrazyGamesBridge.jslib` loads and initializes the official CrazyGames HTML5 SDK v3 at runtime.
- `Assets/Scripts/Platform/CrazyGamesPlatform.cs` exposes SDK readiness, gameplay start/stop, and midgame/rewarded ad requests.
- The bridge polls SDK/ad state from C#; it does not depend on a custom Unity loader template or a global `unityInstance` variable.
- Add one active GameObject with `CrazyGamesPlatform` in the bootstrap scene. The component persists across scene changes.
- Call `GameplayStart()` only when the player enters the playable driving state. Call `GameplayStop()` when entering a menu, pause screen or other break; call start again on resume.
- Midgame ads belong only at natural breaks, never during driving. Rewarded ads must be optional and grant the reward only after the successful ad-finished event. Never reward on ad error.
- The game pauses and mutes only after the SDK reports that an ad actually started. It resumes on finish/error.
- Respect the SDK game.settings.muteAudio value and settings-change listener; platform mute takes priority over any in-game audio control.
- SDK initialization failure must not prevent normal gameplay.

## Unity WebGL build
1. Install WebGL Build Support for the selected Unity 6 LTS editor.
2. Switch Build Settings to WebGL and use landscape orientation for desktop.
3. Ensure mobile controls work with touch if mobile is enabled in the CrazyGames submission.
4. Use compressed builds only when the hosting server sends the matching response headers. Validate the uploaded preview.
5. Use relative paths for bundled assets. Do not depend on local filesystem paths.
6. Keep initial download at or below 50 MB; 20 MB or less is needed for mobile homepage eligibility. Keep total game files at or below 250 MB and file count at or below 1500.
7. Test Chrome and Edge, keyboard/mouse, touch where enabled, browser resize, focus changes, audio, pause/resume, and 4 GB Chromebook-class performance.
8. Keep the first playable state lightweight. Load later environment sections only after gameplay starts.
9. Upload to the CrazyGames Developer Portal and test through its Preview tool before submitting.

## Submission
Upload the complete Unity WebGL build output, not only the .wasm file. Supply the title, description, controls, landscape orientation, content metadata, cover image and gameplay screenshots/video requested by the portal. SDK integration and technical compliance do not guarantee acceptance or monetization; CrazyGames reviews game quality and policy compliance.

## Project readiness
The repository now contains a Unity startup scene and a runtime-generated blockout vehicle, test road and driving HUD. It still does not contain the production auto-rickshaw asset, verified Someshwara–Agumbe–Sringeri GeoJSON/elevation, finished terrain/world, final sound assets, or a tested WebGL build. The CrazyGames bridge and prototype are committed code, not an upload-ready release.
