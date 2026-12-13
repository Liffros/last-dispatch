using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XR;
using UnityEngine.Scripting;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace FirefighterVR.Player
{
#if UNITY_EDITOR
    [UnityEditor.XR.OpenXR.Features.OpenXRFeature(
        UiName = "PICO 4, 4 Ultra and Neo3 Controllers",
        BuildTargetGroups = new[] { UnityEditor.BuildTargetGroup.Standalone },
        Company = "Last Dispatch",
        Desc = "OpenXR bindings for PICO controllers on PC.",
        OpenxrExtensionStrings = StandardExtension + " " + UltraExtension,
        Version = "1.0.0",
        Category = UnityEditor.XR.OpenXR.Features.FeatureCategory.Interaction,
        FeatureId = "com.lastdispatch.openxr.input.pico")]
#endif
    public sealed class PicoControllerProfile : OpenXRInteractionFeature
    {
        private const string StandardExtension = "XR_BD_controller_interaction";
        private const string UltraExtension = "XR_BD_ultra_controller_interaction";

        [Preserve, InputControlLayout(displayName = "PICO Controller (OpenXR)",
            commonUsages = new[] { "LeftHand", "RightHand" })]
        public sealed class PicoController : XRController
        {
            // Share the live OpenXR pose data instead of assuming byte offsets in a driver layout.
            [Preserve, InputControl(layout = "Pose", usage = "Device", alias = "gripPose")]
            [InputControl(name = "isTracked", layout = "Button", useStateFrom = "devicePose/isTracked")]
            [InputControl(name = "trackingState", layout = "Integer", useStateFrom = "devicePose/trackingState")]
            [InputControl(name = "devicePosition", layout = "Vector3", useStateFrom = "devicePose/position")]
            [InputControl(name = "deviceRotation", layout = "Quaternion", useStateFrom = "devicePose/rotation")]
            public InputControl devicePose => GetChildControl("devicePose");

            [Preserve, InputControl(layout = "Pose", usage = "Pointer", alias = "aimPose")]
            [InputControl(name = "pointerPosition", layout = "Vector3", useStateFrom = "pointer/position")]
            [InputControl(name = "pointerRotation", layout = "Quaternion", useStateFrom = "pointer/rotation")]
            public InputControl pointer => GetChildControl("pointer");

            [Preserve, InputControl(usage = "Primary2DAxis", alias = "primary2DAxis")]
            public StickControl thumbstick => GetChildControl<StickControl>("thumbstick");
            [Preserve, InputControl(usage = "Primary2DAxisClick", alias = "primary2DAxisClick")]
            public ButtonControl thumbstickClicked => GetChildControl<ButtonControl>("thumbstickClicked");
            [Preserve, InputControl(usage = "Trigger")]
            public AxisControl trigger => GetChildControl<AxisControl>("trigger");
            [Preserve, InputControl(usage = "TriggerButton", alias = "triggerButton")]
            public ButtonControl triggerPressed => GetChildControl<ButtonControl>("triggerPressed");
            [Preserve, InputControl(usage = "Grip")]
            public AxisControl grip => GetChildControl<AxisControl>("grip");
            [Preserve, InputControl(usage = "GripButton", alias = "gripButton")]
            public ButtonControl gripPressed => GetChildControl<ButtonControl>("gripPressed");
            [Preserve, InputControl(usage = "PrimaryButton")]
            public ButtonControl primaryButton => GetChildControl<ButtonControl>("primaryButton");
            [Preserve, InputControl(usage = "SecondaryButton")]
            public ButtonControl secondaryButton => GetChildControl<ButtonControl>("secondaryButton");
        }

        protected override string GetDeviceLayoutName() => nameof(PicoController);

        protected override void RegisterDeviceLayout()
        {
            InputSystem.RegisterLayout<PicoController>(matches: new InputDeviceMatcher()
                .WithInterface(XRUtilities.InterfaceMatchAnyVersion)
                .WithProduct(@"^PICO (4|4 Ultra|Neo3) Controller OpenXR$"));
        }

        protected override void UnregisterDeviceLayout() => InputSystem.RemoveLayout(nameof(PicoController));

        protected override void RegisterActionMapsWithRuntime()
        {
            // SteamVR can expose a compatibility profile instead of the native PICO extensions.
            if (OpenXRRuntime.IsExtensionEnabled(StandardExtension))
            {
                AddActionMap(CreateMap("4", "pico4_controller"));
                AddActionMap(CreateMap("Neo3", "pico_neo3_controller"));
            }
            if (OpenXRRuntime.IsExtensionEnabled(UltraExtension))
                AddActionMap(CreateMap("4 Ultra", "pico_ultra_controller_bd"));
        }

        private static ActionMapConfig CreateMap(string model, string profile)
        {
            const InputDeviceCharacteristics handheld = InputDeviceCharacteristics.Controller
                | InputDeviceCharacteristics.HeldInHand | InputDeviceCharacteristics.TrackedDevice;
            return new ActionMapConfig
            {
                name = profile,
                localizedName = $"PICO {model} Controller OpenXR",
                manufacturer = "PICO",
                serialNumber = "",
                desiredInteractionProfile = "/interaction_profiles/bytedance/" + profile,
                deviceInfos = new List<DeviceConfig>
                {
                    new DeviceConfig { userPath = UserPaths.leftHand, characteristics = handheld | InputDeviceCharacteristics.Left },
                    new DeviceConfig { userPath = UserPaths.rightHand, characteristics = handheld | InputDeviceCharacteristics.Right }
                },
                actions = new List<ActionConfig>
                {
                    Action("devicePose", ActionType.Pose, "Device", "grip/pose"),
                    Action("pointer", ActionType.Pose, "Pointer", "aim/pose"),
                    Action("thumbstick", ActionType.Axis2D, "Primary2DAxis", "thumbstick"),
                    Action("thumbstickClicked", ActionType.Binary, "Primary2DAxisClick", "thumbstick/click"),
                    Action("trigger", ActionType.Axis1D, "Trigger", "trigger/value"),
                    Action("triggerPressed", ActionType.Binary, "TriggerButton", "trigger/click"),
                    Action("grip", ActionType.Axis1D, "Grip", "squeeze/value"),
                    Action("gripPressed", ActionType.Binary, "GripButton", "squeeze/click"),
                    Action("primaryButton", ActionType.Binary, "PrimaryButton", "x/click", "a/click"),
                    Action("secondaryButton", ActionType.Binary, "SecondaryButton", "y/click", "b/click")
                }
            };
        }

        private static ActionConfig Action(string name, ActionType type, string usage, string path, string rightPath = null)
        {
            var bindings = new List<ActionBinding>();
            if (rightPath == null)
                bindings.Add(new ActionBinding { interactionPath = "/input/" + path });
            else
            {
                bindings.Add(new ActionBinding { interactionPath = "/input/" + path, userPaths = new List<string> { UserPaths.leftHand } });
                bindings.Add(new ActionBinding { interactionPath = "/input/" + rightPath, userPaths = new List<string> { UserPaths.rightHand } });
            }
            return new ActionConfig
            {
                name = name,
                localizedName = usage,
                type = type,
                usages = new List<string> { usage },
                bindings = bindings
            };
        }
    }
}
