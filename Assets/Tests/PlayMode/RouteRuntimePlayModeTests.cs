using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NammaYatra.Vehicle;

namespace NammaYatra.Tests
{
    /// <summary>
    /// Runs against the actual runtime-bootstrap scene. These tests are deliberately integration-level:
    /// they validate the generated route, terrain, roadside evidence and rendering components together.
    /// </summary>
    public sealed class RouteRuntimePlayModeTests
    {
        private static string NormalizeImportedPartName(string value)
        {
            if(string.IsNullOrEmpty(value)) return string.Empty;
            string normalized=value.ToLowerInvariant().Replace("_"," ").Replace("|"," ")
                .Replace(".001"," ").Replace(".002"," ").Replace(".003"," ");
            while(normalized.Contains("  ")) normalized=normalized.Replace("  "," ");
            return normalized.Trim();
        }

        [UnityTest]
        public IEnumerator FullRouteTerrainVehicleAndTwelveEffectsBootstrap()
        {
            // RuntimeInitializeOnLoadMethod bootstraps create the game systems after the test scene loads.
            float timeout=35f;
            GameObject route=null;
            while(timeout>0f)
            {
                route=GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
                if(route && Terrain.activeTerrain && Camera.main)break;
                timeout-=Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsNotNull(route,"Real Someshwara–Agumbe–Sringeri route did not bootstrap.");
            Assert.IsNotNull(Terrain.activeTerrain,"Copernicus terrain did not bootstrap.");
            Assert.IsNotNull(Camera.main,"Main driving camera did not bootstrap.");

            MeshFilter roadFilter=route.GetComponent<MeshFilter>();
            MeshCollider roadCollider=route.GetComponent<MeshCollider>();
            Assert.IsNotNull(roadFilter);
            Assert.IsNotNull(roadFilter.sharedMesh);
            Assert.IsNotNull(roadCollider);
            Assert.AreSame(roadFilter.sharedMesh,roadCollider.sharedMesh);
            GameObject shoulder=GameObject.Find("OSM tagged shoulder strips (measured or class-estimated)");
            Assert.IsNotNull(shoulder,"Tagged shoulder strips were not generated.");
            MeshCollider shoulderCollider=shoulder.GetComponent<MeshCollider>();
            Assert.IsNotNull(shoulderCollider,"Road shoulders need collision for safe vehicle recovery.");
            Assert.IsNotNull(shoulderCollider.sharedMesh);
            Assert.Greater(roadFilter.sharedMesh.vertexCount,9000,
                "Road should be densified to a smooth, collision-ready route mesh.");

            // Verify the four procedural asphalt texture channels are actually bound to the road,
            // not merely present as source code or unused assets.
            Material asphaltMaterial=route.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(asphaltMaterial,"Procedural asphalt material was not assigned to the real route.");
            Assert.IsTrue(asphaltMaterial.HasProperty("_MainTex") &&
                          asphaltMaterial.GetTexture("_MainTex")!=null,
                "Procedural multi-scale asphalt albedo/noise texture is not bound.");
            Assert.IsTrue(asphaltMaterial.HasProperty("_BumpMap") &&
                          asphaltMaterial.GetTexture("_BumpMap")!=null,
                "Tangent-space asphalt normal map is not bound.");
            Assert.IsTrue(asphaltMaterial.HasProperty("_MetallicGlossMap") &&
                          asphaltMaterial.GetTexture("_MetallicGlossMap")!=null,
                "Roughness-derived smoothness map is not bound.");
            Assert.IsTrue(asphaltMaterial.HasProperty("_OcclusionMap") &&
                          asphaltMaterial.GetTexture("_OcclusionMap")!=null,
                "Procedural material ambient-occlusion map is not bound.");

            // Sample the entire 36 km route at ~80 m intervals: every sample must hit the road
            // collider and remain above the Copernicus terrain cut.
            Vector3[] roadVertices=roadFilter.sharedMesh.vertices;
            float minWidth=float.MaxValue,maxWidth=0f;
            int routeSamples=0,coverageFailures=0,terrainClearanceFailures=0;
            for(int point=0;point<roadVertices.Length/3;point+=10)
            {
                Vector3 left=route.transform.TransformPoint(roadVertices[point*3]);
                Vector3 centre=route.transform.TransformPoint(roadVertices[point*3+1]);
                Vector3 right=route.transform.TransformPoint(roadVertices[point*3+2]);
                float width=Vector3.Distance(left,right);
                minWidth=Mathf.Min(minWidth,width);maxWidth=Mathf.Max(maxWidth,width);
                var ray=new Ray(centre+Vector3.up*2f,Vector3.down);
                if(!roadCollider.Raycast(ray,out RaycastHit hit,4f))coverageFailures++;
                float terrainHeight=Terrain.activeTerrain.SampleHeight(centre);
                if(centre.y-terrainHeight<.2f)terrainClearanceFailures++;
                routeSamples++;
            }
            Assert.Greater(routeSamples,400,"Route coverage test did not sample the complete route.");
            Assert.AreEqual(0,coverageFailures,"Road collider has gaps along the complete route.");
            Assert.AreEqual(0,terrainClearanceFailures,"Copernicus terrain is burying or touching the road surface.");
            Assert.Greater(maxWidth-minWidth,1.0f,"Road width profile is not varying by road section.");

            TerrainData terrainData=Terrain.activeTerrain.terrainData;
            Assert.AreEqual(1025,terrainData.heightmapResolution);
            Assert.GreaterOrEqual(terrainData.terrainLayers.Length,3,
                "Slope-aware grass/soil/rock terrain layers are missing.");

            GameObject vehicle=GameObject.Find("Indian Auto Rickshaw - physics prototype");
            Assert.IsNotNull(vehicle,"Rickshaw vehicle did not spawn.");
            Assert.IsNotNull(vehicle.GetComponent<Rigidbody>());
            Transform blenderBody=vehicle.transform.Find("Blender production rickshaw body shell");
            Assert.IsNotNull(blenderBody,"The generated Blender OBJ body must replace the prototype shell at runtime.");
            Assert.Greater(blenderBody.GetComponentsInChildren<MeshRenderer>(true).Length,0,
                "The imported Blender rickshaw model must contain visible renderable meshes.");
            // Unity's built-in OBJ importer can merge authored OBJ objects into a
            // single "default" mesh. Verify the authored component groups in the source
            // OBJ via its material families as represented on imported renderer slots.
            string[] importedMaterialNames=blenderBody.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r=>r.sharedMaterials)
                .Where(m=>m!=null)
                .Select(m=>NormalizeImportedPartName(m.name)).Distinct().ToArray();
            foreach(string requiredMaterial in new[]{"textured steering grip",
                "brushed aluminium pedal faces","deep smoked dial glass",
                "warm ivory markings","signal red needles","dark smoked safety glass",
                "rich commercial auto yellow","deep graphite black enamel"})
                Assert.IsTrue(importedMaterialNames.Any(n=>n.Contains(requiredMaterial)),
                    "Detailed Blender rickshaw is missing required imported material family: "+requiredMaterial);
            Assert.GreaterOrEqual(blenderBody.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r=>r.sharedMaterials).Count(m=>m!=null),8,
                "Detailed Blender rickshaw must retain its multi-material exterior and cockpit finish.");

            Assert.IsNotNull(Resources.Load<GameObject>("Generated/Blender/NammaYatra_Rickshaw_Body"),
                "The Blender rickshaw OBJ must be included in Unity Resources for WebGL.");
            WheelCollider[] wheels=vehicle.GetComponentsInChildren<WheelCollider>();
            Assert.AreEqual(3,wheels.Length,"The three-wheel physics rig is incomplete.");
            Transform vehicleParts=vehicle.transform;
            Assert.IsNotNull(vehicleParts.Find("Front wheel visual/Front pneumatic tyre - tread and sidewall"),
                "Front tyre casing and tread geometry are missing.");
            Assert.IsNotNull(vehicleParts.Find("Rear left wheel visual/Rear pneumatic tyre - tread and sidewall"),
                "Left rear tyre casing and tread geometry are missing.");
            Assert.IsNotNull(vehicleParts.Find("Rear right wheel visual/Rear pneumatic tyre - tread and sidewall"),
                "Right rear tyre casing and tread geometry are missing.");
            Assert.IsTrue(vehicleParts.GetComponentsInChildren<Transform>(true)
                .Any(t=>t.name=="Air-cooled single-cylinder engine block"),"Engine assembly is missing.");
            Assert.IsTrue(vehicleParts.GetComponentsInChildren<Transform>(true)
                .Any(t=>t.name=="Front steering stem"),"Front steering assembly is missing.");
            Assert.IsTrue(vehicleParts.GetComponentsInChildren<Transform>(true)
                .Any(t=>t.name=="Left rear shock absorber"),"Rear suspension assembly is missing.");

            // Wait for the separately imported georeferenced Blender temple model.
            float templeTimeout=20f;
            GameObject temple=null;
            while(templeTimeout>0f && !temple)
            {
                temple=GameObject.Find("Blender georeferenced Sringeri temple architectural study");
                templeTimeout-=Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(temple,"The Blender Sringeri temple model was not integrated at the route destination.");
            Assert.Greater(temple.GetComponentsInChildren<MeshRenderer>(true).Length,0,
                "The imported temple model has no visible mesh renderers.");

            // Allow the wheel suspension and OSM roadside feature runtime to settle.
            yield return new WaitForSecondsRealtime(8f);
            Assert.IsTrue(wheels.Count(w=>w && w.isGrounded)>=2,
                "At least two rickshaw wheels should contact the route surface after settling.");

            // Route traffic starts asynchronously after the player and road have bootstrapped.
            yield return new WaitForSecondsRealtime(2f);
            GameObject trafficRoot=GameObject.Find("Namma Yatra - Route traffic director");
            Assert.IsNotNull(trafficRoot,"Route traffic director did not bootstrap.");
            int trafficCount=trafficRoot.GetComponentsInChildren<MonoBehaviour>(true)
                .Count(c=>c && c.GetType().Name=="RouteTrafficVehicle");
            Assert.AreEqual(7,trafficCount,"Expected seven route-following traffic actors.");
            Assert.IsNotNull(trafficRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t=>t.name=="Coach body shell"),
                "The route fleet must include a detailed coach body.");
            Assert.IsNotNull(trafficRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t=>t.name=="Cargo side panel"),
                "The route fleet must include a detailed goods lorry.");
            Assert.IsNotNull(trafficRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t=>t.name=="Motorcycle engine casing"),
                "The route fleet must include a detailed motorcycle.");
            Assert.GreaterOrEqual(trafficRoot.GetComponentsInChildren<Transform>(true)
                .Count(t=>t.name.StartsWith("Passenger window")),
                6,"Coach passenger glazing detail is missing.");

            GameObject pedestriansRoot=GameObject.Find("Namma Yatra - roadside pedestrian director");
            Assert.IsNotNull(pedestriansRoot,"Roadside pedestrian director did not bootstrap.");
            int pedestrianCount=pedestriansRoot.GetComponentsInChildren<MonoBehaviour>(true)
                .Count(component=>component && component.GetType().Name=="RoutePedestrian");
            Assert.GreaterOrEqual(pedestrianCount,6,"Expected route-aware roadside pedestrians to spawn.");

            GameObject fuelRoot=GameObject.Find("Namma Yatra - route fuel services");
            Assert.IsNotNull(fuelRoot,"Route fuel station director did not bootstrap.");
            Assert.AreEqual(4,fuelRoot.transform.childCount,"Expected four route-side refuelling stops.");
            GameObject fuelHud=GameObject.Find("Fuel station interaction HUD");
            Assert.IsNotNull(fuelHud,"Fuel station interaction HUD was not created.");
            Assert.IsNotNull(fuelHud.GetComponent<GraphicRaycaster>(),
                "Fuel station HUD cannot receive pointer/touch raycasts.");
            Assert.IsNotNull(EventSystem.current,
                "Fuel station HUD requires an EventSystem for mobile and desktop interaction.");

            Assert.IsTrue(Camera.main.depthTextureMode.HasFlag(DepthTextureMode.Depth),
                "Depth texture is required for screen-space ambient occlusion.");
            Assert.IsTrue(Camera.main.GetComponents<MonoBehaviour>()
                .Any(c=>c && c.GetType().Name=="WebGlCameraEffects"),
                "Camera grade/SSAO/motion-blur component is missing.");

            Assert.IsNotNull(Resources.Load<Texture2D>("Rendering/rainforest_trail_1k"),
                "Bundled CC0 HDRI texture is missing.");
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/HDRIPanoramic"));
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/WebGLGradeMotion"));
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/PlanarWater"));
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/FoliageTransmission"));
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/LightShaftVolume"));

            Assert.IsNotNull(GameObject.Find("OSM source-tagged roadside features"),
                "OSM roadside feature runtime did not start.");
            GameObject biomeForest=GameObject.Find("Procedural Western Ghats forest corridor dressing (not surveyed tree inventory)");
            Assert.IsNotNull(biomeForest,"Batched Western Ghats route-corridor forest dressing is missing.");
            Assert.IsNotNull(biomeForest.GetComponent<MeshFilter>()?.sharedMesh,
                "Route-corridor forest dressing mesh was not generated.");
            GameObject rockOutcrops=GameObject.Find("DEM slope-derived roadside rock outcrops (procedural dressing)");
            Assert.IsNotNull(rockOutcrops,"DEM slope-derived roadside rock outcrops are missing.");
            Assert.Greater(rockOutcrops.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 100,
                "Roadside rock outcrop mesh is unexpectedly empty.");
            Transform featureRoot=GameObject.Find("OSM source-tagged roadside features").transform;
            Assert.AreEqual(21,featureRoot.GetComponentsInChildren<Transform>(true)
                .Count(t=>t.name.StartsWith("OSM landmark marker")),
                "All 21 named OSM landmarks should be represented.");
            Assert.GreaterOrEqual(GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Count(r=>r && r.gameObject.name.Contains("OSM mapped bridge deck")),2,
                "Both OSM-tagged bridges should have deck blockouts.");
            Assert.IsNotNull(GameObject.Find("Photo-evidenced Someshwara Wildlife Sanctuary welcome sign photo/wikimedia-16043204810"),
                "Photo-evidenced sanctuary welcome sign is missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Any(r=>r && r.gameObject.name.Contains("guardrail upper rail photo/wikimedia-57090")),
                "Photo-evidenced ghat guardrail section is missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Any(r=>r && r.gameObject.name.Contains("retaining wall photo/wikimedia-49719")),
                "Photo-evidenced retaining-wall section is missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Any(r=>r && r.gameObject.name.Contains("drainage channel base photo/terrain-inferred-agumbe-uphill-drain")),
                "Terrain-inferred uphill drainage channel vignette is missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Any(c=>c && c.GetType().Name=="PlanarReflectionSurface"),
                "Mapped water reflection surfaces are missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length>=1,
                "Atmospheric mist particle system is missing.");
            Assert.IsTrue(GameObject.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Any(r=>r && r.gameObject.name.Contains("Atmospheric forest light shaft")),
                "Mapped woodland light-shaft approximation is missing.");

            Assert.AreEqual(ShadowQuality.All,QualitySettings.shadows,
                "Soft shadows must remain active on every quality tier.");
            Assert.IsTrue(GameObject.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(c=>c && c.GetType().Name=="PlanarReflectionSurface")
                .Cast<NammaYatra.Rendering.PlanarReflectionSurface>().All(r=>r.enabled),
                "Planar reflections must remain enabled on every quality tier.");
            Assert.IsTrue(RenderSettings.fog,"Western Ghats atmospheric fog is disabled.");

            // Regression guard for the user-reported near-black mobile/WebGL scene; validates the active weather-controlled sun.
            Assert.GreaterOrEqual(RenderSettings.ambientIntensity,1.5f,
                "Natural daylight ambient fill must remain bright enough for readable terrain and vehicle materials.");
            Light daylight=GameObject.Find("Prototype daylight")?.GetComponent<Light>();
            Assert.IsNotNull(daylight,"The primary outdoor daylight sun is missing.");
            Assert.IsTrue(daylight.enabled,"The outdoor daylight sun must remain enabled.");
            Assert.GreaterOrEqual(daylight.intensity,1.75f,
                "Weather transitions must not dim the outdoor scene into near-black exposure.");
            Assert.IsTrue(GameObject.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Any(c=>c && c.GetType().Name=="NaturalDaylightEnforcer"),
                "Natural daylight exposure guard did not bootstrap.");

            Assert.IsTrue(NammaYatra.Platform.MobileLandscapeOrientation.IsLandscapeConfigured,
                "Mobile landscape orientation bootstrap did not run.");

            // The game must open in its menu, not silently drop the player into active driving.
            float menuTimeout = 10f;
            GameObject openingUi = null;
            while (menuTimeout > 0f && !openingUi)
            {
                openingUi = GameObject.Find("Namma Yatra Opening UI");
                menuTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(openingUi, "The cinematic opening UI did not initialize.");
            Assert.IsFalse(GameObject.Find("Driving HUD").GetComponent<Canvas>().enabled,
                "Driving HUD must remain hidden until Start Driving is selected.");
            RickshawInput playerInput = vehicle.GetComponent<RickshawInput>();
            Assert.IsNotNull(playerInput);
            Assert.IsTrue(playerInput.IsInputLocked,
                "Vehicle input must be locked while the opening menu is active.");
            Button[] menuButtons = openingUi.GetComponentsInChildren<Button>(true);
            Assert.GreaterOrEqual(menuButtons.Length, 12,
                "Main menu, route, garage and settings actions are incomplete.");
            Assert.IsTrue(openingUi.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("NAMMA YATRA")),
                "Game branding is missing from the opening screen.");
            GameObject referenceHud=GameObject.Find("Namma Yatra Reference Driving Interface");
            Assert.IsNotNull(referenceHud,"Reference driving HUD was not created.");
            Assert.IsNotNull(referenceHud.GetComponent<GraphicRaycaster>(),
                "Reference driving HUD cannot receive mobile touch input.");
            Assert.AreEqual(1,referenceHud.GetComponentsInChildren<NammaYatra.UI.SteeringWheelTouchControl>(true).Length,
                "Continuous drag steering wheel is missing.");
            Assert.AreEqual(5,referenceHud.GetComponentsInChildren<DriveTouchButton>(true).Length,
                "Accelerator, brake, handbrake, reverse and horn touch controls must all be present.");
            DriveTouchButton[] touchButtons=referenceHud.GetComponentsInChildren<DriveTouchButton>(true);
            // Reuse the playerInput reference declared above; duplicate local declarations break Unity compilation.
            Assert.IsTrue(touchButtons.All(button=>button.IsConfigured),"Touch buttons must connect to live input.");
            Assert.IsTrue(touchButtons.Any(button=>button.Control==RickshawInput.TouchControl.Accelerate));
            Assert.IsTrue(touchButtons.Any(button=>button.Control==RickshawInput.TouchControl.Brake));
            Assert.IsTrue(touchButtons.Any(button=>button.Control==RickshawInput.TouchControl.Handbrake));
            Assert.IsTrue(touchButtons.Any(button=>button.Control==RickshawInput.TouchControl.Reverse));
            Assert.IsTrue(touchButtons.Any(button=>button.Control==RickshawInput.TouchControl.Horn));
            Assert.IsTrue(referenceHud.GetComponentInChildren<NammaYatra.UI.SteeringWheelTouchControl>(true).IsConfigured);
            playerInput.SetInputLocked(false);
            playerInput.SetAnalogSteering(.72f);
            yield return null;
            Assert.AreEqual(.72f,vehicle.GetComponent<RickshawVehicleController>().CurrentSteeringInput,.02f);
            playerInput.SetAnalogSteering(0f);
            playerInput.SetTouch(RickshawInput.TouchControl.Accelerate,true);
            yield return null;
            Assert.Greater(vehicle.GetComponent<RickshawVehicleController>().CurrentThrottleInput,.9f);
            playerInput.SetTouch(RickshawInput.TouchControl.Accelerate,false);
            playerInput.SetTouch(RickshawInput.TouchControl.Brake,true);
            playerInput.SetTouch(RickshawInput.TouchControl.Handbrake,true);
            yield return null;
            Assert.IsTrue(vehicle.GetComponent<RickshawVehicleController>().IsServiceBraking);
            Assert.IsTrue(vehicle.GetComponent<RickshawVehicleController>().IsHandbraking);
            playerInput.ClearTouch();
            playerInput.SetInputLocked(true);
            Assert.IsTrue(openingUi.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("SWITCHING TO LANDSCAPE")),
                "Landscape orientation gate is missing.");
            var drivingCamera=Camera.main.GetComponent<NammaYatra.CameraSystem.VehicleCameraRig>();
            Assert.IsNotNull(drivingCamera,"Driving camera rig is missing.");
            Assert.IsTrue(drivingCamera.IsConfigured,"Driving camera target is not configured.");
            Assert.AreEqual("CHASE",drivingCamera.CurrentViewName);
            drivingCamera.ToggleMode();
            Assert.AreEqual("COCKPIT",drivingCamera.CurrentViewName,"Camera button must switch to cockpit view.");
            drivingCamera.ToggleMode();
            Assert.AreEqual("REAR",drivingCamera.CurrentViewName,"Camera button must switch to rear visibility view.");
            drivingCamera.ToggleMode();
            Assert.AreEqual("CHASE",drivingCamera.CurrentViewName,"Camera button must cycle back to chase view.");
            Debug.Log("[Namma Yatra PlayMode] Steering, accelerator, service brake, handbrake and three camera modes passed integration checks.");


            Debug.Log("[Namma Yatra PlayMode] Route, terrain, three-wheel vehicle, roadside evidence and rendering stack passed smoke checks.");
        }
    }
}