using System;
using UnityEngine;

namespace FirefighterVR.Environment
{
    public sealed class LatestLayout : MonoBehaviour
    {
        [SerializeField] private TextAsset[] scenarioLayouts;
        [SerializeField] private GameObject[] extinguishers;
        [SerializeField] private GameObject firefighter, resident;
        [SerializeField] private GameObject spill, openBedroom, closedBedroom;
        [SerializeField] private Vector3 decoyPosition;
        private LayoutData[] data;

        public LayoutData Select(int index, bool attempt)
        {
            data ??= Array.ConvertAll(scenarioLayouts, asset => JsonUtility.FromJson<LayoutData>(asset.text));
            openBedroom.SetActive(index != 2);
            closedBedroom.SetActive(index == 2);
            spill.SetActive(attempt && index == 1);
            return data[index];
        }

        public GameObject Firefighter => firefighter;
        public GameObject Resident => resident;
        public Vector3 DecoyPosition => decoyPosition;
        public GameObject Extinguisher(int index) => extinguishers[index];
    }

    [Serializable]
    public sealed class LayoutData
    {
        public LayoutSituation scenario;
        public LayoutPoints points;
        public LayoutObject[] objects;
        // Unity's JSON serializer cannot read nested arrays. Waypoints are normalized into named entries at import.
        public LayoutWaypoint[] route;

        public Vector3 Position(string id) => Coordinates(Array.Find(objects, item => item.id == id).position_blender_m);

        public static Vector3 Coordinates(float[] point) => new Vector3(-point[0], point[2], -point[1]);
    }

    [Serializable]
    public sealed class LayoutSituation
    {
        public string id;
    }

    [Serializable]
    public sealed class LayoutPoints
    {
        public float[] spawn, spawn_forward_blender, safe_zone, victim, fire, electrical_panel;
    }

    [Serializable]
    public sealed class LayoutObject
    {
        public string id, asset, kind;
        public float[] position_blender_m;
    }

    [Serializable]
    public sealed class LayoutWaypoint
    {
        public float[] position;
    }
}

