# Namma Yatra V12 — Review and Release Readiness

**Review date:** 30 December 2026  
**Authoritative source:** `namma-yatra-v12.zip`  
**Unity editor:** `6000.6.12f1`  
**Repository:** `Srujan3208/namma-yatra`  
**Development branch:** `unity6/crazygames-complete`  
**Deployment branch:** `webgl-deploy`  
**Live preview:** https://namma-yatra-preview.trean-ai-edge.workers.dev/

## Executive decision

**V12 source import and automated build: PASS.**  
**Unity Play Mode and repository static checks: PASS.**  
**WebGL publication to the deployment branch: PASS.**  
**Live gameplay and visual acceptance: NOT VERIFIED — release is not yet accepted as complete.**

The user reported that the live preview still looks like the previous game. That report is treated as an unresolved acceptance defect. A successful build or deployment commit is not proof that the intended V12 gameplay and visual changes are present.

## Evidence

| Area | Evidence | Result |
|---|---|---|
| V12 source import | Import workflow run [52748478532](https://github.com/Srujan3208/namma-yatra/actions/runs/52748478532) completed successfully | PASS |
| Unity version | `ProjectSettings/ProjectVersion.txt` reports `6000.6.12f1` | PASS |
| WebGL build | Artifact `NammaYatra-V12-WebGL`, 10.47 MB; SHA-256 `13c798fa1e200407ad1bb69e0b4670a609457c886b6836d3f2857fcf93d8169b` | PASS |
| Static validation | Run [52751280627](https://github.com/Srujan3208/namma-yatra/actions/runs/52751280627) completed successfully | PASS |
| Unity Play Mode | Run [52751280745](https://github.com/Srujan3208/namma-yatra/actions/runs/52751280745) completed successfully | PASS |
| WebGL publish | Run [52751280737](https://github.com/Srujan3208/namma-yatra/actions/runs/52751280737) completed successfully | PASS |
| Deployment branch | `webgl-deploy` at `0ea305c2420e4f95d7bae21c852524f767849e50`; contains loader plus data, framework and WASM build files | PASS |
| Deployment provenance | `deployment-provenance.txt` identifies source commit `6948206c8c69de6205b5cc0be07b6d5ae6710b7c`, import run `52748478532`, artifact and Unity version | PASS, but provenance alone does not prove gameplay identity |
| Cloudflare Worker origin | Worker script fetches assets from jsDelivr `Srujan3208/namma-yatra@webgl-deploy`, with GitHub raw fallback | PASS for configured origin |
| Live Unity initialization | Prior live inspection reported a browser-side WebGL initialization error; this does not prove all browsers lack WebGL | NOT VERIFIED |
| Expected V12 visuals/gameplay | User reports the preview still looks like the old game; no successful live visual comparison proving V12 changes | NEEDS WORK |

## Findings and risks

1. The V12 Unity import and build pipeline completed, and the WebGL artifact was published to `webgl-deploy`.
2. The Cloudflare Worker is configured to fetch the current `webgl-deploy` branch through jsDelivr, falling back to GitHub raw. Its deployment timestamp being older than the GitHub publication does **not**, by itself, prove it serves old files: the Worker reads the branch dynamically.
3. The publishing workflow writes a fixed source commit into provenance while selecting the latest successful V12 artifact. Future runs should derive provenance from the actual artifact-producing run and source commit rather than a hard-coded SHA.
4. The browser-based visual review could not inspect the game scene because Unity did not initialize in that inspection browser. Therefore the rickshaw, steering, dashboard, pedals, HUD, road, Western Ghats scenery, lighting, textures, camera and input controls remain unaccepted.
5. The user's report that the preview looks unchanged remains the primary unresolved release issue. The current evidence does not identify whether the cause is the V12 source content, artifact selection, loader/build mismatch, CDN caching, or live browser startup.

## Pending work — required before V12 acceptance

### P0 — Prove the live build identity and startup
- Fetch the live `index.html` and all referenced loader/data/framework/WASM assets from the Cloudflare hostname.
- Compare the live asset names, sizes and hashes with the exact V12 artifact and `webgl-deploy` branch.
- Verify response content types, Brotli content-encoding behavior, CORS and cache headers for each Unity asset.
- Run the live preview in a WebGL2-capable browser and capture the actual rendered game. If the inspection environment cannot run WebGL, mark this test NOT VERIFIED and use another supported browser environment; do not infer a game failure from one unsupported browser.

### P1 — Visual and gameplay acceptance
- Compare the running game against the three supplied visual reference screenshots.
- Verify the rickshaw exterior, steering handle, dashboard/instrument cluster, accelerator and brake, HUD layout, road, Western Ghats environment, lighting, shadows, textures and camera.
- Test keyboard and touch controls, steering, acceleration, braking, camera, checkpoints/route progression and restart behavior.
- Record actual screenshots and PASS / NEEDS WORK / NOT VERIFIED results. Do not mark unseen features as passed.

### P1 — Pipeline hardening
- Correct the V12 publish workflow so provenance is generated from the exact selected artifact's producing workflow run and commit, not a hard-coded source SHA.
- Add a post-publish smoke check that requests the deployed loader and every referenced Unity asset, validates status/content headers and checks that the deployed files match the artifact.
- Keep the existing rollback branches and prior deployment intact until the new preview passes live visual and gameplay acceptance.

### P2 — Release completion
- Re-run only the workflows required after their changes have passed the repository's preflight checks.
- Publish a final acceptance report with screenshots, asset-hash evidence, test results and the exact live URL.
- Only then mark V12 complete.

## Final status

**V12 is built and published to the deployment branch, but it is not yet visually or functionally accepted on the live Cloudflare preview.** The release remains open until the deployed artifact is proven to be the intended V12 build and the actual game is observed running with the expected changes.
