using System;
using FirefighterVR.Core;
using UnityEngine;

namespace FirefighterVR.Environment
{
    public sealed class ApartmentPresentation : MonoBehaviour
    {
        [SerializeField] private GameObject openFarDoor;
        [SerializeField] private GameObject closedFarDoor;
        [SerializeField] private Material spillMaterial;
        [SerializeField] private Mesh spillMesh;

        public static bool SharedArchitecture(string name) =>
            name.StartsWith("ENV_", StringComparison.Ordinal) ||
            name.StartsWith("Store ", StringComparison.Ordinal) ||
            name.StartsWith("Shelf ", StringComparison.Ordinal) ||
            name.StartsWith("Storage box", StringComparison.Ordinal);

        internal void UseScenario(Transform importedScene, ScenarioKind scenario)
        {
            foreach (var renderer in importedScene.GetComponentsInChildren<MeshRenderer>())
            {
                if (SharedArchitecture(renderer.name)) renderer.enabled = false;
                else if (renderer.name.StartsWith("Fuel spill", StringComparison.Ordinal))
                {
                    renderer.GetComponent<MeshFilter>().sharedMesh = spillMesh;
                    renderer.sharedMaterial = spillMaterial;
                }
            }

            bool closed = scenario == ScenarioKind.Withdrawal;
            openFarDoor.SetActive(!closed);
            closedFarDoor.SetActive(closed);
        }

        public static void WidenDoorway(MeshFilter wall)
        {
            // The original wall edges overlap the jambs and leave less clearance than the player capsule.
            const float cut = .19f;
            var node = wall.transform;
            var size = wall.sharedMesh.bounds.size;
            node.localScale = Vector3.Scale(node.localScale, new Vector3(1f, 1f, (size.z - cut) / size.z));
            node.position += Vector3.forward * (node.position.z > 2f ? cut * .5f : -cut * .5f);
        }
    }
}

