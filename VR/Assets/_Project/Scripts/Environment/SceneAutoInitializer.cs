using UnityEngine;
using TMPro;
using FirefighterVR.Core;
using FirefighterVR.Interactions;
using FirefighterVR.Player;
using FirefighterVR.UI;

namespace FirefighterVR.Environment
{
    [DefaultExecutionOrder(-100)]
    public sealed class SceneAutoInitializer : MonoBehaviour
    {
        [SerializeField] private ApartmentModels models;
        [SerializeField] private CalloutAssets callout;
        [SerializeField] private LatestLayout latestLayout;
        [SerializeField] private DispatchUIArt interfaceArt;
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private Shader litShader;
        [SerializeField] private Shader unlitShader;
        [SerializeField] private Shader particleShader;

        private MissionManager mission;
        private VRPlayerRig rig;
        private CalloutLevel level;
        private StationInterface station;
        private ApartmentLayout layout;
        private AudioSource radio;
        private AudioClip radioClip;

        private void Awake()
        {
            mission = gameObject.AddComponent<MissionManager>();
            mission.Configure(callout.catalog);
            var apartment = new GameObject("Квартира 04").transform;
            apartment.SetParent(transform, false);
            layout = new ApartmentLayout(apartment, models,
                litShader != null ? litShader : Shader.Find("Universal Render Pipeline/Lit"),
                unlitShader != null ? unlitShader : Shader.Find("Universal Render Pipeline/Unlit"),
                particleShader != null ? particleShader : Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            station = gameObject.AddComponent<StationInterface>();
            rig = CreatePlayer(station);
            mission.AttemptStarted += () => LoadLevel(mission.Scenario, true);
            mission.MenuOpened += () => LoadLevel(mission.Scenarios[0], false);
            CreateRadio();
            LoadLevel(mission.Scenarios[0], false);
            var pointer = layout.Line(layout.Node("Луч взаимодействия", Vector3.zero), layout.Surface(0xFFB45C, true), .003f, .001f);
            station.Configure(mission, rig, uiFont, pointer, interfaceArt);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color32(79, 91, 101, 255);
            RenderSettings.fogDensity = .035f;
        }

        private VRPlayerRig CreatePlayer(StationInterface station)
        {
            var origin = layout.Node("Игрок", Vector3.zero);
            origin.gameObject.layer = WorldLayers.Player;
            origin.tag = "Player";
            var controller = origin.gameObject.AddComponent<CharacterController>();
            controller.radius = .27f;
            controller.skinWidth = .033f;
            controller.stepOffset = .22f;
            controller.minMoveDistance = 0f;
            var space = layout.Node("Пространство отслеживания", Vector3.zero, origin);
            var cameraObject = layout.Node("Камера игрока", Vector3.up * 1.64f, space).gameObject;
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 74f;
            camera.nearClipPlane = .045f;
            camera.farClipPlane = 40f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(15, 25, 35, 255);
            cameraObject.AddComponent<AudioListener>();
            var left = CreateHand(HandType.Left, space, camera);
            var right = CreateHand(HandType.Right, space, camera);
            var player = origin.gameObject.AddComponent<VRPlayerRig>();
            player.Configure(camera, left, right, controller, station);
            return player;
        }

        private HandController CreateHand(HandType type, Transform parent, Camera camera)
        {
            Transform obj = layout.Node(type == HandType.Left ? "Левый контроллер" : "Правый контроллер", Vector3.zero, parent);
            var glove = layout.Controller(obj, type == HandType.Right);
            var hand = obj.gameObject.AddComponent<HandController>();
            hand.Setup(type, camera, glove);
            return hand;
        }

        private void LoadLevel(MissionScenario scenario, bool active)
        {
            rig.StopEquipment();
            rig.LeftHand.TryRelease();
            rig.RightHand.TryRelease();
            if (level != null)
            {
                level.gameObject.SetActive(false);
                Destroy(level.gameObject);
            }
            var root = new GameObject(scenario.id + " · " + scenario.title);
            root.transform.SetParent(transform, false);
            level = root.AddComponent<CalloutLevel>();
            level.Build(callout, scenario, mission, rig, station, layout, latestLayout, active);
            RenderSettings.fogDensity = .011f;
            rig.ResetToSpawn();
            Physics.SyncTransforms();
        }
        private void CreateRadio()
        {
            const int frequency = 22050;
            int count = (int)(frequency * .245f);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / (float)frequency;
                float local = time % .126f;
                float envelope = Mathf.Clamp01(local * 95f) * Mathf.Clamp01((.105f - local) * 62f);
                samples[i] = .19f * envelope * Mathf.Sin(2f * Mathf.PI * (time < .126f ? 750f : 1020f) * time);
            }
            radioClip = AudioClip.Create("Сигнал рации", count, 1, frequency, false);
            radioClip.SetData(samples, 0);
            radio = gameObject.AddComponent<AudioSource>();
            radio.playOnAwake = false;
            radio.spatialBlend = 0f;
            radio.volume = .65f;
            mission.RadioReceived += () => radio.PlayOneShot(radioClip);
        }

        private void OnDestroy()
        {
            if (radioClip != null) Destroy(radioClip);
            layout?.ReleaseAssets();
        }
    }
}
