# Unity CI activation setup

The Phase 2 static validator does not need a Unity licence and is passing. Unity Play Mode and WebGL build workflows use GameCI and require a valid Unity Editor activation.

## Unity Personal (free)

1. Install/open Unity Hub on your Windows computer and sign in to the Unity account you want to use for CI.
2. Open Unity Hub → Preferences → Licenses.
3. Click **Add** → **Get a free Personal license**. If a Personal license is already listed, click Add and complete the activation again to ensure the .ulf file is created.
4. Locate the license file at:
   C:\ProgramData\Unity\Unity_lic.ulf
5. In GitHub, open this repository → Settings → Secrets and variables → Actions.
6. Add these repository secrets:
   - UNITY_LICENSE — the complete contents of Unity_lic.ulf.
   - UNITY_EMAIL — the email used by Unity Hub.
   - UNITY_PASSWORD — the Unity account password.

GameCI uses the .ulf plus the email/password to activate the editor in CI. Do not use the old .alf manual-activation workflow; GameCI has deprecated that process.

## Unity Pro / Plus

1. Return the local Unity Pro/Plus seat in Unity Hub before using CI, so the same seat is not consumed twice.
2. Add these repository secrets:
   - UNITY_SERIAL — the Unity subscription serial.
   - UNITY_EMAIL — the Unity account email.
   - UNITY_PASSWORD — the Unity account password.

Do not use the Personal-license steps if your account has a Pro/Plus licence.

## Run the validation

After adding the secrets, open the repository Actions tab and manually run:

- **Namma Yatra Unity Play Mode validation**
- **Namma Yatra WebGL build validation**

Both workflows are also configured to run on pushes to the Phase 2/3 branch.

The Play Mode test checks the Copernicus terrain, full-route road collider coverage at regular intervals, terrain clearance, variable width profile, shoulder collider, three-wheel vehicle contact, OSM roadside features, water reflections, mist, light shafts and camera SSAO/motion blur.

The WebGL workflow builds the player with Unity 6000.6.12f1 and uploads the build artifact if successful. The WebGL build processor applies the Built-in pipeline player settings automatically before building.

## Security

Never commit licence files, passwords or serials to the repository and do not paste them into ChatGPT. Store them only as GitHub Actions repository secrets.

## Current state

The static asset and C# syntax validation passed on the current Phase 2/3 branch. Unity Play Mode and WebGL workflows were attempted, but GameCI reported that no Unity activation method/secrets were configured. This is an external account/licensing prerequisite, not a source-code test failure.
