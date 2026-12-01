using System.Collections.Generic;
using UnityEngine;

namespace FirefighterVR.Environment
{
    internal sealed class ApartmentLayout
    {
        private readonly Transform root;
        private readonly ApartmentModels models;
        private readonly Shader lit, unlit, particles;
        private readonly List<Object> generatedAssets = new List<Object>();
        private Material flameMaterial, smokeMaterial, foam;
        public Material FoamMaterial => foam != null ? foam : foam = Surface(0xE2E9DD);

        public ApartmentLayout(Transform root, ApartmentModels models, Shader lit, Shader unlit, Shader particles)
        {
            this.root = root;
            this.models = models;
            this.lit = lit;
            this.unlit = unlit;
            this.particles = particles;
        }

        public GameObject Controller(Transform hand, bool right)
        {
            var asset = right ? models.GloveRight : models.GloveLeft;
            var glove = Object.Instantiate(asset, hand).transform;
            glove.SetLocalPositionAndRotation(new Vector3(0f, -.028f, -.018f),
                Quaternion.Euler(-82f, 0f, right ? -16f : 16f));
            return glove.gameObject;
        }

        public ParticleSystem MakeSpray(Transform parent, int index)
        {
            if (smokeMaterial == null) smokeMaterial = ParticleMaterial(false);
            Color color = index == 0 ? new Color(.62f, .82f, 1f, .77f)
                : index == 1 ? new Color(.96f, .83f, .62f, .74f) : new Color(.93f, .99f, .98f, .90f);
            var spray = Effect(parent, "Подача", smokeMaterial, index == 1 ? 135f : 175f, .30f,
                index == 0 ? .056f : .108f, color, 7f);
            var main = spray.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.1f, 8f);
            var shape = spray.shape;
            shape.radius = .013f;
            shape.angle = index == 0 ? 3f : index == 1 ? 8f : 5f;
            return spray;
        }

        public (ParticleSystem flames, ParticleSystem smoke) MakeIncidentParticles(Transform fire, Vector3 source,
            bool spread, bool enhanced)
        {
            if (flameMaterial == null) flameMaterial = ParticleMaterial(true);
            if (smokeMaterial == null) smokeMaterial = ParticleMaterial(false);
            ParticleSystem flame;
            if (enhanced && Resources.Load<Texture2D>("Callout_FlameSheet") is Texture2D atlas)
            {
                flameMaterial.SetTexture("_BaseMap", atlas);
                flame = Effect(fire, "Пламя", flameMaterial, spread ? 31f : 24f, .72f,
                    spread ? .52f : .38f, new Color(1f, .88f, .77f, .89f), .48f);
                var main = flame.main;
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(.18f, spread ? .41f : .29f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(.39f, spread ? .87f : .64f);
                main.maxParticles = 58;
                var shape = flame.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(spread ? .53f : .21f, spread ? .32f : .15f, .016f);
                var sheet = flame.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = sheet.numTilesY = 4;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                sheet.cycleCount = 2;
                var size = flame.sizeOverLifetime;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .88f, 1f, .62f));
                flame.transform.position = source + Vector3.up * .14f;
            }
            else
            {
                flame = Effect(fire, "Пламя", flameMaterial, 34f, .45f, .25f, new Color(1f, .43f, .09f, .76f), 1.22f);
            }
            var smoke = Effect(fire, "Дым", smokeMaterial, 16f, 2.5f, .57f, new Color(.24f, .25f, .27f, .46f), .82f);
            if (enhanced) smoke.transform.position = source + Vector3.up * .31f;
            return (flame, smoke);
        }

        public ParticleSystem MakeHallSmoke(Transform parent, Vector3 position)
        {
            if (smokeMaterial == null) smokeMaterial = ParticleMaterial(false);
            var smoke = Effect(parent, "Дым в коридоре", smokeMaterial, 9f, 3.4f, .94f,
                new Color(.28f, .29f, .30f, .31f), .54f);
            smoke.transform.position = position;
            return smoke;
        }

        private Material ParticleMaterial(bool additive)
        {
            var mat = new Material(particles);
            generatedAssets.Add(mat);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            generatedAssets.Add(texture);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float radius = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                    float opacity = Mathf.Pow(Mathf.Clamp01(1f - radius), additive ? 0.84f : 1.65f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, opacity));
                }
            texture.Apply();
            mat.SetTexture("_BaseMap", texture);
            return mat;
        }

        private static ParticleSystem Effect(Transform parent, string name, Material material, float rate,
            float lifetime, float size, Color color, float speed)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = Vector3.down * 0.14f;
            obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = color;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.68f, lifetime * 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.40f, speed * 1.26f);
            main.gravityModifier = -0.03f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = name == "Дым" ? 0.28f : 0.23f;
            shape.angle = 17f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.19f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var sizes = ps.sizeOverLifetime;
            sizes.enabled = true;
            sizes.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, name == "Дым" ? 0.45f : 1.3f, 1f, name == "Дым" ? 2.3f : 0.28f));
            obj.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        public LineRenderer Line(Transform parent, Material mat, float start, float end)
        {
            var line = parent.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = mat;
            line.positionCount = 2;
            line.startWidth = start;
            line.endWidth = end;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        public Material Surface(uint hex, bool flat = false)
        {
            var material = new Material(flat ? unlit : lit);
            material.color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.18f);
            generatedAssets.Add(material);
            return material;
        }

        public void ReleaseAssets()
        {
            foreach (var asset in generatedAssets)
                if (asset != null) UnityEngine.Object.Destroy(asset);
        }

        public Transform Node(string name, Vector3 position, Transform parent = null)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent != null ? parent : root, false);
            node.localPosition = position;
            return node;
        }

    }
}
