using System;
using System.Collections.Generic;
using System.Linq;
using FirefighterVR.Core;
using FirefighterVR.Fire;
using FirefighterVR.Interactions;
using FirefighterVR.Player;
using FirefighterVR.UI;
using FirefighterVR.Victim;
using UnityEngine;

namespace FirefighterVR.Environment
{
    internal sealed class CalloutLevel : MonoBehaviour
    {
        private static readonly string[] StockSlots = { "Equipment_ext", "Equipment_agent_placeholder_1", "Equipment_agent_placeholder_2" };
        private readonly List<FireExtinguisher> items = new List<FireExtinguisher>();
        private readonly List<ParticleSystem> corridorSmoke = new List<ParticleSystem>();
        private MissionManager mission;
        private VRPlayerRig rig;
        private SafeZoneArea assembly;
        private Transform partner;
        private ResponderVisual partnerVisual;
        private Vector3 approach, entry, standby, regroup;
        private Renderer[] meshes;
        private Transform resident;
        private DispatchAudio sound;
        private float flank = -3.48f;
        private bool active, entered, returning, hidden, warned;
        private float lastDepth;
        private AudioClip decoyClip;

        public void Build(CalloutAssets assets, MissionScenario scenario, MissionManager manager, VRPlayerRig player,
            StationInterface station, ApartmentLayout effects, LatestLayout apartment, bool start)
        {
            mission = manager;
            rig = player;
            active = start;
            LayoutData layout = apartment.Select((int)scenario.Kind, start);
            Vector3 spawn = LayoutData.Coordinates(layout.points.spawn);
            Vector3 forward = LayoutData.Coordinates(layout.points.spawn_forward_blender);
            Vector3 safe = LayoutData.Coordinates(layout.points.safe_zone);
            var escortRoute = layout.route.Skip(1).Select(p => LayoutData.Coordinates(p.position)).ToArray();

            approach = new Vector3(spawn.x, 0f, .67f);
            entry = new Vector3(spawn.x, 0f, -.52f);
            regroup = safe + new Vector3(-.69f, 0f, .42f);
            assembly = Node("Точка сбора", safe).gameObject.AddComponent<SafeZoneArea>();
            rig.ConfigureSpawn(spawn + Vector3.up * .035f, Quaternion.LookRotation(forward));
            partner = Node("Напарник", layout.Position("Partner_NPC"));
            partner.rotation = Quaternion.LookRotation(spawn - partner.position);
            partnerVisual = new ResponderVisual(Instantiate(apartment.Firefighter, partner).transform);
            standby = partner.position;
            foreach (var body in partner.GetComponentsInChildren<Collider>(true)) body.enabled = false;
            meshes = partner.GetComponentsInChildren<Renderer>(true);
            if (!start) return;
            sound = manager.GetComponent<DispatchAudio>();
            sound.Begin(transform, partner, assembly.transform);

            if (scenario.rescue) BuildVictim(apartment.Resident, LayoutData.Coordinates(layout.points.victim), escortRoute);
            BuildEquipment(assets, scenario, layout, station, effects, apartment);
            BuildIncident(scenario, layout, effects);
            if (scenario.Kind == ScenarioKind.Withdrawal)
                Target("Проверить выданный комплект", layout.Position("Equipment_agent_placeholder_1") + Vector3.up * .98f,
                    new Vector3(.65f, .37f, .97f), station.ShowLoadout);
            if (scenario.Kind == ScenarioKind.Electrical)
                AddDecoy(apartment.DecoyPosition);
            mission.ReplacementIssued += Replace;
        }

        private void BuildVictim(GameObject model, Vector3 position, Vector3[] route)
        {
            var person = Node("Пострадавший", position);
            resident = person;
            sound.Victim(person);
            person.gameObject.AddComponent<CapsuleCollider>().radius = .31f;
            var visual = new ResponderVisual(Instantiate(model, person).transform);
            var npc = person.gameObject.AddComponent<VictimNPC>();
            npc.Configure(mission, assembly, rig.HeadCamera.transform, visual, person.gameObject.AddComponent<WorldTarget>());
            npc.ResetToInitialState(position, route);
        }

        private void BuildEquipment(CalloutAssets assets, MissionScenario scenario, LayoutData layout,
            StationInterface station, ApartmentLayout effects, LatestLayout apartment)
        {
            var kit = scenario.Loadout;
            for (int slot = 0; slot < kit.Count; slot++)
            {
                var card = kit[slot];
                int index = card.effect == "water" ? 0 : card.effect == "powder" ? 1 : 2;
                var root = Node(card.title, layout.Position(StockSlots[slot]));
                root.rotation = Quaternion.Euler(0f, -90f, 0f);
                var visual = Instantiate(apartment.Extinguisher(index), root).transform;
                var shape = root.gameObject.AddComponent<BoxCollider>();
                shape.center = new Vector3(-.008f, .39f, 0f);
                shape.size = new Vector3(.29f, .80f, .29f);
                var item = root.gameObject.AddComponent<FireExtinguisher>();
                item.SetGripOffset(-visual.Find("Grip").localPosition);
                var stream = Instantiate(assets.streams[index], transform);
                stream.SetActive(false);
                item.Configure(card, mission, effects.MakeSpray(transform, index), visual.Find("Muzzle"), visual.Find("Pin"),
                    stream.transform, visual.Find("Lever"), station.ShowApplication);
                items.Add(item);
                sound.Equipment(item);
            }
        }

        private void BuildIncident(MissionScenario scenario, LayoutData layout, ApartmentLayout effects)
        {
            bool wood = scenario.Kind == ScenarioKind.Furniture;
            bool spill = scenario.Kind == ScenarioKind.Spill;
            Vector3 source = LayoutData.Coordinates(layout.points.fire);
            Vector3 inspection = wood ? source + Vector3.up * .16f
                : spill ? source + Vector3.up * .23f : LayoutData.Coordinates(layout.points.electrical_panel) + new Vector3(0f, .31f, .08f);
            Vector3 size = wood ? new Vector3(1.36f, .52f, .83f)
                : spill ? new Vector3(1.54f, .45f, 1.19f) : new Vector3(.68f, .84f, .36f);
            string label = wood ? "Осмотреть горящий стол" : spill ? "Осмотреть разлив" : "Осмотреть электрощит";
            var obj = Target(label, inspection, size, mission.InspectFire);
            var fire = obj.AddComponent<FireSource>();
            var light = Node("Свет пламени", source + Vector3.up * .39f).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = spill ? 3.25f : 2.75f;
            light.intensity = spill ? 1.95f : 1.85f;
            light.color = new Color(1f, .46f, .20f);
            var particles = effects.MakeIncidentParticles(obj.transform, source, spill || wood, true);
            fire.Configure(mission, particles.flames, particles.smoke, light, Node("Основание эффекта", source), false);
            if (spill) fire.CreateCover(source, effects.FoamMaterial);
            fire.ResetFire();
            sound.Incident(light.transform, !wood && !spill);

            if (scenario.Kind == ScenarioKind.Withdrawal)
            {
                for (int i = 0; i < 3; i++)
                    corridorSmoke.Add(effects.MakeHallSmoke(transform, new Vector3(-2.8f - 2.25f * i, 1.48f, -1.28f)));
            }
        }

        private GameObject Target(string label, Vector3 center, Vector3 size, Action interact)
        {
            var obj = Node(label, center).gameObject;
            var shape = obj.AddComponent<BoxCollider>();
            shape.size = size;
            shape.isTrigger = true;
            obj.AddComponent<WorldTarget>().Bind(label, interact);
            return obj;
        }

        private void AddDecoy(Vector3 position)
        {
            var receiver = Target("Осмотреть работающий телевизор", position, new Vector3(1.14f, .67f, .42f), mission.InspectDecoy);
            const int sampleRate = 22050;
            var signal = new float[sampleRate * 3];
            var noise = new System.Random(204);
            for (int i = 0; i < signal.Length; i++)
            {
                float time = i / (float)sampleRate;
                float pulse = .3f + .3f * Mathf.Sin(time * Mathf.PI * 4f);
                signal[i] = pulse * (.18f * Mathf.Sin(time * Mathf.PI * 2f * (time < 1.5f ? 294f : 349f))
                    + .16f * ((float)noise.NextDouble() - .5f));
            }
            decoyClip = AudioClip.Create("Телевизор · сигнал", signal.Length, 1, sampleRate, false);
            decoyClip.SetData(signal, 0);
            var audio = sound.Track(receiver.transform, .56f);
            audio.clip = decoyClip;
            audio.spatialBlend = 1f;
            audio.minDistance = .55f;
            audio.maxDistance = 4f;
            audio.loop = true;
            audio.Play();
        }

        private void LateUpdate()
        {
            if (!active || !mission.InMission) return;
            Vector3 player = rig.transform.position;
            bool landing = player.z > .11f && player.z < 4f && player.x > -4f && player.x < 0f
                && Mathf.Abs(player.y) < .5f;
            bool regrouping = mission.MustReturn || mission.EscortingToAssembly;
            if (mission.MustReturn && !returning)
            {
                returning = true;
                lastDepth = player.z;
            }
            if (regrouping || player.z > .38f) entered = false;
            else if (!entered && !mission.CommandPending && player.z < -.95f)
            {
                entered = true;
                sound.Follow();
            }
            MovePartner(player, regrouping);
            mission.UpdateAssembly(assembly.Contains(player), assembly.Contains(partner.position), landing);
            if (mission.Withdrawing && !mission.CommandPending && !warned && player.z < lastDepth - .72f)
            {
                warned = true;
                mission.Notify("Напарник зовёт к выходу. Точка сбора на лестничной площадке.");
            }
            if (returning) lastDepth = Mathf.Max(lastDepth, player.z);
            foreach (var smoke in corridorSmoke)
                if (mission.Withdrawing && !smoke.isPlaying) smoke.Play();
            float targetFog = .011f + (player.z < -.05f ? mission.SmokeLevel * .17f : 0f);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetFog, Time.deltaTime * 2.4f);
        }

        // The same apartment shell is used by all four calls. Only cross the wall
        // between the two door waypoints, including on an abrupt reversal.
        private void MovePartner(Vector3 player, bool regrouping)
        {
            Vector3 position = partner.position;
            Vector3 goal;
            if (entered)
            {
                if (position.z > .67f + .05f || position.z > 0f && Mathf.Abs(position.x - approach.x) > .05f)
                    goal = approach;
                else if (position.z > entry.z + .05f) goal = entry;
                else
                {
                    // Trail the player on the wall opposite the rooms. Keep a
                    // gap at the entrance and move aside if the player doubles back.
                    float target = Mathf.Clamp(player.x + 1.65f, -10.3f, -3.48f);
                    if (Mathf.Abs(target - player.x) < 1.15f && player.z > -1.65f)
                        target = player.x - 1.55f;
                    if (Mathf.Abs(target - flank) > .42f) flank = target;
                    goal = new Vector3(flank, 0f, entry.z);
                }
            }
            else if (position.z < 0f && Mathf.Abs(position.x - entry.x) > .05f) goal = entry;
            else if (position.z < approach.z - .05f) goal = approach;
            else goal = regrouping ? regroup : standby;

            bool moving = !VictimNPC.WalkTo(partner, goal, regrouping ? 2.45f : 1.95f);
            if (!moving)
            {
                Vector3 look = player - partner.position;
                look.y = 0f;
                if (look.sqrMagnitude > .04f)
                    partner.rotation = Quaternion.Slerp(partner.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5f);
            }
            partnerVisual.Pose(false, moving);
            var head = rig.HeadCamera.transform;
            Vector3 offset = partner.position - head.position;
            offset.y = 0f;
            bool hide = offset.sqrMagnitude < (hidden ? 1.44f : 1.05f)
                || moving && InWay(new Ray(head.position, head.forward))
                || BlocksInteraction(rig.LeftHand) || BlocksInteraction(rig.RightHand)
                || resident && (resident.position - partner.position).sqrMagnitude < .58f;
            if (hide == hidden) return;
            hidden = hide;
            foreach (var mesh in meshes) mesh.forceRenderingOff = hidden;
        }

        private bool BlocksInteraction(HandController hand)
        {
            Ray ray = hand.AimRay;
            if (!InWay(ray)) return false;
            if (hand.IsHoldingItem) return true;
            return Physics.Raycast(ray, out var hit, 2.8f, WorldLayers.AimMask, QueryTriggerInteraction.Collide)
                && (hit.collider.GetComponentInParent<WorldTarget>() != null
                    || hit.collider.GetComponentInParent<XRGrabbableItem>() != null);
        }

        private bool InWay(Ray ray)
        {
            Vector3 delta = partner.position - ray.origin;
            var direction = ray.direction;
            direction.y = 0f;
            float distance = Vector3.Dot(delta, direction) / Mathf.Max(.001f, direction.sqrMagnitude);
            if (distance <= 0f || distance > 5f) return false;
            Vector3 hit = ray.GetPoint(distance) - partner.position;
            return hit.y > -.1f && hit.y < 2.06f && hit.x * hit.x + hit.z * hit.z < (hidden ? .29f : .19f);
        }

        private void Replace(EquipmentCard card)
        {
            foreach (var item in items)
                if (item.Card == card) item.Replace();
        }

        private void OnDestroy()
        {
            if (mission != null) mission.ReplacementIssued -= Replace;
            if (decoyClip != null) Destroy(decoyClip);
        }

        private Transform Node(string label, Vector3 point)
        {
            var obj = new GameObject(label).transform;
            obj.SetParent(transform, false);
            obj.position = point;
            return obj;
        }
    }
}

