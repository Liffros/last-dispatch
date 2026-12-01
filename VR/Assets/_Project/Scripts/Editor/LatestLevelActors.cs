using System;
using System.Collections.Generic;
using System.Linq;
using FirefighterVR.Environment;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FirefighterVR.EditorTools
{
    public sealed partial class LatestLevelBuilder
    {
        private GameObject BuildActor(bool firefighter)
        {
            string key = firefighter ? "05_assembled_firefighter" : "04_simple_person";
            string title = firefighter ? "Firefighter" : "Resident";
            var source = Object.Instantiate(Load<GameObject>("Actors/" + key + ".glb"));
            var actor = Group(title);
            var armLeft = Pivot("ArmLeft", actor, new Vector3(-.192f, 1.407f, 0f));
            var armRight = Pivot("ArmRight", actor, new Vector3(.192f, 1.407f, 0f));
            var legLeft = Pivot("LegLeft", actor, new Vector3(-.105f, .835f, 0f));
            var legRight = Pivot("LegRight", actor, new Vector3(.105f, .835f, 0f));
            try
            {
                var parts = source.GetComponentsInChildren<MeshFilter>();
                CombineByMaterial(parts.Where(p => !Limb(p.name)), actor, title + " body");
                CombineByMaterial(parts.Where(p => Arm(p.name) && Center(p).x < 0), armLeft, title + " left arm");
                CombineByMaterial(parts.Where(p => Arm(p.name) && Center(p).x >= 0), armRight, title + " right arm");
                CombineByMaterial(parts.Where(p => Leg(p.name) && Center(p).x < 0), legLeft, title + " left leg");
                CombineByMaterial(parts.Where(p => Leg(p.name) && Center(p).x >= 0), legRight, title + " right leg");
                return SavePrefab(actor, title);
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(actor.gameObject);
            }
        }

        private static bool Limb(string name) => Arm(name) || Leg(name);

        private static bool Arm(string name) =>
            name.Contains("sleeve") || name.Contains("bare_arm") || name.Contains("palm") || name.Contains("finger") ||
            name.Contains("thumb") || name.Contains("knuckle") || name.Contains("protective_cuff") || name.Contains("cuff_reflective");

        private static bool Leg(string name) =>
            name.Contains("trouser_leg") || name.Contains("pants_leg") || name.Contains("boot_") ||
            name.Contains("shoe") || name.Contains("knee_") || name.Contains("ankle_") || name.Contains("trouser_band");

        private static Vector3 Center(MeshFilter part) => part.GetComponent<MeshRenderer>().bounds.center;

        private void BindGloves(SerializedObject bootstrap)
        {
            var config = (ApartmentModels)bootstrap.FindProperty("models").objectReferenceValue;
            var source = Object.Instantiate(Load<GameObject>("Actors/03_gloves_pair.glb"));
            try
            {
                config.GloveLeft = BuildGlove(source, false);
                config.GloveRight = BuildGlove(source, true);
                EditorUtility.SetDirty(config);
            }
            finally { Object.DestroyImmediate(source); }
        }

        private GameObject BuildGlove(GameObject source, bool right)
        {
            string name = right ? "Player glove R" : "Player glove L";
            var glove = Group(name);
            float side = right ? -1f : 1f;
            var selected = source.GetComponentsInChildren<MeshFilter>().Where(part => Mathf.Sign(Center(part).x) == side);
            CombineByMaterial(selected, glove, name, Matrix4x4.Translate(new Vector3(-.387f * side, -1.026f, 0f)));
            var prefab = SavePrefab(glove, name);
            Object.DestroyImmediate(glove.gameObject);
            return prefab;
        }

        private GameObject BuildExtinguisher(int type)
        {
            string[] labels = { "ОВ\nA", "ОП\nA B C E", "ОВП\nA B" };
            Color32[] profileColors = { new Color32(71, 145, 211, 255), new Color32(204, 143, 45, 255),
                new Color32(70, 162, 137, 255) };
            string name = "Extinguisher " + type;
            var source = Object.Instantiate(Load<GameObject>("Profiles/02_fire_extinguisher.glb"));
            var unit = Group(name);
            var parts = source.GetComponentsInChildren<MeshFilter>();
            var handle = parts.First(part => part.name == "lever_pivot");
            var lever = Pivot("Lever", unit, Center(handle));
            Pivot("Grip", unit, new Vector3(-.022f, .725f, .003f));
            var pin = Pivot("Pin", unit, Vector3.zero);
            var nozzle = parts.First(part => part.name == "nozzle");
            Pivot("Muzzle", unit, Center(nozzle) - Vector3.right * .023f);
            try
            {
                CombineByMaterial(parts.Where(p => p.name != "upper_lever" && p.name != "safety_pin"
                    && !p.name.StartsWith("label", StringComparison.Ordinal)), unit, name + " shell");
                CombineByMaterial(parts.Where(p => p.name == "upper_lever"), lever, name + " lever");
                CombineByMaterial(parts.Where(p => p.name == "safety_pin"), pin, name + " pin");
                Material profile = StockMaterial(type, profileColors[type]);
                var matrix = Matrix4x4.TRS(new Vector3(0, .372f, .166f), Quaternion.identity, new Vector3(.177f, .178f, .012f));
                var label = new Mesh { name = name + " plate" };
                label.CombineMeshes(new[] { new CombineInstance { mesh = cube, transform = matrix } });
                Attach(unit, label, profile, false);
                var text = Group("Label", unit).gameObject.AddComponent<TextMeshPro>();
                text.transform.localPosition = new Vector3(0, .386f, .175f);
                text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                text.font = font;
                text.fontSize = .425f;
                text.fontStyle = FontStyles.Bold;
                text.color = Color.white;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(.161f, .114f);
                text.text = labels[type];
                return SavePrefab(unit, name);
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(unit.gameObject);
            }
        }

        private Material StockMaterial(int type, Color32 color)
        {
            string path = Root + "Profile " + type + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.SetFloat("_Smoothness", .39f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private void CombineByMaterial(IEnumerable<MeshFilter> parts, Transform owner, string name, Matrix4x4 offset = default)
        {
            if (offset == default) offset = Matrix4x4.identity;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (MeshFilter part in parts)
            {
                Mesh mesh = part.sharedMesh;
                var materials = part.GetComponent<MeshRenderer>().sharedMaterials;
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    Material material = materials[i];
                    if (!groups.TryGetValue(material, out var list)) groups[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance
                    {
                        mesh = mesh, subMeshIndex = i, transform = offset * owner.worldToLocalMatrix * part.transform.localToWorldMatrix
                    });
                }
            }

            foreach (var group in groups)
            {
                var mesh = new Mesh { name = name + " · " + group.Key.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(group.Value.ToArray());
                Attach(owner, mesh, group.Key, false);
            }
        }

        private static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var pivot = Group(name, parent);
            pivot.localPosition = position;
            return pivot;
        }

        private static GameObject SavePrefab(Transform actor, string name)
        {
            string path = Root + name + ".prefab";
            return PrefabUtility.SaveAsPrefabAsset(actor.gameObject, path);
        }
    }
}

