using FirefighterVR.Core;
using FirefighterVR.Interactions;
using UnityEngine;

namespace FirefighterVR.Fire
{
    public sealed class FireSource : MonoBehaviour
    {
        private MissionManager mission;
        private ParticleSystem flames, smoke;
        private Light glow;
        private Transform core;
        private bool showCore;
        private Vector3 coreScale;
        private float health = 100f, smokeBase, flameBase, lightBase;
        private GameObject[] coverPatches;
        private float[] coverage;
        public bool IsExtinguished => health <= 0f;
        public bool HasCoverage => coverage != null;

        public void Configure(MissionManager manager, ParticleSystem flameParticles, ParticleSystem smokeParticles, Light light, Transform model, bool showCore)
        {
            mission = manager;
            flames = flameParticles;
            smoke = smokeParticles;
            glow = light;
            core = model;
            this.showCore = showCore;
            coreScale = core.localScale;
            smokeBase = smoke.emission.rateOverTime.constant;
            flameBase = flames.emission.rateOverTime.constant;
            lightBase = glow.intensity;
        }

        public void CreateCover(Vector3 center, Material foam)
        {
            coverPatches = new GameObject[9];
            coverage = new float[9];
            for (int i = 0; i < coverPatches.Length; i++)
            {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                patch.name = "Участок пенного покрытия";
                patch.layer = WorldLayers.Held;
                Destroy(patch.GetComponent<Collider>());
                patch.transform.SetParent(transform, false);
                patch.transform.position = center + new Vector3((i % 3 - 1) * .29f, -.006f, (i / 3 - 1) * .21f);
                patch.GetComponent<Renderer>().sharedMaterial = foam;
                patch.SetActive(false);
                coverPatches[i] = patch;
            }
        }

        public void ResetFire()
        {
            health = 100f;
            flames.Clear();
            smoke.Clear();
            flames.Play();
            smoke.Play();
            core.localScale = coreScale;
            core.gameObject.SetActive(showCore);
            glow.enabled = true;
        }

        private void Update()
        {
            if (IsExtinguished || !mission.InMission) return;
            float fraction = health / 100f;
            float flicker = Mathf.PerlinNoise(Time.time * 6f, transform.position.x);
            float scale = Mathf.Lerp(.30f, 1f, fraction);
            core.localScale = Vector3.Scale(coreScale, new Vector3(scale, scale * Mathf.Lerp(.91f, 1.08f, flicker), scale));
            var flameEmission = flames.emission;
            flameEmission.rateOverTime = flameBase * fraction;
            var smokeEmission = smoke.emission;
            smokeEmission.rateOverTime = smokeBase * (.65f + 2.0f * mission.SmokeLevel) * Mathf.Max(.24f, fraction);
            glow.intensity = lightBase * fraction * Mathf.Lerp(.71f, 1.22f, flicker);
        }

        public void ApplyExtinguisher(EquipmentCard card, Vector3 hit, float seconds)
        {
            if (IsExtinguished) return;
            if (coverPatches != null && card.effect == "foam")
                ApplyFoam(hit, seconds);
            else
                UpdateHealth(Mathf.Max(0f, health - seconds * 32f));
        }

        private void ApplyFoam(Vector3 hit, float seconds)
        {
            Vector3 center = coverPatches[4].transform.position;
            // Aim rays strike the top or face of the inspection volume. Project onto the liquid at floor height.
            Vector3 projected = new Vector3(hit.x, center.y, hit.z);
            float total = 0f;
            for (int i = 0; i < coverage.Length; i++)
            {
                var patch = coverPatches[i];
                float distance = (patch.transform.position - projected).magnitude;
                if (distance < .41f)
                {
                    coverage[i] = Mathf.Clamp01(coverage[i] + seconds * Mathf.Lerp(.24f, 1.75f, 1f - distance / .41f));
                    patch.SetActive(true);
                    patch.transform.localScale = new Vector3(.41f, .027f, .30f) * Mathf.Sqrt(coverage[i]);
                }
                total += coverage[i];
            }
            UpdateHealth(Mathf.Min(health, Mathf.Max(0f, 100f * (1f - total / (coverage.Length * .88f)))));
        }

        private void UpdateHealth(float remaining)
        {
            health = remaining;
            mission.SetFireProgress(1f - health / 100f);
            if (!IsExtinguished) return;
            flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            core.gameObject.SetActive(false);
            glow.enabled = false;
            mission.OnFireExtinguished();
        }
    }
}

