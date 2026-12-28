# Unity CI activation setup

The Phase 2 static validator does not need a Unity licence and is already passing. Unity Play Mode and WebGL build workflows use GameCI and require a valid Unity Editor activation.

## Add repository secrets

Open the GitHub repository, then:

1. Settings → Secrets and variables → Actions.
2. Select **New repository secret**.
3. Add the secrets for the Unity licence type attached to your Unity account.

### Unity Personal
1. In Actions, run **Request Unity Personal license activation file**.
2. Download the generated .alf artifact.
3. Open https://license.unity3d.com/manual, upload the .alf file, choose Personal and download the resulting .ulf license file.
4. Add these repository secrets:
   - UNITY_LICENSE — the complete contents of the .ulf file.
   - UNITY_EMAIL — the email used by Unity Hub.
   - UNITY_PASSWORD — the Unity account password.

### Unity Pro / Plus
- UNITY_EMAIL
- UNITY_PASSWORD
- UNITY_SERIAL — the Unity serial number.

### Enterprise / Industry
- UNITY_LICENSE — the contents of the activated .ulf licence file.

Personal activation requires all three secrets (UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD). The activation-request workflow generates the .alf file without needing existing secrets. Pro/Plus activation requires UNITY_EMAIL, UNITY_PASSWORD and UNITY_SERIAL. Never commit licence files, passwords or serials to the repository and do not paste them into ChatGPT.

## Run the validation

After adding the secrets, open the repository Actions tab and manually run:

- **Namma Yatra Unity Play Mode validation**
- **Namma Yatra WebGL build validation**

The Play Mode test waits for the actual runtime bootstrap, then checks the Copernicus terrain, full-route road collider coverage at regular intervals, terrain clearance, variable width profile, shoulder collider, three-wheel vehicle contact, OSM roadside features, water reflections, mist, light shafts, camera SSAO/motion blur and rendering assets. The WebGL build processor applies the player settings automatically before build.

The WebGL workflow builds the player with Unity 6000.6.12f1 and uploads the build artifact if successful.

## Current state

The static asset and C# syntax validation passed on the current Phase 2/3 branch. Unity Play Mode and WebGL workflows were attempted, but GameCI reported that no Unity activation method/secrets were configured. This is an external account/licensing prerequisite, not a source-code test failure.
