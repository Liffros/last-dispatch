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
    public sealed partial class ApartmentArtBuilder
    {
        private const string Art = "Assets/_Project/Callout/Art/";
        private const string MeshPath = Art + "ApartmentGeometry.asset";
        private const string LightingPath = Art + "Apartment.lighting";
        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private Transform root;
        private TMP_FontAsset font;
        private Mesh unitCube;
        private UnityEngine.Object meshContainer;
        private int meshIndex;
        private Material plaster, dado, trim, upperMetal, oak, parquet, terrazzo, tile, concrete, darkMetal, mint, ivory, canvas;

        public static void Build() => new ApartmentArtBuilder().BuildScene();

        public static void BuildAndBake()
        {
            Build();
            Bake();
        }

        public static void Bake()
        {
            var scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath);
            if (!Lightmapping.Bake())
                throw new InvalidOperationException("Apartment lightmap bake did not complete.");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ART] Lightmaps on disk: " + LightmapSettings.lightmaps.Length + " / " +
                (Lightmapping.lightingDataAsset == null ? "none" : AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset)));
        }

        private void BuildScene()
        {
            ConfigureTextures();
            var scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath);
            var game = Object.FindAnyObjectByType<SceneAutoInitializer>();
            var bootstrap = new SerializedObject(game);
            var binding = bootstrap.FindProperty("presentation");
            var previous = (ApartmentPresentation)binding.objectReferenceValue;
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            root = new GameObject("Квартира 04 · статический интерьер").transform;
            var apartment = root.gameObject.AddComponent<ApartmentPresentation>();
            font = (TMP_FontAsset)bootstrap.FindProperty("uiFont").objectReferenceValue;
            var temporaryCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            unitCube = temporaryCube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temporaryCube);
            PrepareMeshLibrary();
            CreateMaterials();
            ImportStaticApartment();
            DetailLanding();
            DetailHall();
            DetailUtility();
            DetailRooms();

            var presentation = new SerializedObject(apartment);
            Set(presentation, "openFarDoor", RoomDoor("Открытая дверь дальней комнаты", -1f, false));
            GameObject closed = RoomDoor("Закрытая дверь дальней комнаты", -1f, true);
            closed.SetActive(false);
            Set(presentation, "closedFarDoor", closed);
            Set(presentation, "spillMaterial", materials["Liquid"]);
            Set(presentation, "spillMesh", CreateSpillMesh());
            presentation.ApplyModifiedPropertiesWithoutUndo();
            binding.objectReferenceValue = apartment;
            bootstrap.ApplyModifiedPropertiesWithoutUndo();

            ConfigureLighting();
            PlayerSettings.bundleVersion = "2.1.0";
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ART] Apartment authored with " + meshIndex + " meshes.");
        }

        private static void Set(SerializedObject target, string field, Object value) =>
            target.FindProperty(field).objectReferenceValue = value;

        private static void ConfigureTextures()
        {
            foreach (string asset in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "Textures" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(asset);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = path.Contains("_Normal");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal && path.Contains("_Color");
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                if (AssetDatabase.WriteImportSettingsIfDirty(path))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        private void PrepareMeshLibrary()
        {
            meshContainer = AssetDatabase.LoadMainAssetAtPath(MeshPath);
            if (meshContainer == null)
            {
                var placeholder = new Mesh { name = "Apartment mesh library" };
                AssetDatabase.CreateAsset(placeholder, MeshPath);
                meshContainer = placeholder;
            }
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>())
                meshes[mesh.name] = mesh;
        }

        private void CreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder(Art + "Materials"))
                AssetDatabase.CreateFolder(Art.TrimEnd('/'), "Materials");

            plaster = Material("Ivory plaster", 0xe9e0ce, .42f, "WallPaint", .72f, .24f);
            dado = Material("Blue-green enamel", 0x708f86, .62f, "WallPaint", .76f, .46f);
            oak = Material("Warm wood joinery", 0xc79460, .43f, "Joinery", 1.3f, .30f);
            trim = Material("Dark varnished trim", 0x836c57, .45f, "Joinery", 1.65f, .23f);
            terrazzo = Material("Corridor terrazzo", 0xacaba2, .64f, "Terrazzo", 1.32f, .20f);
            parquet = Material("Room parquet", 0xc0a583, .57f, "Parquet", .56f, .27f);
            tile = Material("Landing ceramic tiles", 0xa49d8d, .58f, "LandingTile", 1.82f, .45f);
            concrete = Material("Utility concrete", 0xb4b5ae, .43f, "UtilityFloor", .95f, .45f);
            upperMetal = Material("Painted steel", 0x66746f, .34f, "WallPaint", 2.25f, .29f);
            darkMetal = Material("Iron hardware", 0x313e41, .39f, metallic: .32f);
            mint = Material("Assembly markings", 0x6bcbb2, .32f);
            ivory = Material("White enamel cover", 0xd7dbd1, .48f);
            canvas = Material("Grey upholstery", 0x859892, .19f, "Upholstery", 2.8f, .35f);
            Material("Ceiling plaster", 0xe1dfd2, .27f, "Ceiling", .92f, .19f);
            Material("Frosted panes", 0x899ca4, .48f, "Ceiling", 1.25f, .13f, emissive: new Color(.22f, .32f, .36f));
            Material("Burnished brass", 0xbba679, .49f, metallic: .53f);
            Material("Dark rubber", 0x343a39, .22f, "UtilityFloor", 2.2f, .18f);
            Material("Emergency green", 0x265551, .42f);
            Material("Red cabinet enamel", 0x9c4538, .53f, "WallPaint", 2.25f, .12f);
            Material("Cardboard", 0xbfa47f, .18f, "Cardboard", 2.3f, .21f);
            Material("Liquid", 0x32291d, .84f, metallic: .07f);
            Material("Warm diffuser", 0xeee0c2, .43f, emissive: new Color(1.06f, .90f, .66f));
            Material("Cool diffuser", 0xd6ece8, .48f, emissive: new Color(.83f, .99f, 1.05f));
        }

        private Material Material(string name, uint color, float smoothness, string texture = null, float tiling = 1f,
            float bump = 1f, float metallic = 0f, Color? emissive = null)
        {
            var path = Art + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = Hex(color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", Texture(texture, "Color", ".jpg"));
                material.SetTexture("_BumpMap", Texture(texture, "Normal", ".jpg"));
                material.SetTexture("_MetallicGlossMap", Texture(texture, "Surface", ".png"));
                material.mainTextureScale = Vector2.one * tiling;
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (emissive.HasValue)
            {
                material.SetColor("_EmissionColor", emissive.Value);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(material);
            materials.Add(name, material);
            return material;
        }

        private static Texture2D Texture(string name, string map, string extension)
        {
            string path = Art + "Textures/" + name + "_" + map + extension;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Missing texture: " + path);
            return texture;
        }

        private void ImportStaticApartment()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Callout/Levels/S02.glb");
            var source = Object.Instantiate(prefab);
            var architecture = Group("Геометрия исходной квартиры");
            try
            {
                foreach (var part in source.GetComponentsInChildren<MeshFilter>())
                {
                    var name = part.name;
                    if (!ApartmentPresentation.SharedArchitecture(name) || SkipSource(name))
                        continue;
                    if (name.StartsWith("ENV_Corridor wall", StringComparison.Ordinal))
                        ApartmentPresentation.WidenDoorway(part);
                    if (IsWall(name))
                    {
                        Bounds bounds = part.GetComponent<MeshRenderer>().bounds;
                        BuildWall(name, bounds.center, bounds.size, architecture);
                        continue;
                    }
                    Material surface = SourceMaterial(name);
                    var copy = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    copy.transform.SetParent(architecture, false);
                    copy.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                    copy.transform.localScale = part.transform.lossyScale;

                    var original = part.GetComponent<MeshRenderer>();
                    var rend = copy.GetComponent<MeshRenderer>();
                    rend.sharedMaterials = surface == null ? original.sharedMaterials :
                        original.sharedMaterials.Select(_ => surface).ToArray();
                    SaveMesh(copy.GetComponent<MeshFilter>(), part.sharedMesh, surface != null);
                    BakeRenderer(rend);
                }
            }
            finally { Object.DestroyImmediate(source); }

            Material ceiling = materials["Ceiling plaster"];
            Box("Потолок квартиры", new Vector3(0f, 2.70f, 0f), new Vector3(7.94f, .14f, 6.02f), ceiling, architecture);
            Box("Потолок подсобной", new Vector3(0f, 2.70f, -4.34f), new Vector3(3.50f, .14f, 2.82f), ceiling, architecture);
            Box("Потолок подъезда", new Vector3(0, 2.70f, 4.76f), new Vector3(3.52f, .14f, 3.67f), ceiling, architecture, collision: true);
            Box("Пол ближней комнаты", new Vector3(2.46f, .001f, 0f), new Vector3(2.86f, .013f, 5.84f), parquet, architecture);
            Box("Пол дальней комнаты", new Vector3(-2.46f, .001f, 0f), new Vector3(2.86f, .013f, 5.84f), parquet, architecture);
        }

        private static bool SkipSource(string name) => name.Contains("Assembly point") ||
            name.StartsWith("ENV_Corridor lamp", StringComparison.Ordinal) ||
            name.StartsWith("Store wall sign", StringComparison.Ordinal) ||
            name.StartsWith("Shelf ", StringComparison.Ordinal) ||
            name.StartsWith("Storage box", StringComparison.Ordinal) ||
            name.StartsWith("ENV_Conduit", StringComparison.Ordinal);

        private static bool IsWall(string name) => name.Contains(" wall", StringComparison.Ordinal)
            && !name.Contains("sign", StringComparison.Ordinal);

        private void BuildWall(string name, Vector3 center, Vector3 size, Transform parent, bool collision = false)
        {
            const float dadoHeight = 1.13f;
            float bottom = center.y - size.y * .5f;
            float top = center.y + size.y * .5f;
            float seam = Mathf.Clamp(dadoHeight, bottom, top);
            if (seam - bottom > .02f)
                Box(name + " · эмаль", new Vector3(center.x, (bottom + seam) * .5f, center.z),
                    new Vector3(size.x, seam - bottom, size.z), dado, parent, collision: collision);
            if (top - seam > .02f)
                Box(name + " · штукатурка", new Vector3(center.x, (top + seam) * .5f, center.z),
                    new Vector3(size.x, top - seam, size.z), plaster, parent, collision: collision);

            bool room = name.StartsWith("ENV_Side wall", StringComparison.Ordinal);
            if (bottom > .07f || room) return;
            bool alongZ = size.z > size.x;
            var railSize = new Vector3(size.x + (alongZ ? .028f : 0), .076f, size.z + (alongZ ? 0 : .028f));
            Box(name + " · плинтус", new Vector3(center.x, bottom + .041f, center.z), railSize, trim, parent, lightmapScale: .55f);
            railSize.y = .018f;
            Box(name + " · кант", new Vector3(center.x, dadoHeight, center.z), railSize, upperMetal, parent, lightmapScale: .45f);
        }

        private Material SourceMaterial(string name)
        {
            if (name.StartsWith("ENV_Apartment floor")) return terrazzo;
            if (name.StartsWith("ENV_Stair")) return tile;
            if (name.StartsWith("Store floor")) return concrete;
            if (name.Contains("lintel") && !name.StartsWith("ENV_Entry lintel")) return plaster;
            if (name.Contains("frame") || name.Contains("jamb") || name.StartsWith("ENV_Cabinet")
                || name.StartsWith("ENV_Drawer") || name.StartsWith("ENV_06_table")
                || name.StartsWith("ENV_07_chair") || name.StartsWith("ENV_Side table")
                || name.StartsWith("ENV_headboard")) return oak;
            if (name.Contains("pull") || name.Contains("Handrail") || name.Contains("Railing")) return darkMetal;
            if (name.StartsWith("ENV_Equipment stand") || name.StartsWith("ENV_Case")
                || name.StartsWith("ENV_Door.") || name.StartsWith("ENV_Latch")) return upperMetal;
            if (name.Contains("sofa") || name.Contains("armrest") || name.Contains("seat_cushion")
                || name.Contains("backrest")) return canvas;
            return null;
        }

        private Transform Group(string label, Transform parent = null)
        {
            var group = new GameObject(label).transform;
            group.SetParent(parent != null ? parent : root, false);
            return group;
        }

        private GameObject Box(string label, Vector3 position, Vector3 size, Material surface, Transform parent,
            float yaw = 0f, bool collision = false, float lightmapScale = 1f, bool baked = true)
        {
            var box = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            box.transform.localScale = size;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            SaveMesh(box.GetComponent<MeshFilter>(), unitCube, true);
            if (baked) BakeRenderer(renderer, lightmapScale);
            if (collision) box.AddComponent<BoxCollider>();
            return box;
        }

        private void SaveMesh(MeshFilter filter, Mesh source, bool projectUV)
        {
            Mesh mesh = Object.Instantiate(source);
            mesh.name = (++meshIndex).ToString("000") + " " + filter.name;
            if (projectUV)
            {
                var vertices = source.vertices;
                var normals = source.normals;
                var uv = new Vector2[vertices.Length];
                var matrix = filter.transform.localToWorldMatrix;
                for (int i = 0; i < uv.Length; i++)
                {
                    Vector3 p = matrix.MultiplyPoint3x4(vertices[i]);
                    Vector3 n = filter.transform.TransformDirection(normals[i]);
                    Vector3 axis = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                    uv[i] = axis.y > axis.x && axis.y > axis.z ? new Vector2(p.x, p.z)
                        : axis.x > axis.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
                }
                mesh.uv = uv;
                mesh.RecalculateTangents();
            }
            if (mesh.uv2.Length != mesh.vertexCount) Unwrapping.GenerateSecondaryUVSet(mesh);
            if (meshes.TryGetValue(mesh.name, out var saved))
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, meshContainer);
                saved = mesh;
                meshes[mesh.name] = saved;
            }
            filter.sharedMesh = saved;
        }

        private static void BakeRenderer(MeshRenderer renderer, float scale = 1f)
        {
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            renderer.receiveGI = ReceiveGI.Lightmaps;
            var serialized = new SerializedObject(renderer);
            serialized.FindProperty("m_ScaleInLightmap").floatValue = scale;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private Mesh CreateSpillMesh()
        {
            const int segments = 52;
            var mesh = new Mesh { name = "Пятно разлива" };
            var vertices = new Vector3[segments + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 3];
            uv[0] = new Vector2(.5f, .5f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float contour = .91f + .075f * Mathf.Sin(angle * 3f + .4f)
                    + .066f * Mathf.Sin(angle * 5f - .7f) + .031f * Mathf.Cos(angle * 9f);
                vertices[i + 1] = new Vector3(.64f * contour * Mathf.Cos(angle), 0f, .50f * contour * Mathf.Sin(angle));
                uv[i + 1] = new Vector2(vertices[i + 1].x + .5f, vertices[i + 1].z + .5f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % segments + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var path = Art + "Spill.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        private static Color Hex(uint color) => new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
    }
}

