using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FirefighterVR.EditorTools
{
    public sealed partial class LatestLevelBuilder
    {
        private void Decorate(FirefighterVR.Environment.LayoutData data)
        {
            Vector3 safe = FirefighterVR.Environment.LayoutData.Coordinates(data.points.safe_zone);
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 corner = safe + new Vector3(.88f * side, .014f, .73f * end);
                SurfaceBox(corner - Vector3.right * side * .135f, new Vector3(.28f, .009f, .032f), mint);
                SurfaceBox(corner - Vector3.forward * end * .123f, new Vector3(.032f, .009f, .25f), mint);
            }

            SurfaceBox(new Vector3(-1.70f, .009f, .49f), new Vector3(.87f, .015f, .36f), rubber);
            DoorTrim(-1.70f, .108f);
            DoorTrim(-2.60f, -2.28f);
            DoorTrim(-6.80f, -2.28f);
            DoorTrim(-10.50f, -2.28f);
            Sign("04", new Vector3(-1.70f, 2.50f, .129f), Vector3.forward, .31f, .18f, 1.15f);
            Sign("ТОЧКА СБОРА", new Vector3(-2.97f, 1.49f, .125f), Vector3.forward, .61f, .102f, .55f);
            Sign("КОМПЛЕКТ", new Vector3(-.118f, 1.40f, 2.39f), Vector3.left, .57f, .103f, .61f);
            Sign("ВЫХОД", new Vector3(-1.70f, 2.52f, -.129f), Vector3.back, .41f, .104f, .74f);
            Sign("КОМНАТА A", new Vector3(-2.60f, 2.51f, -2.279f), Vector3.forward, .56f, .102f, .61f);
            Sign("КОМНАТА B", new Vector3(-6.80f, 2.51f, -2.279f), Vector3.forward, .56f, .102f, .61f);
            Sign("ПОДСОБНАЯ", new Vector3(-10.50f, 2.51f, -2.279f), Vector3.forward, .68f, .102f, .61f);
            Sign("ЩИТ 04", new Vector3(-8.15f, 1.92f, -2.281f), Vector3.forward, .24f, .066f, .40f);

            foreach (float x in new[] { -8.23f, -8.07f })
                SurfaceBox(new Vector3(x, 2.00f, -2.254f), new Vector3(.033f, .58f, .059f), metal);
            SurfaceBox(new Vector3(-8.15f, 2.37f, -2.254f), new Vector3(.42f, .16f, .084f), metal);
            SurfaceBox(new Vector3(-9.09f, 2.39f, -2.257f), new Vector3(1.68f, .069f, .08f), metal);

            // The window meshes from the layout remain visible. Trim and sills add depth at the authored openings.
            foreach (float x in new[] { -2.5f, -7f })
                SurfaceBox(new Vector3(x, .876f, -8.83f), new Vector3(1.65f, .072f, .34f), oak);

            Fixture(new Vector3(-1.90f, 2.868f, 2.24f), .80f, false);
            Fixture(new Vector3(-2.48f, 2.865f, -1.17f), .78f, true);
            Fixture(new Vector3(-5.95f, 2.865f, -1.17f), .76f, false);
            Fixture(new Vector3(-9.44f, 2.865f, -1.17f), .78f, true);
            Fixture(new Vector3(-11.05f, 2.865f, -1.18f), .63f, false);
            Fixture(new Vector3(-2.45f, 2.861f, -5.46f), .76f, false);
            Fixture(new Vector3(-6.99f, 2.861f, -5.47f), .76f, true);
            Fixture(new Vector3(-10.49f, 2.861f, -4.68f), .76f, true);
            Fixture(new Vector3(-10.48f, 2.861f, -7.29f), .69f, false);
            Point("Свет из окна A", new Vector3(-2.5f, 1.85f, -8.14f), new Color(.77f, .87f, 1f), .70f, 4.0f);
            Point("Свет из окна B", new Vector3(-7f, 1.85f, -8.14f), new Color(.77f, .87f, 1f), .67f, 4.0f);

            SurfaceBox(new Vector3(-2.11f, .013f, -7.18f), new Vector3(1.94f, .01f, 1.17f), fabric);
            SurfaceBox(new Vector3(-10.12f, .012f, -8.61f), new Vector3(.23f, .012f, .23f), metal);
            for (int i = -3; i <= 3; i++)
                SurfaceBox(new Vector3(-10.12f + i * .03f, .022f, -8.61f), new Vector3(.012f, .009f, .18f), rubber);
        }

        private void DoorTrim(float x, float z)
        {
            foreach (float side in new[] { -1f, 1f })
                SurfaceBox(new Vector3(x + .624f * side, 1.103f, z), new Vector3(.064f, 2.20f, .058f), darkWood);
            SurfaceBox(new Vector3(x, 2.226f, z), new Vector3(1.31f, .07f, .071f), darkWood);
        }

        private GameObject ClosedBedroom()
        {
            var group = Group("Закрытая дверь B", root);
            var center = new Vector3(-6.80f, 1.07f, -2.414f);
            var matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(1.19f, 2.14f, .061f));
            var mesh = new Mesh { name = "Door B closed" };
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = Project(cube, matrix), transform = matrix } });
            Attach(group, mesh, oak, false);
            Collider(group, "Створка", center, new Vector3(1.19f, 2.14f, .061f));
            LeafHardware(center, false, group);
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        private void LeafHardware(Vector3 center, bool side, Transform owner = null)
        {
            Quaternion rotation = side ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            foreach (float face in new[] { -1f, 1f })
            {
                Vector3 pivot = center + rotation * new Vector3(.37f, -.035f, .052f * face);
                Vector3 size = new Vector3(.13f, .034f, .046f);
                if (owner == null) SurfaceBox(pivot, size, brass, rotation);
                else
                {
                    var matrix = Matrix4x4.TRS(pivot, rotation, size);
                    var mesh = new Mesh { name = owner.name + " handle " + face };
                    mesh.CombineMeshes(new[] { new CombineInstance { mesh = cube, transform = matrix } });
                    Attach(owner, mesh, brass, owner.name.StartsWith("Открытая", StringComparison.Ordinal));
                }
            }
        }

        private void CreateStairCollisions()
        {
            StairRamp(-1f, -.0f, -1.5f);
            StairRamp(-3f, .0f, 1.5f);
            Collider(colliders, "Защита между маршами", new Vector3(-2, .94f, 4.065f), new Vector3(.58f, 1.88f, .10f));
            Collider(colliders, "Ограждение нижней полуплощадки", new Vector3(-1, -.64f, 8.26f), new Vector3(1.52f, 1.73f, .14f));
            Collider(colliders, "Ограждение верхней полуплощадки", new Vector3(-3, 2.36f, 8.26f), new Vector3(1.52f, 1.73f, .14f));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1 : -3;
                float y = i == 0 ? -.63f : 2.37f;
                foreach (float side in new[] { -.73f, .73f })
                    Collider(colliders, "Бок полуплощадки", new Vector3(x + side, y, 7.51f),
                        new Vector3(.084f, 1.74f, 1.45f));
            }
            Wall(new Bounds(new Vector3(-.115f, 1f, 6.13f), new Vector3(.20f, 5.45f, 4.39f)), "Стена лестницы A");
            Wall(new Bounds(new Vector3(-3.885f, 1f, 6.13f), new Vector3(.20f, 5.45f, 4.39f)), "Стена лестницы B");
            Wall(new Bounds(new Vector3(-2f, 1f, 8.37f), new Vector3(3.9f, 5.45f, .21f)), "Торец лестницы");
            SurfaceBox(new Vector3(-2f, 3.75f, 6.15f), new Vector3(3.94f, .12f, 4.49f), ceiling);
            Fixture(new Vector3(-2.0f, 3.60f, 5.59f), .78f, false);
            Point("Свет нижнего марша", new Vector3(-.76f, .19f, 6.86f), new Color(.78f, .91f, 1f), 1.39f, 3.70f);
        }

        private void StairRamp(float x, float beginning, float end)
        {
            var start = new Vector3(x, beginning, 3.998f);
            var endPoint = new Vector3(x, end, 6.805f);
            Quaternion slope = Quaternion.LookRotation(endPoint - start);
            Vector3 center = (start + endPoint) * .5f;
            float span = Vector3.Distance(start, endPoint);
            Collider(colliders, "Плавная коллизия ступеней", center + slope * Vector3.down * .061f,
                new Vector3(1.39f, .122f, span), slope);
            foreach (float offset in new[] { -.727f, .727f })
                Collider(colliders, "Граница лестничного марша", center + new Vector3(offset, .92f, 0),
                    new Vector3(.096f, 1.78f, span), slope);
        }

        private void Sign(string value, Vector3 at, Vector3 facing, float width, float height, float size)
        {
            Quaternion direction = Quaternion.LookRotation(-facing);
            SurfaceBox(at, new Vector3(width, height, .013f), green, direction);
            var text = Group(value, root).gameObject.AddComponent<TextMeshPro>();
            text.transform.SetPositionAndRotation(at + facing * .009f, direction);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.color = new Color32(223, 239, 220, 255);
            text.text = value;
        }

        private void Fixture(Vector3 center, float width, bool cool)
        {
            SurfaceBox(center + Vector3.up * .056f, new Vector3(width + .09f, .076f, .215f), metal);
            SurfaceBox(center + Vector3.up * .014f, new Vector3(width, .044f, .145f), cool ? coolFixture : warmFixture);
            Point("Потолочный свет", center + Vector3.down * .26f, cool ? new Color(.85f, .94f, 1f) : new Color(1f, .88f, .73f),
                cool ? 2.06f : 2.03f, 5.6f);
        }

        private void Point(string label, Vector3 position, Color color, float power, float range)
        {
            var light = Group(label, root).gameObject.AddComponent<Light>();
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = power;
            light.range = range;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.shadows = LightShadows.Soft;
            var property = new SerializedObject(light);
            var radius = property.FindProperty("m_Shadows.m_Radius");
            if (radius != null)
            {
                radius.floatValue = .23f;
                property.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private void ConfigureLighting()
        {
            var probes = new List<Vector3>();
            LevelProbes(probes, -.63f, -3.36f, .44f, 3.82f, .8f);
            LevelProbes(probes, -.56f, -11.49f, -1.91f, -.44f, 1.15f);
            LevelProbes(probes, -.63f, -11.43f, -8.42f, -2.98f, 1.15f);
            for (int i = 0; i < 4; i++)
            {
                float slope = i * .45f;
                probes.Add(new Vector3(-1f, .9f - slope, 4.52f + i * .91f));
                probes.Add(new Vector3(-3f, .9f + slope, 4.52f + i * .91f));
            }
            Group("Световые пробы", root).gameObject.AddComponent<LightProbeGroup>().probePositions = probes.ToArray();
            var old = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.name == "Directional Light");
            if (old != null) old.enabled = false;
            RenderSettings.sun = null;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(112, 115, 124, 255);
            RenderSettings.ambientIntensity = .78f;
            RenderSettings.reflectionIntensity = .45f;

            string path = Root + "FinalLighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapMaxSize = 1024;
            settings.lightmapResolution = 22f;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 64;
            settings.environmentSampleCount = 32;
            settings.maxBounces = 3;
            settings.ao = true;
            settings.aoMaxDistance = .49f;
            settings.aoExponentDirect = .18f;
            settings.aoExponentIndirect = .73f;
            settings.lightProbeSampleCountMultiplier = 2;
            Lightmapping.lightingSettings = settings;
            EditorUtility.SetDirty(settings);
        }

        private static void LevelProbes(List<Vector3> probes, float left, float right, float near, float far, float spacing)
        {
            for (float x = left; x > right; x -= spacing)
            for (float z = near; z < far; z += spacing)
            foreach (float h in new[] { .33f, 1.06f, 1.91f })
                probes.Add(new Vector3(x, h, z));
        }
    }
}

