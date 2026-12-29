using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace NammaYatra.Environment
{
    /// <summary>
    /// Builds only source-tagged OSM roadside features. Default dimensions are explicitly
    /// visual placeholders where OSM does not publish a measured height/width.
    /// </summary>
    public sealed class OsmRoadsideFeatureRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Root { public Feature[] features; }
        [Serializable] private sealed class Feature
        {
            public string osmId, kind, name, reference, highway, surface, shoulder, bridge;
            public string barrier, waterway, manMade, trafficSign, height, natural, landuse;
            public float widthM, shoulderWidthM;
            public Point[] geometry, vegetationPoints;
        }
        [Serializable] private sealed class Point { public double[] coordinates; public double lon, lat; }

        private const double OriginLon=75.067682d, OriginLat=13.490491d;
        private Material steel, concrete, asphalt, drain, signMaterial;
        private Transform root;
        private Feature[] sourceFeatures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - OSM roadside reconstruction")
            .AddComponent<OsmRoadsideFeatureRuntime>();

        private IEnumerator Start()
        {
            TextAsset asset=Resources.Load<TextAsset>("RouteData/route_osm_features");
            if (!asset) { Debug.LogWarning("[Namma Yatra OSM] Roadside extract not generated yet."); Destroy(gameObject); yield break; }
            Root data;
            try { data=JsonUtility.FromJson<Root>(asset.text); }
            catch(Exception e) { Debug.LogError("[Namma Yatra OSM] Invalid feature extract: "+e.Message); Destroy(gameObject); yield break; }
            if(data==null || data.features==null) { Debug.LogWarning("[Namma Yatra OSM] No source features in extract."); Destroy(gameObject); yield break; }
            sourceFeatures=data.features;

            // Wait briefly for the terrain loader; geometry remains tied to georeferenced OSM points.
            float wait=5f;
            while(!Terrain.activeTerrain && wait>0f) { wait-=Time.unscaledDeltaTime; yield return null; }
            if(!Terrain.activeTerrain)
            {
                Debug.LogError("[Namma Yatra OSM] Terrain did not load; skipping roadside placement rather than inventing elevations.");
                Destroy(gameObject);yield break;
            }
            root=new GameObject("OSM source-tagged roadside features").transform;
            root.SetParent(transform,false);
            steel=MakeMaterial(new Color(.34f,.38f,.40f),.72f);
            concrete=MakeMaterial(new Color(.43f,.43f,.40f),.28f);
            asphalt=MakeMaterial(new Color(.12f,.13f,.12f),.2f);
            drain=MakeMaterial(new Color(.035f,.05f,.045f),.05f);
            signMaterial=MakeMaterial(new Color(.88f,.84f,.68f),.15f);

            int built=0;
            foreach(Feature feature in data.features)
            {
                if(feature.geometry==null || feature.geometry.Length==0) continue;
                switch(feature.kind)
                {
                    case "guardrail": BuildGuardrail(feature); built++; break;
                    case "retaining_wall": BuildWall(feature); built++; break;
                    case "drainage": BuildDrain(feature); built++; break;
                    case "bridge": BuildBridge(feature); built++; break;
                    case "sign": BuildSign(feature); built++; break;
                    case "landmark": BuildLandmark(feature); built++; break;
                    case "forest": BuildForest(feature); built++; break;
                    case "water": BuildWater(feature); built++; break;
                }
            }
            // The terrain and OSM extract can become ready before the route mesh is built.
            // Defer biome dressing until the actual georeferenced route mesh exists; otherwise
            // the first scene-start ordering race silently skips the entire forest corridor.
            float routeWait = 45f;
            GameObject routeObject = null;
            MeshFilter routeMesh = null;
            while (routeWait > 0f)
            {
                routeObject = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
                routeMesh = routeObject ? routeObject.GetComponent<MeshFilter>() : null;
                if (routeMesh && routeMesh.sharedMesh && routeMesh.sharedMesh.vertexCount >= 9000)
                    break;
                routeWait -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (routeMesh && routeMesh.sharedMesh && routeMesh.sharedMesh.vertexCount >= 9000)
            {
                BuildRouteForestDressing();
                BuildRouteRockOutcrops();
            }
            else
            {
                Debug.LogError("[Namma Yatra Biome] Route mesh was not ready within 45 seconds; forest and rock dressing were not generated.");
            }

            Debug.Log($"[Namma Yatra OSM] Built {built} source-tagged roadside features plus deterministic route-corridor forest dressing. Untagged dimensions use visual placeholders.");
        }

        private void BuildGuardrail(Feature f)
        {
            Vector3[] p=Positions(f);
            if(f.osmId.StartsWith("photo/",StringComparison.Ordinal))
                p=BuildPhotoEvidenceSegment(p,2.8f,false);
            if(p.Length<2) return;
            // OSM identifies exact mapped sections; photo-evidence sections are short visual approximations,
            // replaced by source height/width tags if those are published.
            float height=Parse(f.height,.78f);
            for(int i=0;i<p.Length-1;i++)
            {
                AddBeam("OSM guardrail upper rail "+f.osmId,p[i]+Vector3.up*height,p[i+1]+Vector3.up*height,.055f,steel);
                AddBeam("OSM guardrail lower rail "+f.osmId,p[i]+Vector3.up*(height*.48f),p[i+1]+Vector3.up*(height*.48f),.045f,steel);
                int posts=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(p[i],p[i+1])/3f));
                for(int j=0;j<posts;j++)
                {
                    Vector3 at=Vector3.Lerp(p[i],p[i+1],j/(float)posts);
                    AddBeam("OSM guardrail post "+f.osmId,at,at+Vector3.up*height,.07f,steel);
                }
            }
        }

        private void BuildWall(Feature f)
        {
            Vector3[] p=Positions(f);
            if(f.osmId.StartsWith("photo/",StringComparison.Ordinal))
                p=BuildPhotoEvidenceSegment(p,3.6f,true);
            if(p.Length<2) return;
            float height=Parse(f.height,.85f);
            for(int i=0;i<p.Length-1;i++)
                AddBeam("OSM retaining wall "+f.osmId,p[i],p[i+1]+Vector3.up*height,.28f,concrete,height);
        }

        private Vector3[] BuildPhotoEvidenceSegment(Vector3[] source,float offset,bool chooseUphillSide)
        {
            if(source==null||source.Length==0)return new Vector3[0];
            Vector3 forward=FindNearestRoadDirection(source[0]);
            Vector3 side=Vector3.Cross(Vector3.up,forward).normalized;
            if(chooseUphillSide && Terrain.activeTerrain)
            {
                float rightHeight=Terrain.activeTerrain.SampleHeight(source[0]+side*4f)+Terrain.activeTerrain.transform.position.y;
                float leftHeight=Terrain.activeTerrain.SampleHeight(source[0]-side*4f)+Terrain.activeTerrain.transform.position.y;
                if(leftHeight>rightHeight)side=-side;
            }
            Vector3 centre=source[0]+side*offset;
            Vector3[] segment={centre-forward*4f,centre+forward*4f};
            if(Terrain.activeTerrain)
                for(int i=0;i<segment.Length;i++)
                    segment[i].y=Terrain.activeTerrain.SampleHeight(segment[i])+Terrain.activeTerrain.transform.position.y+.025f;
            return segment;
        }

        private void BuildDrain(Feature f)
        {
            Vector3[] p=Positions(f);
            if(f.osmId.StartsWith("photo/",StringComparison.Ordinal))
                p=BuildPhotoEvidenceSegment(p,3.0f,true);
            if(p.Length<2)return;
            float width=f.widthM>0?Mathf.Clamp(f.widthM,.2f,3f):.45f;
            for(int i=0;i<p.Length-1;i++)
            {
                Vector3 forward=(p[i+1]-p[i]).normalized;
                Vector3 side=Vector3.Cross(Vector3.up,forward).normalized;
                // Concrete U-channel: recessed base and two low side lips.
                AddBeam("OSM/inferred drainage channel base "+f.osmId,
                    p[i]-Vector3.up*.045f,p[i+1]-Vector3.up*.045f,width,drain,.09f);
                float offset=width*.5f-.03f;
                AddBeam("OSM/inferred drainage channel left lip "+f.osmId,
                    p[i]-side*offset+Vector3.up*.02f,p[i+1]-side*offset+Vector3.up*.02f,.06f,concrete,.18f);
                AddBeam("OSM/inferred drainage channel right lip "+f.osmId,
                    p[i]+side*offset+Vector3.up*.02f,p[i+1]+side*offset+Vector3.up*.02f,.06f,concrete,.18f);
            }
        }

        private void BuildBridge(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length<2) return;
            float width=f.widthM>0?Mathf.Clamp(f.widthM,2.5f,12f):4.2f;
            for(int i=0;i<p.Length-1;i++)
            {
                Vector3 a=p[i]+Vector3.up*.72f,b=p[i+1]+Vector3.up*.72f;
                AddBeam("OSM mapped bridge deck "+f.osmId,a,b,width,asphalt,.24f);
            }
        }

        private void BuildSign(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length==0) return;
            Vector3 roadForward=FindNearestRoadDirection(p[0]);
            Vector3 side=Vector3.Cross(Vector3.up,roadForward).normalized;
            bool sanctuaryWelcome=f.osmId.StartsWith("photo/wikimedia-",StringComparison.Ordinal);
            Vector3 at=p[0]+side*(sanctuaryWelcome?2.8f:1.4f);
            float boardWidth=sanctuaryWelcome?2.35f:.72f;
            float boardHeight=sanctuaryWelcome?1.05f:.55f;
            float postHeight=sanctuaryWelcome?2.15f:1.75f;

            if(sanctuaryWelcome)
            {
                Material border=MakeMaterial(new Color(.82f,.67f,.25f),.12f);
                AddBeam("Photo-evidenced sanctuary sign left post "+f.osmId,
                    at-side*(boardWidth*.38f),at-side*(boardWidth*.38f)+Vector3.up*postHeight,.085f,border);
                AddBeam("Photo-evidenced sanctuary sign right post "+f.osmId,
                    at+side*(boardWidth*.38f),at+side*(boardWidth*.38f)+Vector3.up*postHeight,.085f,border);
            }
            else
            {
                AddBeam("OSM traffic sign post "+f.osmId,at,at+Vector3.up*postHeight,.055f,steel);
            }

            GameObject board=GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name=(sanctuaryWelcome?"Photo-evidenced Someshwara Wildlife Sanctuary welcome sign ":"OSM traffic sign ")+f.osmId;
            board.transform.SetParent(root,false);
            board.transform.position=at+Vector3.up*(postHeight-boardHeight*.5f);
            board.transform.rotation=Quaternion.LookRotation(roadForward,Vector3.up);
            board.transform.localScale=new Vector3(boardWidth,boardHeight,sanctuaryWelcome?.09f:.055f);
            board.GetComponent<Renderer>().sharedMaterial=sanctuaryWelcome
                ?MakeMaterial(new Color(.035f,.30f,.27f),.12f):signMaterial;
            Collider collider=board.GetComponent<Collider>();if(collider)Destroy(collider);

            TextMesh text=new GameObject("Sign lettering").AddComponent<TextMesh>();
            text.transform.SetParent(root,false);
            text.transform.position=board.transform.position+roadForward*(sanctuaryWelcome?.052f:.032f);
            text.transform.rotation=board.transform.rotation;
            text.text=sanctuaryWelcome
                ?"WELCOME TO\nSOMESHWARA WILDLIFE\nSANCTUARY"
                :(string.IsNullOrEmpty(f.trafficSign)?f.highway:f.trafficSign);
            text.fontSize=sanctuaryWelcome?42:32;
            text.characterSize=sanctuaryWelcome?.035f:.028f;
            text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;
            text.color=sanctuaryWelcome?new Color(1f,.78f,.22f):Color.black;
        }

        private Vector3 FindNearestRoadDirection(Vector3 position)
        {
            float best=25f;
            Vector3 direction=Vector3.forward;
            if(sourceFeatures==null)return direction;
            foreach(Feature feature in sourceFeatures)
            {
                if(feature.kind!="road"||feature.geometry==null||feature.geometry.Length<2)continue;
                for(int i=0;i<feature.geometry.Length-1;i++)
                {
                    var pa=ProjectUtm43(feature.geometry[i].lon,feature.geometry[i].lat);
                    var pb=ProjectUtm43(feature.geometry[i+1].lon,feature.geometry[i+1].lat);
                    var origin=ProjectUtm43(OriginLon,OriginLat);
                    Vector3 a=new Vector3((float)(pa.x-origin.x),0,(float)(pa.y-origin.y));
                    Vector3 b=new Vector3((float)(pb.x-origin.x),0,(float)(pb.y-origin.y));
                    Vector3 ab=b-a;
                    float t=ab.sqrMagnitude>.001f?Mathf.Clamp01(Vector3.Dot(position-a,ab)/ab.sqrMagnitude):0f;
                    float distance=Vector3.Distance(position,a+ab*t);
                    if(distance<best && ab.sqrMagnitude>.001f)
                    {
                        best=distance;
                        direction=ab.normalized;
                    }
                }
            }
            return direction;
        }

        private void BuildLandmark(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length==0 || string.IsNullOrEmpty(f.name)) return;
            Vector3 at=Centroid(p)+Vector3.up*.15f;
            GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name="OSM landmark marker "+f.osmId; marker.transform.SetParent(root,false);
            marker.transform.position=at; marker.transform.localScale=new Vector3(.28f,.22f,.28f);
            marker.GetComponent<Renderer>().sharedMaterial=concrete;
            TextMesh label=new GameObject("OSM landmark label").AddComponent<TextMesh>();
            label.transform.SetParent(root,false); label.transform.position=at+Vector3.up*.8f;
            label.text=f.name; label.fontSize=48; label.characterSize=.055f;
            label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center;
            label.color=new Color(.08f,.10f,.08f);
        }

        private void BuildForest(Feature f)
        {
            Vector3[] trees=Positions(f.vegetationPoints);
            if(trees.Length==0) return;
            var vertices=new System.Collections.Generic.List<Vector3>(trees.Length*24);
            var bark=new System.Collections.Generic.List<int>(trees.Length*36);
            var leaves=new System.Collections.Generic.List<int>(trees.Length*24);
            foreach(Vector3 tree in trees)
            {
                AddTreeTrunk(tree,vertices,bark);
                AddTreeCanopy(tree,vertices,leaves);
            }
            var mesh=new Mesh{name="OSM forest polygon procedural tree cluster"};
            if(vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.subMeshCount=2;
            mesh.SetTriangles(bark,0);mesh.SetTriangles(leaves,1);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject("OSM mapped forest canopy "+f.osmId);
            go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            Material barkMat=MakeMaterial(new Color(.20f,.12f,.07f),.12f);
            Shader foliage=Resources.Load<Shader>("Shaders/FoliageTransmission");
            if(!foliage)foliage=Shader.Find("NammaYatra/FoliageTransmission");
            bool hasTransmission=foliage && foliage.isSupported;
            Material leafMat=hasTransmission?new Material(foliage):MakeMaterial(new Color(.12f,.27f,.10f),.18f);
            leafMat.SetColor("_Color",new Color(.22f,.42f,.14f,1));
            if(hasTransmission && leafMat.HasProperty("_TransmissionColor"))leafMat.SetColor("_TransmissionColor",new Color(.45f,.62f,.26f,1));
            if(hasTransmission && leafMat.HasProperty("_TransmissionStrength"))leafMat.SetFloat("_TransmissionStrength",.72f);
            renderer.sharedMaterials=new[]{barkMat,leafMat};
            if(trees.Length>12)BuildLightShaft(trees[trees.Length/2]);
        }

        /// <summary>
        /// Adds deterministic, batched broadleaf rainforest vegetation along the mapped route corridor.
        /// These are biome dressing assets, not claims that individual trees were surveyed or mapped.
        /// Two staggered rows preserve a clear roadside safety envelope and avoid per-tree GameObjects.
        /// </summary>
        private void BuildRouteForestDressing()
        {
            GameObject road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            MeshFilter filter = road ? road.GetComponent<MeshFilter>() : null;
            if (!filter || !filter.sharedMesh || !Terrain.activeTerrain) return;

            Vector3[] route = filter.sharedMesh.vertices;
            var vertices = new System.Collections.Generic.List<Vector3>(80000);
            var bark = new System.Collections.Generic.List<int>(140000);
            var leaves = new System.Collections.Generic.List<int>(100000);
            var random = new System.Random(73421);
            int treeCount = 0;

            // Road ribbon layout is left/centre/right for each densified route sample.
            // Sample every fifth route point to keep WebGL geometry and draw calls bounded.
            for (int i = 1; i < route.Length / 3; i += 5)
            {
                Vector3 centre = road.transform.TransformPoint(route[i * 3 + 1]);
                int next = Mathf.Min(i + 1, route.Length / 3 - 1);
                int previous = Mathf.Max(0, i - 1);
                Vector3 forward = Vector3.ProjectOnPlane(
                    road.transform.TransformPoint(route[next * 3 + 1]) -
                    road.transform.TransformPoint(route[previous * 3 + 1]), Vector3.up).normalized;
                if (forward.sqrMagnitude < .5f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;

                for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                {
                    for (int row = 0; row < 2; row++)
                    {
                        float offset = row == 0 ? 18f : 43f;
                        offset += (float)random.NextDouble() * (row == 0 ? 17f : 28f);
                        offset *= sideSign;
                        Vector3 at = centre + side * offset + forward * ((float)random.NextDouble() * 12f - 6f);
                        at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y + .02f;

                        // Keep tall crowns varied while maintaining a plausible tropical broadleaf silhouette.
                        float scale = .72f + (float)random.NextDouble() * .62f;
                        int first = vertices.Count;
                        AddTreeTrunk(at, vertices, bark);
                        AddTreeCanopy(at, vertices, leaves);
                        for (int v = first; v < vertices.Count; v++)
                            vertices[v] = at + (vertices[v] - at) * scale;
                        treeCount++;
                    }
                }
            }

            if (treeCount == 0) return;
            var mesh = new Mesh { name = "Batched Western Ghats route-corridor evergreen dressing" };
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(bark, 0);
            mesh.SetTriangles(leaves, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Procedural Western Ghats forest corridor dressing (not surveyed tree inventory)");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            Material barkMat = MakeMaterial(new Color(.19f, .115f, .065f), .12f);
            Shader foliage = Resources.Load<Shader>("Shaders/FoliageTransmission");
            if (!foliage) foliage = Shader.Find("NammaYatra/FoliageTransmission");
            Material leafMat = foliage && foliage.isSupported
                ? new Material(foliage)
                : MakeMaterial(new Color(.105f, .245f, .085f), .18f);
            if (leafMat.HasProperty("_Color")) leafMat.SetColor("_Color", new Color(.20f, .39f, .12f, 1f));
            if (leafMat.HasProperty("_TransmissionColor")) leafMat.SetColor("_TransmissionColor", new Color(.42f, .58f, .24f, 1f));
            if (leafMat.HasProperty("_TransmissionStrength")) leafMat.SetFloat("_TransmissionStrength", .58f);
            renderer.sharedMaterials = new[] { barkMat, leafMat };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            Debug.Log($"[Namma Yatra Biome] Batched {treeCount} procedural evergreen-inspired trees along the route corridor; individual tree positions are generated dressing, not mapped survey data.");
        }

        /// <summary>
        /// Batches low-poly rock outcrops at terrain transitions beside the mapped road.
        /// Rock placement is derived from DEM slope samples; it is not represented as a surveyed inventory.
        /// </summary>
        private void BuildRouteRockOutcrops()
        {
            GameObject road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            MeshFilter filter = road ? road.GetComponent<MeshFilter>() : null;
            Terrain terrain = Terrain.activeTerrain;
            if (!filter || !filter.sharedMesh || !terrain) return;

            Vector3[] route = filter.sharedMesh.vertices;
            var vertices = new System.Collections.Generic.List<Vector3>(18000);
            var triangles = new System.Collections.Generic.List<int>(36000);
            var random = new System.Random(92741);
            int rockCount = 0;
            int samples = route.Length / 3;

            // DEM is queried away from the road edge to locate actual steep terrain transitions.
            for (int i = 8; i < samples - 8; i += 12)
            {
                Vector3 centre = road.transform.TransformPoint(route[i * 3 + 1]);
                Vector3 tangent = Vector3.ProjectOnPlane(
                    road.transform.TransformPoint(route[(i + 2) * 3 + 1]) -
                    road.transform.TransformPoint(route[(i - 2) * 3 + 1]), Vector3.up).normalized;
                if (tangent.sqrMagnitude < .5f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 near = centre + side * (sign * 10f);
                    Vector3 far = centre + side * (sign * 24f);
                    float nearY = terrain.SampleHeight(near) + terrain.transform.position.y;
                    float farY = terrain.SampleHeight(far) + terrain.transform.position.y;
                    float rise = farY - nearY;
                    if (Mathf.Abs(rise) < 2.4f) continue;

                    // Put a small, irregular outcrop at the foot of the measured slope.
                    Vector3 foot = rise > 0f ? near : far;
                    foot.y = terrain.SampleHeight(foot) + terrain.transform.position.y + .05f;
                    int cluster = 1 + random.Next(3);
                    for (int rock = 0; rock < cluster; rock++)
                    {
                        Vector3 position = foot + tangent * ((float)random.NextDouble() * 5f - 2.5f) +
                            side * ((float)random.NextDouble() * 2.4f - 1.2f);
                        position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
                        float radius = .45f + (float)random.NextDouble() * 1.15f;
                        float height = radius * (.55f + (float)random.NextDouble() * .75f);
                        AddLowPolyRock(position, radius, height, random, vertices, triangles);
                        rockCount++;
                    }
                }
            }

            if (rockCount == 0) return;
            var mesh = new Mesh { name = "DEM slope-derived low-poly rock outcrops" };
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("DEM slope-derived roadside rock outcrops (procedural dressing)");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MakeMaterial(new Color(.27f,.265f,.245f), .16f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            Debug.Log($"[Namma Yatra Terrain] Generated {rockCount} batched low-poly rock outcrops at DEM-derived slope transitions.");
        }

        private static void AddLowPolyRock(Vector3 centre, float radius, float height,
            System.Random random, System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<int> triangles)
        {
            int start = vertices.Count;
            float[] jitter = new float[6];
            for (int i = 0; i < jitter.Length; i++)
                jitter[i] = .72f + (float)random.NextDouble() * .56f;
            vertices.Add(centre + new Vector3(0, height * jitter[0], 0));
            vertices.Add(centre + new Vector3(0, -height * .12f, 0));
            vertices.Add(centre + new Vector3(radius * jitter[2], 0, 0));
            vertices.Add(centre + new Vector3(-radius * jitter[3], 0, 0));
            vertices.Add(centre + new Vector3(0, 0, radius * jitter[4]));
            vertices.Add(centre + new Vector3(0, 0, -radius * jitter[5]));

            int[] faces = {
                0,2,4, 0,4,3, 0,3,5, 0,5,2,
                1,4,2, 1,3,4, 1,5,3, 1,2,5
            };
            for (int i = 0; i < faces.Length; i++) triangles.Add(start + faces[i]);
        }

        private void BuildWater(Feature f)
        {
            Vector3[] points=Positions(f);
            if(points.Length<4 || Vector3.Distance(points[0],points[points.Length-1])>2f) return;
            int n=points.Length-1;
            var vertices=new Vector3[n];
            float level=0f;
            for(int i=0;i<n;i++){vertices[i]=points[i];level+=points[i].y;}
            level/=n;
            for(int i=0;i<n;i++)vertices[i].y=level;
            var triangles=Triangulate(vertices);
            if(triangles.Length<3)return;
            var mesh=new Mesh{name="OSM mapped water polygon"};
            mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject("OSM mapped water surface "+f.osmId);
            go.transform.SetParent(root,false);
            go.layer=4; // Unity's built-in Water layer; excluded from reflection-camera culling.
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            Shader water=Resources.Load<Shader>("Shaders/PlanarWater");
            if(!water)water=Shader.Find("NammaYatra/PlanarWater");
            Material material;
            if(water && water.isSupported)
            {
                material=new Material(water);
                material.SetColor("_WaterColor",new Color(.07f,.19f,.21f,.72f));
                material.SetFloat("_ReflectionStrength",.68f);
            }
            else
            {
                Shader fallback=Shader.Find("Standard");
                if(!fallback)return;
                material=new Material(fallback);
                material.SetFloat("_Mode",3f);
                material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite",0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.renderQueue=3000;
                material.SetColor("_Color",new Color(.07f,.19f,.21f,.72f));
            }
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            go.AddComponent<NammaYatra.Rendering.PlanarReflectionSurface>();
        }

        private void BuildLightShaft(Vector3 position)
        {
            Shader shader=Resources.Load<Shader>("Shaders/LightShaftVolume");
            if(!shader)shader=Shader.Find("NammaYatra/LightShaftVolume");
            bool customShaft=shader && shader.isSupported;
            if(!customShaft)
            {
                shader=Shader.Find("Particles/Standard Unlit");
                if(!shader)shader=Shader.Find("Sprites/Default");
            }
            if(!shader)return;
            const int sides=10;
            var vertices=new Vector3[sides*2];
            var uv=new Vector2[sides*2];
            var triangles=new int[sides*6];
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2f/sides;
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                vertices[i]=new Vector3(x*2.4f,0,z*2.4f);
                vertices[sides+i]=new Vector3(x*.22f,7.5f,z*.22f);
                uv[i]=new Vector2(i/(float)sides,0);uv[sides+i]=new Vector2(i/(float)sides,1);
                int n=(i+1)%sides;
                triangles[i*6]=i;triangles[i*6+1]=n;triangles[i*6+2]=sides+i;
                triangles[i*6+3]=sides+i;triangles[i*6+4]=n;triangles[i*6+5]=sides+n;
            }
            var mesh=new Mesh{name="Low-cost forest light shaft"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject("Atmospheric forest light shaft");
            go.transform.SetParent(root,false);go.transform.position=position+Vector3.up*.2f;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            var material=new Material(shader);
            Color shaftColor=new Color(1f,.91f,.72f,.075f);
            if(customShaft && material.HasProperty("_ShaftColor"))material.SetColor("_ShaftColor",shaftColor);
            else if(material.HasProperty("_Color"))material.SetColor("_Color",shaftColor);
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        private static void AddTreeTrunk(Vector3 origin,System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<int> triangles)
        {
            const int sides=9;const float trunkHeight=4.85f;int start=vertices.Count;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2f/sides;float x=Mathf.Cos(a),z=Mathf.Sin(a);
                float lean=Mathf.Sin(a*1.7f)*.035f;
                vertices.Add(origin+new Vector3(x*.235f,0,z*.235f));
                vertices.Add(origin+new Vector3(lean+x*.125f,trunkHeight,lean+z*.125f));
            }
            for(int i=0;i<sides;i++)
            {
                int next=(i+1)%sides,b=start+i*2,t=b+1,bn=start+next*2,tn=bn+1;
                triangles.Add(b);triangles.Add(bn);triangles.Add(t);
                triangles.Add(bn);triangles.Add(tn);triangles.Add(t);
            }

            // Flared buttress roots and three upward limbs give rainforest trees a natural silhouette.
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2f/5f;
                Vector3 root=origin+new Vector3(Mathf.Cos(a)*.72f,.08f,Mathf.Sin(a)*.72f);
                Vector3 trunkBase=origin+new Vector3(Mathf.Cos(a)*.12f,.58f,Mathf.Sin(a)*.12f);
                AddBranchGeometry(trunkBase,root,.16f,.035f,vertices,triangles,6);
            }
            for(int i=0;i<3;i++)
            {
                float a=i*Mathf.PI*2f/3f+.35f;
                Vector3 from=origin+new Vector3(Mathf.Cos(a)*.07f,3.05f,Mathf.Sin(a)*.07f);
                Vector3 to=origin+new Vector3(Mathf.Cos(a)*1.65f,4.45f,Mathf.Sin(a)*1.65f);
                AddBranchGeometry(from,to,.095f,.035f,vertices,triangles,6);
            }
        }

        private static void AddBranchGeometry(Vector3 from,Vector3 to,float radiusStart,float radiusEnd,
            System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<int> triangles,int sides)
        {
            Vector3 axis=(to-from).normalized;
            Vector3 right=Vector3.Cross(axis,Vector3.up);
            if(right.sqrMagnitude<.001f)right=Vector3.right;
            right.Normalize();Vector3 forward=Vector3.Cross(right,axis).normalized;
            int start=vertices.Count;
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2f/sides;
                Vector3 radial=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
                vertices.Add(from+radial*radiusStart);
                vertices.Add(to+radial*radiusEnd);
            }
            for(int i=0;i<sides;i++)
            {
                int n=(i+1)%sides,a=start+i*2,b=a+1,c=start+n*2,d=c+1;
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(c);triangles.Add(b);triangles.Add(d);
            }
        }

        private static void AddTreeCanopy(Vector3 origin,System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<int> triangles)
        {
            // Layered broadleaf rainforest crown replaces the old triangular conifer placeholder.
            // Overlapping smooth ellipsoids are combined into the existing batched foliage mesh.
            int seed=Mathf.Abs(Mathf.RoundToInt(origin.x*17.31f+origin.z*31.77f));
            var random=new System.Random(seed);
            float height=8.4f+(float)random.NextDouble()*3.4f;
            float spread=2.45f+(float)random.NextDouble()*1.05f;
            AddCanopyEllipsoid(origin+Vector3.up*(height*.53f),new Vector3(spread*.72f,height*.25f,spread*.68f),vertices,triangles,10,7);
            AddCanopyEllipsoid(origin+Vector3.up*(height*.69f)+new Vector3(spread*.34f,0f,0f),new Vector3(spread*.66f,height*.22f,spread*.62f),vertices,triangles,10,7);
            AddCanopyEllipsoid(origin+Vector3.up*(height*.70f)+new Vector3(-spread*.31f,.12f,spread*.12f),new Vector3(spread*.68f,height*.24f,spread*.65f),vertices,triangles,10,7);
            AddCanopyEllipsoid(origin+Vector3.up*(height*.83f)+new Vector3(0f,.15f,-spread*.28f),new Vector3(spread*.55f,height*.22f,spread*.55f),vertices,triangles,10,7);
            AddCanopyEllipsoid(origin+Vector3.up*(height*.94f),new Vector3(spread*.42f,height*.17f,spread*.40f),vertices,triangles,10,7);
        }

        private static void AddCanopyEllipsoid(Vector3 centre,Vector3 radius,
            System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<int> triangles,
            int segments,int rings)
        {
            int start=vertices.Count;
            for(int ring=0;ring<=rings;ring++)
            {
                float latitude=-Mathf.PI*.5f+Mathf.PI*ring/rings;
                float y=Mathf.Sin(latitude),ringRadius=Mathf.Cos(latitude);
                for(int segment=0;segment<=segments;segment++)
                {
                    float longitude=Mathf.PI*2f*segment/segments;
                    Vector3 direction=new Vector3(Mathf.Cos(longitude)*ringRadius,y,Mathf.Sin(longitude)*ringRadius);
                    vertices.Add(centre+Vector3.Scale(direction,radius));
                }
            }
            for(int ring=0;ring<rings;ring++)
            for(int segment=0;segment<segments;segment++)
            {
                int a=start+ring*(segments+1)+segment,b=a+segments+1;
                triangles.Add(a);triangles.Add(b);triangles.Add(a+1);
                triangles.Add(a+1);triangles.Add(b);triangles.Add(b+1);
            }
        }

        private static int[] Triangulate(Vector3[] p)
        {
            var remaining=new System.Collections.Generic.List<int>();
            for(int i=0;i<p.Length;i++)remaining.Add(i);
            float area=0;
            for(int i=0;i<p.Length;i++){Vector3 a=p[i],b=p[(i+1)%p.Length];area+=a.x*b.z-b.x*a.z;}
            float orientation=Mathf.Sign(area);
            var result=new System.Collections.Generic.List<int>();
            int guard=0;
            while(remaining.Count>3 && guard++<p.Length*p.Length)
            {
                bool clipped=false;
                for(int i=0;i<remaining.Count;i++)
                {
                    int ia=remaining[(i+remaining.Count-1)%remaining.Count],ib=remaining[i],ic=remaining[(i+1)%remaining.Count];
                    Vector3 a=p[ia],b=p[ib],c=p[ic];
                    float cross=(b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
                    if(orientation*cross<=.001f)continue;
                    bool contains=false;
                    for(int k=0;k<remaining.Count;k++)
                    {
                        int test=remaining[k];if(test==ia||test==ib||test==ic)continue;
                        if(PointInTriangleXZ(p[test],a,b,c)){contains=true;break;}
                    }
                    if(contains)continue;
                    AddUpwardTriangle(result,p,ia,ib,ic);
                    remaining.RemoveAt(i);clipped=true;break;
                }
                if(!clipped)break;
            }
            if(remaining.Count==3)AddUpwardTriangle(result,p,remaining[0],remaining[1],remaining[2]);
            if(result.Count<3)
            {
                result.Clear();
                for(int i=1;i<p.Length-1;i++)AddUpwardTriangle(result,p,0,i,i+1);
            }
            return result.ToArray();
        }

        private static bool PointInTriangleXZ(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            float d1=Sign2D(p,a,b),d2=Sign2D(p,b,c),d3=Sign2D(p,c,a);
            bool neg=d1<0||d2<0||d3<0, pos=d1>0||d2>0||d3>0;
            return !(neg&&pos);
        }
        private static float Sign2D(Vector3 p1,Vector3 p2,Vector3 p3)
            =>(p1.x-p3.x)*(p2.z-p3.z)-(p2.x-p3.x)*(p1.z-p3.z);
        private static void AddUpwardTriangle(System.Collections.Generic.List<int> indices,Vector3[] p,int a,int b,int c)
        {
            if(Vector3.Cross(p[b]-p[a],p[c]-p[a]).y<0){int t=b;b=c;c=t;}
            indices.Add(a);indices.Add(b);indices.Add(c);
        }

        private Vector3[] Positions(Feature f)=>Positions(f.geometry);

        private Vector3[] Positions(Point[] source)
        {
            if(source==null)return new Vector3[0];
            var result=new Vector3[source.Length];
            for(int i=0;i<result.Length;i++)
            {
                Point q=source[i];
                double lon=q.lon,lat=q.lat;
                if(q.coordinates!=null && q.coordinates.Length>=2){lon=q.coordinates[0];lat=q.coordinates[1];}
                var projected=ProjectUtm43(lon,lat);
                var origin=ProjectUtm43(OriginLon,OriginLat);
                Vector3 world=new Vector3((float)(projected.x-origin.x),0,(float)(projected.y-origin.y));
                if(Terrain.activeTerrain)
                    world.y=Terrain.activeTerrain.SampleHeight(world)+Terrain.activeTerrain.transform.position.y+.025f;
                result[i]=world;
            }
            return result;
        }


        private static (double x,double y) ProjectUtm43(double lon,double lat)
        {
            const double a=6378137d,e=.00669438d,k=.9996d;
            double p=lat*Math.PI/180d,l=lon*Math.PI/180d,l0=75d*Math.PI/180d;
            double ep=e/(1-e),n=a/Math.Sqrt(1-e*Math.Sin(p)*Math.Sin(p));
            double t=Math.Tan(p)*Math.Tan(p),c=ep*Math.Cos(p)*Math.Cos(p),aa=Math.Cos(p)*(l-l0);
            double mm=a*((1-e/4-3*e*e/64)*p-(3*e/8+3*e*e/32)*Math.Sin(2*p)+(15*e*e/256)*Math.Sin(4*p));
            double x=500000+k*n*(aa+(1-t+c)*Math.Pow(aa,3)/6+(5-18*t+t*t+72*c-58*ep)*Math.Pow(aa,5)/120);
            double y=k*(mm+n*Math.Tan(p)*(aa*aa/2+(5-t+9*c+4*c*c)*Math.Pow(aa,4)/24+
                (61-58*t+t*t+600*c-330*ep)*Math.Pow(aa,6)/720));
            return(x,y);
        }

        private void AddBeam(string name,Vector3 a,Vector3 b,float width,Material material,float height=0f)
        {
            Vector3 delta=b-a; float length=delta.magnitude; if(length<.05f)return;
            GameObject beam=GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name=name; beam.transform.SetParent(root,false);
            beam.transform.position=(a+b)*.5f;
            beam.transform.rotation=Quaternion.LookRotation(delta.normalized,Vector3.up);
            beam.transform.localScale=new Vector3(width,height>0?height:width,length);
            beam.GetComponent<Renderer>().sharedMaterial=material;
            Collider collider=beam.GetComponent<Collider>(); if(collider) Destroy(collider);
        }

        private static Vector3 Centroid(Vector3[] p)
        { Vector3 c=Vector3.zero; foreach(Vector3 v in p)c+=v; return c/Mathf.Max(1,p.Length); }

        private static float Parse(string value,float fallback)
        { return float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float n)&&n>0?Mathf.Clamp(n,.15f,5f):fallback; }

        private static Material MakeMaterial(Color color,float smoothness)
        {
            Shader shader=Shader.Find("Standard");
            var m=new Material(shader); m.color=color; m.SetFloat("_Glossiness",smoothness); return m;
        }
    }
}
