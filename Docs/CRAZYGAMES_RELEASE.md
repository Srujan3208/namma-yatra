# CrazyGames WebGL release checklist

## Platform integration in this repository
- `Assets/Plugins/WebGL/CrazyGamesBridge.jslib` loads the official CrazyGames HTML5 SDK v3 in the WebGL page and initializes it asynchronously.
- `Assets/Scripts/Platform/CrazyGamesPlatform.cs` exposes gameplay start/stop and midgame/rewarded ad requests to Unity scenes.
- The bridge is compiled only for WebGL player builds. Editor/desktop builds safely skip platform calls.
- Add exactly one active GameObject named `CrazyGamesPlatform` to the bootstrap scene and attach the `CrazyGamesPlatform` component. Keep it alive across scene changes (the component calls DontDestroyOnLoad).
- Call `GameplayStart()` only when the player enters the actual playable driving state. Call `GameplayStop()` when the game enters a menu, pause screen, or other gameplay break; call start again on resume.
- Midgame ads belong only at natural breaks (e.g. after completing a route segment or after a crash/retry screen), never during driving. Rewarded ads must be optional and grant the reward only from the successful ad-finished event. Do not award anything on ad error.
- The ad bridge pauses time and audio only after the SDK reports that the ad has actually started, and restores them on finish/error.
- SDK initialization failure must not prevent the game from being playable.

## Important SDK integration note
This repository uses the CrazyGames official HTML5 SDK v3 through Unity's WebGL JavaScript plugin bridge. It does not bundle a third-party ad network or request external ads. The official SDK script is loaded from `https://sdk.crazygames.com/crazygames-sdk-v3.js` at runtime. Test in CrazyGames Preview after uploading a build; localhost/editor behavior uses SDK test behavior and does not prove production ad fill.

## Unity WebGL build configuration
1. Install Unity WebGL Build Support for the selected Unity 6 LTS editor.
2. Switch Build Settings to WebGL.
3. Use landscape orientation for desktop; support touch controls if mobile is enabled in the CrazyGames submission.
4. Use a compressed build (Brotli or Gzip) only with hosting/server response headers configured as required by Unity. Validate the uploaded preview, not just a local file open.
5. Use relative URLs for all bundled assets. Avoid dependencies on local filesystem paths.
6. Keep initial download at or below 50 MB; 20 MB or less is needed for mobile homepage eligibility. Keep total game files at or below 250 MB and file count at or below 1500.
7. Test Chrome and Edge, keyboard/mouse, touch where enabled, browser resize, focus changes, audio, pause/resume, and 4 GB Chromebook-class memory/performance.
8. Do not rely on a very large initial scene. Keep the first playable driving state lightweight; stream later environment content only after gameplay starts.
9. Use the CrazyGames Preview tool from the Developer Portal before submission.

## Submission
- Create a game entry in the CrazyGames Developer Portal.
- Upload the complete Unity WebGL build output (all generated files, not only the .wasm file).
- Provide title, description, controls, landscape orientation, age/content metadata, cover image and gameplay screenshots/video as requested.
- Submit for review. SDK integration and technical compliance do not guarantee acceptance or monetization; CrazyGames reviews game quality and policy compliance.

## Current project limitations
The repository is not yet a complete Unity project or playable game. It currently has code foundations only: no configured Unity scene, no final auto-rickshaw prefab/model, no real route GeoJSON/elevation dataset, no terrain/world assets, no audio/UI, and no WebGL build. This release checklist prepares the platform integration; it is not a claim that the game is ready to upload.
