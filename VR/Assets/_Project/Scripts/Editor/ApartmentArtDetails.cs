using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FirefighterVR.EditorTools
{
    public sealed partial class ApartmentArtBuilder
    {
        private void DetailLanding()
        {
            var landing = Group("Подъезд и точка сбора");
            foreach (float side in new[] { -1f, 1f })
            {
                BuildWall("Стена лестницы", new Vector3(1.74f * side, .77f, 4.83f),
                    new Vector3(.17f, 3.73f, 3.73f), landing, true);
                Box("Защита угла", new Vector3(1.63f * side, .53f, 3.07f), new Vector3(.033f, 1.05f, .28f), darkMetal, landing);
            }
            BuildWall("Торец лестничной клетки", new Vector3(0, .76f, 6.63f),
                new Vector3(3.49f, 3.79f, .17f), landing, true);
            Box("Нижняя ступень", new Vector3(0, -1.11f, 6.53f), new Vector3(2.23f, .24f, .25f), tile, landing, collision: true);
            for (int step = 0; step < 6; step++)
            {
                float y = -.17f * step;
                Box("Противоскользящий профиль", new Vector3(0, y + .008f, 5.077f + .28f * step),
                    new Vector3(2.14f, .019f, .035f), darkMetal, landing, lightmapScale: .36f);
            }
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = new Vector3(x * .87f, .012f, 3.99f + z * .59f);
                Box("Разметка точки сбора", corner - Vector3.right * x * .14f,
                    new Vector3(.30f, .008f, .034f), mint, landing, lightmapScale: .38f);
                Box("Разметка точки сбора", corner - Vector3.forward * z * .12f,
                    new Vector3(.034f, .008f, .25f), mint, landing, lightmapScale: .38f);
            }

            Box("Придверный коврик", new Vector3(0, .009f, 3.19f), new Vector3(.92f, .017f, .35f),
                materials["Dark rubber"], landing);
            Door("Открытая входная дверь", new Vector3(.80f, 1.04f, 3.32f), .84f, 2.07f, 84f, landing);
            DoorFrame("Входная коробка", new Vector3(0, 1.09f, 3.01f), 1.47f, 2.21f, landing);
            Plaque("04", new Vector3(0, 2.355f, 3.036f), Vector3.forward, new Vector2(.34f, .196f), darkMetal,
                new Color32(240, 225, 183, 255), 1.18f, landing);
            Plaque("ТОЧКА СБОРА", new Vector3(1.15f, 1.875f, 3.032f), Vector3.forward, new Vector2(.56f, .101f),
                materials["Emergency green"], new Color32(218, 242, 225, 255), .52f, landing);

            Box("Пожарный шкаф · корпус", new Vector3(1.623f, 1.50f, 4.15f), new Vector3(.14f, .56f, .45f),
                materials["Red cabinet enamel"], landing);
            Box("Пожарный шкаф · фальц", new Vector3(1.542f, 1.50f, 4.15f), new Vector3(.033f, .48f, .38f), darkMetal, landing);
            Box("Пожарный шкаф · панель", new Vector3(1.518f, 1.50f, 4.15f), new Vector3(.025f, .434f, .345f),
                materials["Red cabinet enamel"], landing);
            Plaque("ПОЖАРНЫЙ\nШКАФ", new Vector3(1.495f, 1.55f, 4.15f), Vector3.left, new Vector2(.22f, .129f),
                materials["Red cabinet enamel"], new Color32(255, 231, 211, 255), .42f, landing);
            Box("Замок шкафа", new Vector3(1.485f, 1.39f, 4.275f), new Vector3(.031f, .026f, .060f),
                materials["Burnished brass"], landing);
            Box("Основание стойки", new Vector3(1.33f, .055f, 3.83f), new Vector3(.64f, .11f, .442f), darkMetal, landing);
            Box("Полка стойки", new Vector3(1.33f, .594f, 3.83f), new Vector3(.638f, .030f, .438f), trim, landing);
            Fixture("Светильник площадки", new Vector3(0, 2.51f, 3.75f), .73f, true, landing);
            Fixture("Светильник лестницы", new Vector3(0, 2.51f, 5.62f), .57f, false, landing);
        }

        private void DetailHall()
        {
            var hall = Group("Коридор");
            DoorFrame("Ближняя комната · наличники", new Vector3(.952f, 1.10f, 1.67f), 1.13f, 2.19f, hall, 90f);
            DoorFrame("Дальняя комната · наличники", new Vector3(-.952f, 1.10f, 1.67f), 1.13f, 2.19f, hall, 90f);
            RoomDoor("Открытая дверь ближней комнаты", 1f, false);
            DoorFrame("Вход в подсобную · коробка", new Vector3(0, 1.10f, -2.884f), 1.53f, 2.19f, hall);
            Plaque("ПОДСОБНАЯ", new Vector3(0, 2.31f, -2.814f), Vector3.forward, new Vector2(.68f, .128f),
                darkMetal, new Color32(232, 231, 207, 255), .66f, hall);
            Plaque("ВЫХОД", new Vector3(0, 2.36f, 2.823f), Vector3.back, new Vector2(.52f, .135f),
                materials["Emergency green"], new Color32(222, 245, 226, 255), .86f, hall);

            foreach (float x in new[] { -.904f, .904f })
            {
                Box("Выключатель · основание", new Vector3(x * 1.05f, 1.27f, 2.34f), new Vector3(.030f, .105f, .078f), ivory, hall);
                Box("Выключатель · клавиша", new Vector3(x, 1.27f, 2.34f), new Vector3(.035f, .065f, .046f), trim, hall);
            }
            Fixture("Светильник у дверей", new Vector3(0, 2.51f, 1.53f), .84f, false, hall);
            Fixture("Светильник коридора", new Vector3(0, 2.51f, -.98f), .65f, true, hall);

            Box("Щит · уплотнение", new Vector3(.755f, 1.27f, -.79f), new Vector3(.028f, .66f, .56f), darkMetal, hall);
            Box("Щит · лицевая сторона", new Vector3(.742f, 1.27f, -.79f), new Vector3(.026f, .607f, .52f), upperMetal, hall);
            Plaque("ЩИТ 04", new Vector3(.722f, 1.50f, -.79f), Vector3.left, new Vector2(.23f, .08f),
                darkMetal, new Color32(227, 233, 217, 255), .55f, hall);
            foreach (float z in new[] { -.559f, -1.021f })
            foreach (float y in new[] { 1.009f, 1.524f })
                Box("Винт щита", new Vector3(.723f, y, z), new Vector3(.018f, .025f, .025f), materials["Burnished brass"], hall);
            Box("Ручка электрошкафа", new Vector3(.692f, 1.22f, -1.012f), new Vector3(.072f, .082f, .031f), darkMetal, hall);

            foreach (float z in new[] { -.62f, -.78f, -.94f })
                Pipe("Кабельный канал", new Vector3(.884f, 1.60f, z), new Vector3(.884f, 2.19f + (z + .8f) * .2f, z), .022f, upperMetal, hall);
            Box("Распределительный короб", new Vector3(.91f, 2.245f, -.79f),
                new Vector3(.111f, .205f, .44f), upperMetal, hall);
            Box("Магистраль кабеля", new Vector3(.937f, 2.34f, -1.55f),
                new Vector3(.071f, .067f, 1.42f), darkMetal, hall);
        }

        private void DetailUtility()
        {
            var utility = Group("Подсобная");
            Prop("steel_frame_shelves_03", "Стеллаж с ящиками",
                new Vector3(-1.398f, 0f, -4.721f), 90f, new Vector3(.598f, .843f, .696f), utility);
            Prop("metal_jerrycan", "Стальная канистра на полке", new Vector3(-1.365f, .92f, -4.37f),
                59f, Vector3.one * .83f, utility);
            Prop("metal_jerrycan", "Канистра у разлива", new Vector3(.64f, .117f, -4.97f),
                -22f, Vector3.one * .85f, utility, new Vector3(0, 0, 79f));
            Prop("metal_toolbox", "Открытый инструментальный ящик", new Vector3(-1.392f, .559f, -4.96f),
                87f, Vector3.one * .94f, utility);
            Crate(new Vector3(-1.39f, 1.479f, -4.43f), new Vector3(.34f, .29f, .34f), utility, 7f);
            Crate(new Vector3(-1.39f, 1.114f, -4.98f), new Vector3(.34f, .27f, .32f), utility, -6f);
            Crate(new Vector3(-1.38f, .558f, -4.44f), new Vector3(.27f, .23f, .25f), utility, 4f);

            Box("Полоса защиты стены", new Vector3(1.626f, .59f, -4.35f), new Vector3(.055f, .115f, 2.50f), trim, utility);
            Pipe("Стальной стояк", new Vector3(1.397f, .04f, -5.36f), new Vector3(1.397f, 2.59f, -5.36f), .044f, upperMetal, utility);
            Pipe("Обвод потолка", new Vector3(1.397f, 2.46f, -5.36f), new Vector3(1.397f, 2.46f, -3.03f), .031f, upperMetal, utility);
            Pipe("Труба слива", new Vector3(.92f, .13f, -5.47f), new Vector3(1.40f, .13f, -5.47f), .033f, upperMetal, utility);
            foreach (float y in new[] { .31f, 1.28f, 2.26f })
                Pipe("Хомут трубы", new Vector3(1.397f, y - .029f, -5.36f), new Vector3(1.397f, y + .029f, -5.36f),
                    .058f, darkMetal, utility);

            Box("Трап слива", new Vector3(-.44f, .008f, -5.27f), new Vector3(.24f, .018f, .22f), darkMetal, utility);
            for (int slot = -3; slot <= 3; slot++)
                Box("Ламель решётки", new Vector3(-.44f + slot * .029f, .021f, -5.27f),
                    new Vector3(.013f, .013f, .18f), upperMetal, utility, lightmapScale: .33f);
            Fixture("Промышленный светильник", new Vector3(.39f, 2.48f, -4.22f), .93f, true, utility);
            Fixture("Свет над стеллажом", new Vector3(-.8f, 2.47f, -4.64f), .52f, false, utility);
        }

        private void DetailRooms()
        {
            var rooms = Group("Жилые комнаты");
            foreach (float sign in new[] { -1f, 1f })
            {
                float x = sign * 2.86f;
                var backing = new Vector3(x, 1.73f, -2.839f);
                Box("Ниша окна", backing, new Vector3(1.31f, 1.06f, .09f), trim, rooms);
                Box("Стекло окна", backing + Vector3.forward * .054f, new Vector3(1.18f, .91f, .022f),
                    materials["Frosted panes"], rooms);
                Box("Импост окна", backing + Vector3.forward * .076f, new Vector3(.044f, .95f, .041f), ivory, rooms);
                Box("Горизонтальный переплёт окна", backing + Vector3.forward * .077f,
                    new Vector3(1.18f, .039f, .037f), ivory, rooms);
                Box("Подоконник", new Vector3(x, 1.194f, -2.754f), new Vector3(1.41f, .065f, .29f), oak, rooms);
                Fixture("Свет жилой комнаты", new Vector3(x - sign * .33f, 2.50f, .02f), .69f, false, rooms);
                Point("Свет окна", new Vector3(x, 1.87f, -2.23f), new Color(.78f, .87f, 1f), .39f, 3.1f, rooms);
            }

            Box("Шерстяной ковёр", new Vector3(2.36f, .015f, .27f), new Vector3(1.46f, .010f, 1.31f),
                canvas, rooms);
            Box("Кайма ковра", new Vector3(2.36f, .022f, .89f), new Vector3(1.40f, .005f, .038f),
                trim, rooms);
        }

        private GameObject RoomDoor(string name, float side, bool closed)
        {
            var doors = Group(name);
            Vector3 center = closed ? new Vector3(side * 1.03f, 1.05f, 1.67f)
                : new Vector3(side * 1.602f, 1.05f, 2.063f);
            Door(name, center, .91f, 2.09f, closed ? 90f : 4f * side,
                doors, collision: closed, baked: !closed);
            return doors.gameObject;
        }

        private void Door(string name, Vector3 position, float width, float height, float yaw, Transform parent,
            bool collision = false, bool baked = true)
        {
            Box(name, position, new Vector3(width, height, .052f), oak, parent,
                yaw: yaw, collision: collision, baked: baked);
            Quaternion direction = Quaternion.Euler(0f, yaw, 0f);
            void Part(string label, Vector3 delta, Vector3 size, Material material) =>
                Box(label, position + direction * delta, size, material, parent, yaw: yaw, lightmapScale: .52f, baked: baked);
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float y in new[] { -.48f, .40f })
                {
                    Part("Филёнка · внешняя рамка", new Vector3(0, y, .030f * side), new Vector3(width * .79f, .69f, .017f), trim);
                    Part("Филёнка · деревянная панель", new Vector3(0, y, .041f * side), new Vector3(width * .72f, .62f, .021f), oak);
                }
                Part("Накладка ручки", new Vector3(width * .363f, -.065f, .040f * side),
                    new Vector3(.059f, .158f, .021f), materials["Burnished brass"]);
                Part("Шейка ручки", new Vector3(width * .363f, -.037f, .055f * side),
                    new Vector3(.036f, .039f, .065f), darkMetal);
                Part("Рычаг ручки", new Vector3(width * .313f, -.028f, .086f * side),
                    new Vector3(.122f, .031f, .036f), materials["Burnished brass"]);
            }
            foreach (float y in new[] { -.77f, .65f })
                Part("Петля", new Vector3(-width * .483f, y, 0f), new Vector3(.026f, .108f, .084f), darkMetal);
        }

        private void DoorFrame(string name, Vector3 position, float width, float height, Transform parent, float yaw = 0f)
        {
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            foreach (float side in new[] { -1f, 1f })
            {
                var x = position + rotation * new Vector3(side * (width * .5f + .025f), 0, .004f);
                Box(name, x, new Vector3(.07f, height, .083f), trim, parent, yaw);
                Box("Внутренняя четверть", x + rotation * new Vector3(-side * .040f, 0, -.031f),
                    new Vector3(.031f, height, .168f), oak, parent, yaw);
            }
            Box("Верхний наличник", position + Vector3.up * (height * .5f), new Vector3(width + .13f, .084f, .105f),
                trim, parent, yaw);
        }

        private void Fixture(string name, Vector3 center, float width, bool cool, Transform parent)
        {
            Box(name, center + Vector3.up * .064f, new Vector3(width + .107f, .079f, .238f), darkMetal, parent);
            Box("Рассеиватель", center + Vector3.up * .011f, new Vector3(width, .047f, .161f),
                materials[cool ? "Cool diffuser" : "Warm diffuser"], parent);
            Point(name + " · свет", center + Vector3.down * .23f,
                cool ? new Color(.84f, .94f, 1f) : new Color(1f, .87f, .73f),
                cool ? 1.86f : 1.83f, 4.85f, parent);
        }

        private static Light Point(string label, Vector3 point, Color color, float power, float reach, Transform parent)
        {
            var light = new GameObject(label, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = point;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = power;
            light.range = reach;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.shadows = LightShadows.Soft;
            light.bounceIntensity = 1f;
            var serialized = new SerializedObject(light);
            var radius = serialized.FindProperty("m_Shadows.m_Radius");
            if (radius != null) radius.floatValue = .22f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return light;
        }

        private void Plaque(string value, Vector3 position, Vector3 outward, Vector2 size, Material surface,
            Color color, float fontSize, Transform parent)
        {
            float yaw = Quaternion.LookRotation(-outward).eulerAngles.y;
            Box("Табличка " + value.Replace('\n', ' '), position, new Vector3(size.x, size.y, .014f),
                surface, parent, yaw, lightmapScale: .66f);
            var label = new GameObject(value, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.SetPositionAndRotation(position + outward * .0082f, Quaternion.LookRotation(-outward));
            label.font = font;
            label.fontSize = fontSize;
            label.rectTransform.sizeDelta = size;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.text = value;
        }

        private void Prop(string asset, string label, Vector3 position, float yaw, Vector3 scale, Transform parent, Vector3 angles = default)
        {
            var path = Art + "Props/" + asset + "/" + asset + ".gltf";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new System.InvalidOperationException("Missing prop: " + path);
            var model = Object.Instantiate(prefab, parent);
            model.name = label;
            model.transform.SetPositionAndRotation(position, Quaternion.Euler(angles.x, yaw + angles.y, angles.z));
            model.transform.localScale = scale;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                SaveMesh(filter, filter.sharedMesh, false);
                BakeRenderer(filter.GetComponent<MeshRenderer>(), .82f);
            }
        }

        private void Crate(Vector3 position, Vector3 size, Transform parent, float yaw)
        {
            Box("Картонная коробка", position + Vector3.up * size.y * .5f, size, materials["Cardboard"], parent, yaw);
            Box("Крышка коробки", position + Vector3.up * (size.y + .003f),
                new Vector3(size.x + .013f, .020f, size.z + .013f), trim, parent, yaw);
        }

        private void Pipe(string name, Vector3 start, Vector3 end, float radius, Material material, Transform parent)
        {
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = name;
            pipe.transform.SetParent(parent, false);
            pipe.transform.SetPositionAndRotation(Vector3.Lerp(start, end, .5f), Quaternion.FromToRotation(Vector3.up, end - start));
            pipe.transform.localScale = new Vector3(radius * 2f, Vector3.Distance(start, end) * .5f, radius * 2f);
            Object.DestroyImmediate(pipe.GetComponent<CapsuleCollider>());
            var filter = pipe.GetComponent<MeshFilter>();
            SaveMesh(filter, filter.sharedMesh, false);
            var renderer = pipe.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            BakeRenderer(renderer, .50f);
        }

        private void ConfigureLighting()
        {
            // Irradiance samples serve characters, the held equipment, and the closed door variant.
            var group = Group("Пробы света").gameObject.AddComponent<LightProbeGroup>();
            var probes = new List<Vector3>();
            for (float z = -5.32f; z < 5.6f; z += .8f)
            foreach (float x in new[] { -.63f, 0f, .63f })
            foreach (float y in new[] { .22f, 1.04f, 1.89f })
                probes.Add(new Vector3(x, y, z));
            foreach (float x in new[] { -3.46f, -1.36f, 1.36f, 3.46f })
            foreach (float z in new[] { -2.42f, -.48f, 1.62f, 2.57f })
            foreach (float y in new[] { .36f, 1.18f, 1.98f })
                probes.Add(new Vector3(x, y, z));
            group.probePositions = probes.ToArray();

            var oldKey = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(light => light.name == "Directional Light");
            if (oldKey != null) oldKey.enabled = false;
            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex(0x5c636a);
            RenderSettings.ambientIntensity = .8f;
            RenderSettings.reflectionIntensity = .55f;

            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
            if (settings == null)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, LightingPath);
            }
            settings.name = "Квартира 04";
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapMaxSize = 1024;
            settings.lightmapResolution = 26f;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 64;
            settings.environmentSampleCount = 32;
            settings.maxBounces = 3;
            settings.minBounces = 1;
            settings.ao = true;
            settings.aoMaxDistance = .49f;
            settings.aoExponentDirect = .21f;
            settings.aoExponentIndirect = .78f;
            settings.lightProbeSampleCountMultiplier = 2f;
            Lightmapping.lightingSettings = settings;
            EditorUtility.SetDirty(settings);
        }
    }
}

