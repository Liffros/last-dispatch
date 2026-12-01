using System.Collections.Generic;
using UnityEngine;

namespace FirefighterVR.Environment
{
    internal static class ApartmentFinishes
    {
        internal enum Finish { Paint, Tile, Oak }

        public static Texture2D Texture(Finish finish)
        {
            const int side = 160;
            var texture = new Texture2D(side, side, TextureFormat.RGB24, true);
            texture.name = finish.ToString();
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 6;
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float u = (x + .5f) / side;
                    float v = (y + .5f) / side;
                    float noise = Mathf.PerlinNoise(u * 17.7f + 7.3f, v * 18.2f + 3.1f);
                    float fine = Mathf.PerlinNoise(u * 65f + 13f, v * 65f + 5f);
                    float tone = .90f + .10f * noise;
                    if (finish == Finish.Tile)
                    {
                        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                        float grain = .84f + noise * .11f + fine * .05f;
                        tone = edge < .013f ? .42f : edge < .022f ? .64f : grain;
                    }
                    else if (finish == Finish.Oak)
                    {
                        int plank = Mathf.FloorToInt(u * 5f);
                        float across = u * 5f - plank;
                        float seam = Mathf.Repeat(v + plank * .337f, 1f);
                        float grain = .84f + .13f * Mathf.PerlinNoise(across * 42f + plank * 10f, v * 3.8f);
                        tone = across < .018f || seam < .012f ? .39f : grain + (plank % 3) * .021f;
                    }
                    else
                    {
                        tone *= .95f + .05f * fine;
                    }
                    byte value = (byte)(255f * Mathf.Clamp01(tone));
                    pixels[y * side + x] = new Color32(value, value, value, 255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        public static void Project(GameObject model, List<Object> resources)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh original = filter.sharedMesh;
                if (original == null) continue;
                var vertices = original.vertices;
                var normals = original.normals;
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = filter.transform.TransformPoint(vertices[i]);
                    Vector3 n = filter.transform.TransformDirection(normals[i]);
                    if (Mathf.Abs(n.y) > .6f) uv[i] = new Vector2(p.x, p.z);
                    else if (Mathf.Abs(n.x) > .6f) uv[i] = new Vector2(p.z, p.y);
                    else uv[i] = new Vector2(p.x, p.y);
                }
                var mesh = Object.Instantiate(original);
                mesh.uv = uv;
                filter.sharedMesh = mesh;
                resources.Add(mesh);
            }
        }
    }
}
