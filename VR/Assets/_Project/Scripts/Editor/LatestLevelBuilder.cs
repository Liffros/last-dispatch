using System;
using System.Collections.Generic;
using System.Linq;
using FirefighterVR.Environment;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FirefighterVR.EditorTools
{
    public sealed partial class LatestLevelBuilder
    {
        private const string Root = "Assets/_Project/Callout/FinalLayout/";
        private const string Art = "Assets/_Project/Callout/Art/";
        private const string Library = Root + "FinalMeshes.asset";
        private static readonly string[] Sources = { "01_A_wood", "02_B_spill", "03_E_live", "04_panel_isolated" };
        private readonly Dictionary<(int Zone, Material Material), List<CombineInstance>> scenery =
            new Dictionary<(int, Material), List<CombineInstance>>();
        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private readonly List<Mesh> temporary = new List<Mesh>();
        private Object meshLibrary;
        private Transform root, colliders;
        private Mesh cube;
        private TMP_FontAsset font;
        private Material plaster, enamel, ceiling, parquet, terrazzo, tile, concrete, oak, darkWood, metal, rubber,
            fabric, cardboard, green, mint, brass, glass, warmFixture, coolFixture, liquid;
        private int meshCount, colliderCount;

        [MenuItem("Last Dispatch/Собрать финальную планировку")]
        public static void BuildAndBake()
        {
            new LatestLevelBuilder().Build();
            var scene = EditorSceneManager.GetActiveScene();
            if (!Lightmapping.Bake()) throw new InvalidOperationException("Final apartment lightmap bake did not complete.");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[FINAL] Baked " + LightmapSettings.lightmaps.Length + " lightmaps");
        }

        private void Build()
        {
            var scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath);
            var bootstrap = new SerializedObject(Object.FindAnyObjectByType<SceneAutoInitializer>());
            font = (TMP_FontAsset)bootstrap.FindProperty("uiFont").objectReferenceValue;
            var previous = (Component)bootstrap.FindProperty("latestLayout").objectReferenceValue;
            if (previous == null) previous = Object.FindAnyObjectByType<ApartmentPresentation>();
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            root = Group("Квартира 04 · all_vr_assets");
            var layout = root.gameObject.AddComponent<LatestLayout>();
            colliders = Group("Коллизии планировки", root);
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            PrepareLibrary();
            LoadPalette();
            var layoutAssets = Sources.Select(source => Load<TextAsset>("Levels/" + source + ".json")).ToArray();
            var data = layoutAssets.Select(asset => JsonUtility.FromJson<LayoutData>(asset.text)).ToArray();
            ValidateVariants(data);
            GameObject openBedroom, spill;
            Vector3 television;
            ImportApartment(data[0], out openBedroom, out television);
            spill = ImportSpill(data[1]);
            GameObject closedBedroom = ClosedBedroom();
            Decorate(data[0]);
            CreateStairCollisions();
            FlushScenery();
            ConfigureLighting();

            var bindings = new SerializedObject(layout);
            Array(bindings, "scenarioLayouts", layoutAssets);
            Array(bindings, "extinguishers", Enumerable.Range(0, 3).Select(BuildExtinguisher).ToArray());
            Bind(bindings, "firefighter", BuildActor(true));
            Bind(bindings, "resident", BuildActor(false));
            Bind(bindings, "spill", spill);
            Bind(bindings, "openBedroom", openBedroom);
            Bind(bindings, "closedBedroom", closedBedroom);
            bindings.FindProperty("decoyPosition").vector3Value = television;
            bindings.ApplyModifiedPropertiesWithoutUndo();
            Bind(bootstrap, "latestLayout", layout);
            Bind(bootstrap.FindProperty("callout"), "catalog", Load<TextAsset>("MissionCatalog.json"));
            BindGloves(bootstrap);
            bootstrap.ApplyModifiedPropertiesWithoutUndo();
            foreach (Mesh mesh in temporary) Object.DestroyImmediate(mesh);
            PlayerSettings.bundleVersion = "3.0.0";
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[FINAL] Built authored apartment with " + meshCount + " batched meshes and " + colliderCount + " colliders");
        }

        private static void Bind(SerializedObject obj, string name, Object asset) =>
            obj.FindProperty(name).objectReferenceValue = asset;

        private static void Bind(SerializedProperty obj, string name, Object asset) =>
            obj.FindPropertyRelative(name).objectReferenceValue = asset;

        private static void Array(SerializedObject obj, string name, Object[] assets)
        {
            var property = obj.FindProperty(name);
            property.arraySize = assets.Length;
            for (int i = 0; i < assets.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            if (asset == null) throw new InvalidOperationException("Missing content: " + Root + path);
            return asset;
        }

        private static void ValidateVariants(LayoutData[] layouts)
        {
            for (int i = 0; i < layouts.Length; i++)
            {
                var data = layouts[i];
                var imported = Load<GameObject>("Levels/" + Sources[i] + ".glb");
                var parts = imported.GetComponentsInChildren<MeshFilter>();
                if (data.scenario.id != Sources[i] || data.route.Length < 2 ||
                    FindLevelRoot(imported) == null || !parts.Any(p => p.name == "Active_fire") ||
                    !parts.Any(p => p.name == "Electrical_panel"))
                    throw new InvalidOperationException("Missing authored objects or route: " + Sources[i]);
            }
        }

        private static Transform FindLevelRoot(GameObject asset) => asset.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(node => node.GetComponent<MeshFilter>() != null && node.Find("Player_spawn_marker") != null);

        private void PrepareLibrary()
        {
            meshLibrary = AssetDatabase.LoadMainAssetAtPath(Library);
            if (meshLibrary == null)
            {
                meshLibrary = new Mesh { name = "Final mesh library" };
                AssetDatabase.CreateAsset(meshLibrary, Library);
            }
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(Library).OfType<Mesh>())
                meshes[mesh.name] = mesh;
        }

        private void LoadPalette()
        {
            Material Paint(string name)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/" + name + ".mat");
                if (mat == null) throw new InvalidOperationException("Missing style material " + name);
                return mat;
            }
            plaster = Paint("Ivory plaster");
            enamel = Paint("Blue-green enamel");
            ceiling = Paint("Ceiling plaster");
            oak = Paint("Warm wood joinery");
            darkWood = Paint("Dark varnished trim");
            parquet = Paint("Room parquet");
            terrazzo = Paint("Corridor terrazzo");
            tile = Paint("Landing ceramic tiles");
            concrete = Paint("Utility concrete");
            metal = Paint("Painted steel");
            rubber = Paint("Dark rubber");
            fabric = Paint("Grey upholstery");
            cardboard = Paint("Cardboard");
            green = Paint("Emergency green");
            mint = Paint("Assembly markings");
            brass = Paint("Burnished brass");
            glass = Paint("Frosted panes");
            warmFixture = Paint("Warm diffuser");
            coolFixture = Paint("Cool diffuser");
            liquid = Paint("Liquid");
        }

        private void ImportApartment(LayoutData data, out GameObject openBedroom, out Vector3 television)
        {
            var source = Object.Instantiate(Load<GameObject>("Levels/" + Sources[0] + ".glb"));
            var objects = data.objects.ToDictionary(o => o.id);
            var sourceRoot = FindLevelRoot(source);
            Bounds spawn = sourceRoot.Find("Player_spawn_marker").GetComponent<MeshRenderer>().bounds;
            if (Vector2.Distance(new Vector2(spawn.center.x, spawn.center.z),
                new Vector2(-data.points.spawn[0], -data.points.spawn[1])) > .035f)
                throw new InvalidOperationException("GLB and scenario coordinates disagree: " + spawn.center);

            openBedroom = null;
            television = Vector3.zero;
            try
            {
                ImportPart(sourceRoot.GetComponent<MeshFilter>(), "floor", "floor");
                foreach (Transform node in sourceRoot)
                {
                    string name = node.name;
                    objects.TryGetValue(name, out var entry);
                    string kind = entry?.kind ?? string.Empty;
                    if (kind == "npc" || kind == "hazard" || name == "Equipment_ext" ||
                        name.StartsWith("Equipment_agent_placeholder", StringComparison.Ordinal) ||
                        name == "Player_spawn_marker" || name == "Safe_zone_marker" ||
                        name.StartsWith("Escort_route", StringComparison.Ordinal)) continue;
                    if (name == "Room_B_open_door")
                    {
                        openBedroom = Group("Открытая дверь B", root).gameObject;
                        var part = node.GetComponent<MeshFilter>();
                        ExportSolo(part, oak, openBedroom.transform, "Door B open", true);
                        Bounds slab = part.GetComponent<MeshRenderer>().bounds;
                        Collider(openBedroom.transform, "Створка", slab.center, slab.size);
                        LeafHardware(slab.center, true, openBedroom.transform);
                        continue;
                    }

                    foreach (var part in node.GetComponentsInChildren<MeshFilter>())
                        ImportPart(part, kind, entry?.asset);
                    var bounds = BoundsOf(node);
                    switch (name)
                    {
                        case "Television":
                            television = bounds.center + Vector3.forward * .075f;
                            break;
                        case "Living_sofa":
                        case "Wooden_table":
                        case "Living_chair":
                        case "Bed":
                        case "Wardrobe":
                        case "Bedroom_shelf":
                        case "Refrigerator":
                        case "Utility_rack":
                        case "Boxes":
                        case "Barrel":
                        case "TV_cabinet":
                            Collider(colliders, name, bounds.center, bounds.size);
                            break;
                    }
                }
            }
            finally { Object.DestroyImmediate(source); }

            if (openBedroom == null) throw new InvalidOperationException("Missing bedroom door in final layout.");
        }

        private void ImportPart(MeshFilter part, string kind, string asset)
        {
            Bounds dim = part.GetComponent<MeshRenderer>().bounds;
            string name = part.name;
            if (kind == "wall")
            {
                Wall(dim, name);
                return;
            }
            if (kind == "floor" || name.StartsWith("Floor_") || name.StartsWith("Landing_floor_"))
            {
                Collider(colliders, name, dim.center, dim.size);
                Floor(dim);
                return;
            }
            if (kind == "ceiling" || name.StartsWith("Ceiling_"))
            {
                SurfaceBox(dim.center, dim.size, ceiling);
                return;
            }
            if (name.StartsWith("Down_step_") || name.StartsWith("Up_step_"))
            {
                AddPart(part, tile);
                return;
            }
            if (name.StartsWith("Step_edge_"))
            {
                AddPart(part, metal);
                return;
            }
            if (name.Contains("_handrail_") || name.Contains("_post_") || name.Contains("_rail_") || name == "Central_guard")
            {
                AddPart(part, metal);
                return;
            }
            if (name.StartsWith("Window_") || name.EndsWith("_open_door"))
            {
                AddPart(part, name.StartsWith("Window_glass") ? glass : oak);
                Collider(colliders, name, dim.center, dim.size);
                if (name.EndsWith("_open_door")) LeafHardware(dim.center, true);
                return;
            }
            if (name == "Equipment_bench" || name.StartsWith("Bench_leg"))
            {
                AddPart(part, name == "Equipment_bench" ? darkWood : metal);
                Collider(colliders, name, dim.center, dim.size);
                return;
            }

            Material replacement = asset switch
            {
                "sofa" when !name.Contains("foot") => fabric,
                "table" => oak,
                "chair" => oak,
                "cabinet" => oak,
                "shelf" => oak,
                "boxes" when !name.Contains("tape") => cardboard,
                "rack" when !name.Contains("board") => metal,
                _ => name == "TV_cabinet" ? darkWood : null
            };
            AddPart(part, replacement);
        }

        private void Wall(Bounds bounds, string name)
        {
            const float line = 1.13f;
            Collider(colliders, name, bounds.center, bounds.size);
            float low = bounds.min.y;
            float high = bounds.max.y;
            if (low < line)
            {
                float up = Mathf.Min(high, line);
                var size = new Vector3(bounds.size.x, up - low, bounds.size.z);
                SurfaceBox(new Vector3(bounds.center.x, (low + up) * .5f, bounds.center.z), size, enamel);
            }
            if (high > line)
            {
                float down = Mathf.Max(low, line);
                var size = new Vector3(bounds.size.x, high - down, bounds.size.z);
                SurfaceBox(new Vector3(bounds.center.x, (down + high) * .5f, bounds.center.z), size, plaster);
            }
            if (Mathf.Abs(low) < .04f)
            {
                bool alongZ = bounds.size.z > bounds.size.x;
                Vector3 trim = new Vector3(bounds.size.x + (alongZ ? .026f : 0f), .072f,
                    bounds.size.z + (alongZ ? 0f : .026f));
                SurfaceBox(new Vector3(bounds.center.x, .038f, bounds.center.z), trim, darkWood);
            }
        }

        private void Floor(Bounds bounds)
        {
            if (bounds.center.z > 0)
            {
                SurfaceBox(bounds.center, bounds.size, tile);
                return;
            }

            float corridorEdge = -2.40f;
            if (bounds.max.z > corridorEdge)
            {
                float min = Mathf.Max(bounds.min.z, corridorEdge);
                SurfaceBox(new Vector3(bounds.center.x, bounds.center.y, (bounds.max.z + min) * .5f),
                    new Vector3(bounds.size.x, bounds.size.y, bounds.max.z - min), terrazzo);
            }
            if (bounds.min.z < corridorEdge)
            {
                float max = Mathf.Min(bounds.max.z, corridorEdge);
                SurfaceBox(new Vector3(bounds.center.x, bounds.center.y, (bounds.min.z + max) * .5f),
                    new Vector3(bounds.size.x, bounds.size.y, max - bounds.min.z), bounds.center.x < -9f ? concrete : parquet);
            }
        }

        private GameObject ImportSpill(LayoutData data)
        {
            var source = Object.Instantiate(Load<GameObject>("Levels/" + data.scenario.id + ".glb"));
            try
            {
                var part = source.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Combustible_spill");
                var puddle = Group("Разлив · " + data.scenario.id, root);
                ExportSolo(part, liquid, puddle, "Combustible spill", false);
                puddle.gameObject.SetActive(false);
                return puddle.gameObject;
            }
            finally { Object.DestroyImmediate(source); }
        }

        private void AddPart(MeshFilter part, Material replacement)
        {
            var renderer = part.GetComponent<MeshRenderer>();
            var source = part.sharedMesh;
            Mesh projected = replacement == null ? source : Project(source, part.transform.localToWorldMatrix);
            for (int i = 0; i < source.subMeshCount; i++)
                Queue(projected, part.transform.localToWorldMatrix, i, replacement ?? renderer.sharedMaterials[i], renderer.bounds.center);
        }

        private void SurfaceBox(Vector3 center, Vector3 size, Material material, Quaternion orientation = default)
        {
            if (orientation == default) orientation = Quaternion.identity;
            var matrix = Matrix4x4.TRS(center, orientation, size);
            Queue(Project(cube, matrix), matrix, 0, material, center);
        }

        private void Queue(Mesh mesh, Matrix4x4 pose, int section, Material material, Vector3 center)
        {
            int zone = center.z > 3.8f ? 0 : center.z >= 0f ? 1
                : center.z >= -2.4f ? (center.x > -6 ? 2 : 3) : center.x > -5 ? 4 : center.x > -9 ? 5 : 6;
            var key = (zone, material);
            if (!scenery.TryGetValue(key, out var group)) scenery[key] = group = new List<CombineInstance>();
            group.Add(new CombineInstance { mesh = mesh, transform = pose, subMeshIndex = section });
        }

        private void FlushScenery()
        {
            var visuals = Group("Геометрия и материалы", root);
            foreach (var group in scenery)
            {
                string name = "Зона " + group.Key.Zone + " · " + group.Key.Material.name;
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(group.Value.ToArray(), true, true);
                Attach(visuals, mesh, group.Key.Material, true);
            }
        }

        private Mesh Project(Mesh source, Matrix4x4 world)
        {
            var mesh = Object.Instantiate(source);
            var vertex = mesh.vertices;
            var normal = mesh.normals;
            var uv = new Vector2[vertex.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                Vector3 p = world.MultiplyPoint3x4(vertex[i]);
                Vector3 n = world.MultiplyVector(normal[i]);
                n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                uv[i] = n.y >= n.x && n.y >= n.z ? new Vector2(p.x, p.z)
                    : n.x >= n.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            temporary.Add(mesh);
            return mesh;
        }

        private void ExportSolo(MeshFilter part, Material material, Transform parent, string name, bool baked)
        {
            var m = part.transform.localToWorldMatrix;
            var projected = Project(part.sharedMesh, m);
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(Enumerable.Range(0, projected.subMeshCount).Select(i => new CombineInstance
                { mesh = projected, subMeshIndex = i, transform = parent.worldToLocalMatrix * m }).ToArray(), true, true);
            Attach(parent, mesh, material, baked);
        }

        private Transform Attach(Transform parent, Mesh mesh, Material material, bool bake)
        {
            if (bake) Unwrapping.GenerateSecondaryUVSet(mesh);
            string name = mesh.name;
            if (meshes.TryGetValue(name, out Mesh saved))
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, meshLibrary);
                saved = mesh;
                meshes[name] = saved;
            }
            var child = Group(name, parent);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = saved;
            var renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (bake)
            {
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic);
                renderer.receiveGI = ReceiveGI.Lightmaps;
            }
            meshCount++;
            return child;
        }

        private void Collider(Transform parent, string label, Vector3 point, Vector3 size, Quaternion rotation = default)
        {
            var body = Group(label, parent);
            body.SetPositionAndRotation(point, rotation == default ? Quaternion.identity : rotation);
            body.gameObject.AddComponent<BoxCollider>().size = Vector3.Max(size, Vector3.one * .008f);
            colliderCount++;
        }

        private static Bounds BoundsOf(Transform obj)
        {
            var parts = obj.GetComponentsInChildren<MeshRenderer>();
            Bounds result = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) result.Encapsulate(parts[i].bounds);
            return result;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var result = new GameObject(name).transform;
            if (parent != null) result.SetParent(parent, false);
            return result;
        }
    }
}

