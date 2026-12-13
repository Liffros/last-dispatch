using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using FirefighterVR.Core;
using FirefighterVR.Interactions;
using FirefighterVR.Player;

namespace FirefighterVR.UI
{
    public sealed partial class StationInterface : MonoBehaviour
    {
        private enum Screen { None, Main, Select, Mode, Briefing, Radio, Incident, Facts, Decision, Equipment, Apply, Mistake, Pause, Controls, Results }
        private static readonly Color Ink = new Color32(12, 22, 31, 249);
        private static readonly Color Surface = new Color32(19, 35, 47, 255);
        private static readonly Color Cell = new Color32(32, 52, 68, 255);
        private static readonly Color Line = new Color32(61, 87, 103, 255);
        private static readonly Color White = new Color32(241, 245, 248, 255);
        private static readonly Color Muted = new Color32(182, 198, 212, 255);
        private static readonly Color Amber = new Color32(255, 173, 88, 255);
        private static readonly Color Mint = new Color32(121, 223, 205, 255);
        private static readonly Color Error = new Color32(255, 133, 133, 255);
        private const int Width = 960;
        private const int Height = 586;
        private const int Inset = 36;

        private readonly List<Button> buttons = new List<Button>();
        private MissionManager mission;
        private FirefighterVR.Environment.DispatchAudio sound;
        private VRPlayerRig rig;
        private TMP_FontAsset font;
        private DispatchUIArt art;
        private bool xr;
        private Screen screen;
        private Screen controlsReturn;
        private Canvas canvas;
        private RectTransform content;
        private Button primaryButton;
        private LineRenderer pointer;
        private MissionMode selectedMode;
        private ScenarioKind selectedScenario;
        private EquipmentCard currentCard;
        private int journalPage;
        private string displayedRadio;
        private string displayedGoal;
        private int displayedOptions;
        private Sprite rounded, buttonDefault, buttonFocus, buttonDisabled;
        private Texture2D panelTexture;

        public bool HasPanel => screen != Screen.None;
        private bool vrStartupFailed;

        public void Configure(MissionManager manager, VRPlayerRig player, TMP_FontAsset typeface, LineRenderer line, DispatchUIArt artwork)
        {
            mission = manager;
            sound = manager.GetComponent<FirefighterVR.Environment.DispatchAudio>();
            rig = player;
            font = typeface;
            pointer = line;
            art = artwork;
            CreatePanelSprite();
            buttonDefault = ButtonSprite(art.ButtonDefault);
            buttonFocus = ButtonSprite(art.ButtonFocus);
            buttonDisabled = ButtonSprite(art.ButtonDisabled);

            var input = new GameObject("Интерфейс ввода", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            canvas = MakeCanvas("Панель сеанса", transform, 20);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            BuildDesktopHUD();
            BuildWristHUD();

            mission.AttemptStarted += () => Show(Screen.None);
            mission.IncidentObserved += () => Show(Screen.Incident);
            mission.TrainingError += reason => { mistake = reason; Show(Screen.Mistake); };
            mission.AttemptEnded += () =>
            {
                journalPage = -1;
                Show(Screen.Results);
            };
            mission.MenuOpened += () => Show(Screen.Main);
            ConfigureView(false);
            Show(Screen.Main);
        }

        public void ConfigureView(bool isXR)
        {
            xr = isXR;
            canvas.renderMode = xr ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = xr ? rig.HeadCamera : null;
            canvas.GetComponent<CanvasScaler>().enabled = !xr;
            if (!xr) pointer.enabled = false;
            if (HasPanel)
            {
                if (xr) PlacePanel();
                Rebuild();
            }
            SyncCursor();
        }

        internal void ShowVRStartupError()
        {
            vrStartupFailed = true;
            if (screen == Screen.Main) Rebuild();
        }

        internal void RecenterVRPanel()
        {
            if (xr && HasPanel) PlacePanel();
        }

        private void Update()
        {
            if (mission == null) return;
            if (screen == Screen.Radio && (displayedRadio != mission.RadioMessage || displayedGoal != mission.Goal
                || displayedOptions != AvailableRadio()))
                Rebuild();
            UpdateHUD();
        }

        public void ToggleRadio()
        {
            if (!mission.InMission || IsPaused()) return;
            Show(screen == Screen.Radio ? Screen.None : Screen.Radio);
        }

        public void ToggleEquipment()
        {
            if (!mission.InMission || IsPaused()) return;
            mission.InspectKit();
            if (screen == Screen.Equipment)
                Show(Screen.None);
            else
                ShowEquipment(HeldCard() ?? mission.Scenario.Loadout[0]);
        }

        public void ShowEquipment(EquipmentCard card)
        {
            currentCard = card;
            Show(Screen.Equipment);
        }

        private FireExtinguisher HeldItem() => rig.RightHand.HeldItem as FireExtinguisher ?? rig.LeftHand.HeldItem as FireExtinguisher;

        private EquipmentCard HeldCard() => HeldItem()?.Card;

        public void ConfirmPrimary()
        {
            if (!HasPanel) return;
            if (screen == Screen.Radio && AvailableRadio() != 0)
            {
                RadioAction choice = FirstRadioAction();
                if ((AvailableRadio() & (AvailableRadio() - 1)) == 0) SendRadio(choice);
                return;
            }
            if (primaryButton != null && primaryButton.interactable)
                primaryButton.onClick.Invoke();
        }

        public void Back()
        {
            switch (screen)
            {
                case Screen.Main: return;
                case Screen.Select: Show(Screen.Main); return;
                case Screen.Mode: Show(Screen.Select); return;
                case Screen.Briefing: Show(Screen.Mode); return;
                case Screen.Apply:
                case Screen.Mistake:
                case Screen.Incident:
                case Screen.Facts: Show(Screen.None); return;
                case Screen.Decision: Show(Screen.Radio); return;
                case Screen.Controls: Show(controlsReturn); return;
                case Screen.Pause: Show(Screen.None); return;
                case Screen.Results: mission.OpenMenu(); return;
                case Screen.None:
                case Screen.Radio:
                case Screen.Equipment: Show(Screen.Pause); return;
            }
        }

        private void OpenControls()
        {
            controlsReturn = screen;
            Show(Screen.Controls);
        }

        private bool IsPaused() => screen == Screen.Pause || (screen == Screen.Controls && controlsReturn == Screen.Pause);

        private void Show(Screen next)
        {
            screen = next;
            sound.Briefing = next == Screen.Briefing;
            Time.timeScale = mission.InMission && IsPaused() ? 0f : 1f;
            rig.StopEquipment();
            canvas.gameObject.SetActive(HasPanel);
            if (HasPanel)
            {
                if (xr) PlacePanel();
                Rebuild();
            }
            UpdateHUD();
            SyncCursor();
        }

        public void SyncCursor()
        {
            bool locked = !xr && !HasPanel;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !xr && !locked;
        }

        private void PlacePanel()
        {
            Transform head = rig.HeadCamera.transform;
            Vector3 direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < .1f) direction = rig.transform.forward;
            Vector3 origin = head.position - Vector3.up * .04f;
            float distance = 1.34f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, distance + .06f, WorldLayers.AimMask, QueryTriggerInteraction.Ignore))
                distance = Mathf.Clamp(hit.distance - .055f, .38f, distance);
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(1280, 720);
            rect.SetPositionAndRotation(origin + direction * distance, Quaternion.LookRotation(direction));
            rect.localScale = Vector3.one * (distance * .00104f);
        }

        private Button HitButton(Ray ray, out Vector3 endpoint)
        {
            endpoint = ray.GetPoint(2.8f);
            if (!HasPanel || content == null) return null;
            var plane = new Plane(content.forward, content.position);
            if (!plane.Raycast(ray, out float enter) || enter > 6f) return null;
            endpoint = ray.GetPoint(enter);
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                if (button.interactable && rect.rect.Contains(rect.InverseTransformPoint(endpoint)))
                    return button;
            }
            return null;
        }

        public void SelectWithRay(Ray ray) => HitButton(ray, out _)?.onClick.Invoke();

        public void UpdatePointer(HandController hand)
        {
            pointer.enabled = xr && hand.gameObject.activeSelf;
            if (!pointer.enabled) return;
            var ray = hand.AimRay;
            var selected = HitButton(ray, out Vector3 end);
            if (!HasPanel && Physics.Raycast(ray, out RaycastHit hit, 2.8f, WorldLayers.AimMask, QueryTriggerInteraction.Collide))
                end = hit.point;
            pointer.SetPosition(0, ray.origin);
            pointer.SetPosition(1, end);
            foreach (var button in buttons)
                button.targetGraphic.canvasRenderer.SetColor(button == selected ? new Color(.78f, .91f, 1f) : Color.white);
        }

        private void Rebuild()
        {
            foreach (Transform child in canvas.transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            buttons.Clear();
            primaryButton = null;

            if (!xr && (screen == Screen.Select || screen == Screen.Mode || screen == Screen.Briefing
                || screen == Screen.Controls && controlsReturn == Screen.Main))
            {
                var background = Picture(canvas.transform, "Фон меню", art.MenuBackground, 0, 0, 1280, 720);
                Fill(background.rectTransform);
                var aspect = background.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio = art.MenuBackground.width / (float)art.MenuBackground.height;
            }
            if (screen != Screen.Main && !xr)
            {
                var scrim = Rect(canvas.transform, "Затемнение", 0, 0, 0, 0, new Color32(4, 10, 17, 177));
                Fill(scrim);
            }

            if (screen == Screen.Main)
            {
                BuildMain();
                return;
            }

            content = Panel(canvas.transform, "Панель", -Width / 2, -Height / 2, Width, Height,
                Ink, new Vector2(.5f, .5f));
            switch (screen)
            {
                case Screen.Select: BuildSelect(); break;
                case Screen.Mode: BuildMode(); break;
                case Screen.Incident: BuildIncident(false); break;
                case Screen.Facts: BuildIncident(true); break;
                case Screen.Apply: BuildApply(); break;
                case Screen.Mistake: BuildMistake(); break;
                case Screen.Briefing: BuildBriefing(); break;
                case Screen.Radio: BuildRadio(); break;
                case Screen.Decision: BuildDecision(); break;
                case Screen.Equipment: BuildEquipment(); break;
                case Screen.Pause: BuildPause(); break;
                case Screen.Controls: BuildControls(); break;
                case Screen.Results: BuildResults(); break;
            }
        }

        private RectTransform ButtonAt(string title, int x, int y, int w, int h, Action action, bool primary = false,
            bool selected = false, bool available = true, bool left = false)
        {
            Color color = primary ? Amber : selected ? new Color32(38, 70, 78, 255) : Cell;
            var rect = Panel(content, title, x, y, w, h, color);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = available;
            if (h <= 86 && !selected && buttonDefault != null)
            {
                image.sprite = available ? (primary ? buttonFocus : buttonDefault) : buttonDisabled;
                image.color = Color.white;
            }
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var stateColors = button.colors;
            stateColors.highlightedColor = new Color(.81f, .91f, 1f);
            stateColors.pressedColor = new Color(.69f, .78f, .89f);
            stateColors.fadeDuration = .08f;
            button.colors = stateColors;
            button.onClick.AddListener(() => { sound.Click(); action(); });
            TextAt(rect, title, 14, 2, w - 28, h - 4, 18, primary ? Ink : selected ? Mint : White, true,
                left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            buttons.Add(button);
            if (primary) primaryButton = button;
            return rect;
        }

        private static Canvas MakeCanvas(string name, Transform parent, int order)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            obj.transform.SetParent(parent, false);
            var result = obj.GetComponent<Canvas>();
            result.renderMode = RenderMode.ScreenSpaceOverlay;
            result.sortingOrder = order;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return result;
        }

        private void CreatePanelSprite()
        {
            const int size = 48;
            const int corner = 12;
            panelTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            panelTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(corner - x - .5f, x + .5f - (size - corner), 0f);
                    float dy = Mathf.Max(corner - y - .5f, y + .5f - (size - corner), 0f);
                    float a = Mathf.Clamp01(corner - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            panelTexture.SetPixels32(pixels);
            panelTexture.Apply();
            rounded = Sprite.Create(panelTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect, Vector4.one * corner);
        }

        private static Sprite ButtonSprite(Texture2D texture) => texture == null ? null
            : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f),
                200f, 0, SpriteMeshType.FullRect, new Vector4(22f, 19f, 22f, 19f));

        private void OnDestroy()
        {
            if (IsPaused()) Time.timeScale = 1f;
            if (rounded != null) Destroy(rounded);
            Destroy(buttonDefault);
            Destroy(buttonFocus);
            Destroy(buttonDisabled);
            if (panelTexture != null) Destroy(panelTexture);
        }

        private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color,
            Vector2? anchor = null)
        {
            var rect = Rect(parent, name, x, y, w, h, color, anchor);
            var image = rect.GetComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            return rect;
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h, Color color,
            Vector2? anchor = null)
        {
            var rect = Element(parent, name, x, y, w, h, anchor);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RawImage Picture(Transform parent, string name, Texture2D texture, float x, float y, float w, float h)
        {
            var rect = Element(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            image.enabled = texture != null;
            return image;
        }

        private TMP_Text TextAt(Transform parent, string value, float x, float y, float w, float h, int size, Color color,
            bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var rect = Element(parent, "Текст", x, y, w, h);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(12, size - 6);
            text.fontSizeMax = size;
            text.alignment = alignment switch
            {
                TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                _ => TextAlignmentOptions.Left
            };
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.raycastTarget = false;
            text.richText = false;
            return text;
        }

        private static RectTransform Element(Transform parent, string name, float x, float y, float w, float h,
            Vector2? anchor = null)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor ?? new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
