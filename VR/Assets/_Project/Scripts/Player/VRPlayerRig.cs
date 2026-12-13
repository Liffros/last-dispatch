using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using FirefighterVR.Interactions;
using FirefighterVR.UI;

namespace FirefighterVR.Player
{
    [DefaultExecutionOrder(-50)]
    public sealed class VRPlayerRig : MonoBehaviour
    {
        private Vector3 spawn;
        private Quaternion spawnRotation;
        private CharacterController body;
        private HandController left;
        private HandController right;
        private Camera head;
        private StationInterface ui;
        private bool xr;
        private bool turnLatched;
        private bool recenterRequested = true;
        private Vector3 trackingBase;
        private float pitch;
        private float fall;
        private XRManagerSettings xrManager;

        private struct ControllerButtons
        {
            public bool grip;
            public bool trigger;
            public bool radio;
            public bool card;
            public bool menu;
        }

        private ControllerButtons leftButtons;
        private ControllerButtons rightButtons;

        public Camera HeadCamera => head;
        public HandController LeftHand => left;
        public HandController RightHand => right;
        public bool IsXR => xr;

        public void Configure(Camera camera, HandController leftHand, HandController rightHand,
            CharacterController controller, StationInterface station)
        {
            head = camera;
            left = leftHand;
            right = rightHand;
            body = controller;
            ui = station;
            ResetToSpawn();
        }

        private System.Collections.IEnumerator Start()
        {
            SetDesktop();
            string[] args = System.Environment.GetCommandLineArgs();
            bool vrRequested = Array.IndexOf(args, "--vr") >= 0 || Array.IndexOf(args, "--xr") >= 0;
            if (Array.IndexOf(args, "--desktop") >= 0 || (Application.isBatchMode && !vrRequested))
            {
                Debug.Log("[LastDispatch VR] mode=desktop reason=startup_arguments");
                yield break;
            }

            bool wasRunningInBackground = Application.runInBackground;
            Application.runInBackground = true;
            xrManager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (xrManager != null && xrManager.activeLoader == null)
                yield return xrManager.InitializeLoader();
            if (xrManager == null || xrManager.activeLoader == null)
            {
                Application.runInBackground = wasRunningInBackground;
                ReportVRFailure(vrRequested, "openxr_initialization_failed");
                yield break;
            }

            head.GetUniversalAdditionalCameraData().allowXRRendering = true;
            xrManager.StartSubsystems();

            var displays = new System.Collections.Generic.List<XRDisplaySubsystem>();
            float deadline = Time.realtimeSinceStartup + 10f;
            do
            {
                SubsystemManager.GetSubsystems(displays);
                xr = displays.Exists(display => display.running);
                if (xr) break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
            if (!xr)
            {
                xrManager.StopSubsystems();
                xrManager.DeinitializeLoader();
                xrManager = null;
                head.GetUniversalAdditionalCameraData().allowXRRendering = false;
                Application.runInBackground = wasRunningInBackground;
                ReportVRFailure(vrRequested, "xr_display_start_timeout");
                yield break;
            }

            var inputs = new System.Collections.Generic.List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            foreach (var input in inputs)
                if (input.running) input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            recenterRequested = true;
            left.SetDesktop(false);
            right.SetDesktop(false);
            ui.ConfigureView(true);
            Debug.Log($"[LastDispatch VR] mode=vr runtime={OpenXRRuntime.name}");
        }

        private void ReportVRFailure(bool vrRequested, string reason)
        {
            Debug.LogWarning($"[LastDispatch VR] mode=desktop reason={reason}");
            if (vrRequested || Application.isEditor) ui.ShowVRStartupError();
        }

        private void SetDesktop()
        {
            left.SetDesktop(true);
            right.SetDesktop(true);
            head.GetUniversalAdditionalCameraData().allowXRRendering = false;
            ui.ConfigureView(false);
        }

        private void OnApplicationFocus(bool inFocus)
        {
            if (ui == null || xr) return;
            if (inFocus) ui.SyncCursor();
            else StopEquipment();
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (xrManager == null || xrManager.activeLoader == null) return;
            xrManager.StopSubsystems();
            xrManager.DeinitializeLoader();
        }

        private void Update()
        {
            if (xr) UpdateXR();
            else UpdateDesktop();
        }

        private void UpdateDesktop()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;
            if (kb.rKey.wasPressedThisFrame) ui.ToggleRadio();
            if (kb.tabKey.wasPressedThisFrame) ui.ToggleEquipment();
            if (kb.escapeKey.wasPressedThisFrame)
            {
                ui.Back();
                return;
            }
            if (ui.HasPanel && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                ui.ConfirmPrimary();
                return;
            }
            if (ui.HasPanel)
            {
                Move(Vector2.zero, false);
                return;
            }
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (mouse != null && !captured && Application.isFocused && mouse.leftButton.wasPressedThisFrame)
                ui.SyncCursor();

            if (mouse != null && captured)
            {
                Vector2 look = mouse.delta.ReadValue() * 0.125f;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
                head.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            Vector2 movement = new Vector2(
                (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
                (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
            Move(movement, kb.leftShiftKey.isPressed);
            if (kb.qKey.wasPressedThisFrame) SnapTurn(-45f);
            if (kb.eKey.wasPressedThisFrame) SnapTurn(45f);

            PositionDesktopHands();
            if (kb.fKey.wasPressedThisFrame) Interact(right, true);
            if (kb.gKey.wasPressedThisFrame || (mouse?.rightButton.wasPressedThisFrame ?? false)) right.TryRelease();
            if (mouse?.leftButton.wasPressedThisFrame ?? false) right.TryActivateItem();
            if (mouse?.leftButton.wasReleasedThisFrame ?? false) right.TryDeactivateItem();
        }

        private void PositionDesktopHands()
        {
            Transform view = head.transform;
            left.transform.SetPositionAndRotation(view.TransformPoint(new Vector3(-.31f, -.25f, .48f)), view.rotation);
            right.transform.SetPositionAndRotation(view.TransformPoint(new Vector3(.31f, -.19f, .60f)), view.rotation);
        }

        private void UpdateXR()
        {
            XRHMD hmd = null;
            XRController leftDevice = null;
            XRController rightDevice = null;
            foreach (var device in InputSystem.devices)
            {
                if (device is XRHMD display) hmd = display;
                if (!(device is XRController hand) || !hand.isTracked.isPressed) continue;
                foreach (var usage in hand.usages)
                {
                    if (usage == UnityEngine.InputSystem.CommonUsages.LeftHand) leftDevice = hand;
                    if (usage == UnityEngine.InputSystem.CommonUsages.RightHand) rightDevice = hand;
                }
            }
            if (hmd != null && hmd.isTracked.isPressed)
            {
                Vector3 headPosition = hmd.devicePosition.ReadValue();
                bool recenter = recenterRequested;
                if (recenter)
                {
                    trackingBase = new Vector3(headPosition.x, headPosition.y > 0.7f ? 0f : headPosition.y - 1.65f, headPosition.z);
                    recenterRequested = false;
                }
                head.transform.SetLocalPositionAndRotation(headPosition - trackingBase, hmd.deviceRotation.ReadValue());
                if (recenter) ui.RecenterVRPanel();
            }

            TrackHand(left, leftDevice, ref leftButtons);
            TrackHand(right, rightDevice, ref rightButtons);
            Vector2 movement = ReadStick(leftDevice);
            Vector2 turn = ReadStick(rightDevice);
            if (Mathf.Abs(turn.x) > 0.65f && !turnLatched && !ui.HasPanel) SnapTurn(Mathf.Sign(turn.x) * 45f);
            turnLatched = Mathf.Abs(turn.x) > 0.5f;
            Move(!ui.HasPanel && movement.magnitude > 0.18f ? movement : Vector2.zero, false);
            ui.UpdatePointer(right.gameObject.activeSelf ? right : left);
        }

        private void TrackHand(HandController hand, XRController device, ref ControllerButtons previous)
        {
            if (recenterRequested || device == null)
            {
                hand.TryRelease();
                hand.gameObject.SetActive(false);
                previous = default;
                return;
            }

            hand.gameObject.SetActive(true);
            Vector3 position = device.devicePosition.ReadValue();
            Quaternion rotation = device.deviceRotation.ReadValue();
            hand.transform.SetLocalPositionAndRotation(position - trackingBase, rotation);
            var aimPosition = device.TryGetChildControl<Vector3Control>("pointerPosition")
                ?? device.TryGetChildControl<Vector3Control>("pointer/position");
            var aimRotation = device.TryGetChildControl<QuaternionControl>("pointerRotation")
                ?? device.TryGetChildControl<QuaternionControl>("pointer/rotation");
            Quaternion direction = aimRotation?.ReadValue() ?? rotation;
            bool validAim = Quaternion.Dot(direction, direction) > 0.5f;
            Vector3 origin = validAim && aimPosition != null ? aimPosition.ReadValue() : position;
            hand.SetTrackedAim(origin - trackingBase, validAim ? direction : rotation);

            var current = new ControllerButtons
            {
                grip = Down(device, "gripPressed", "gripButton", "grip"),
                trigger = Down(device, "triggerPressed", "triggerButton", "trigger"),
                radio = ButtonDown(device, "primaryButton", hand.Hand == HandType.Left ? "buttonX" : "buttonA"),
                card = ButtonDown(device, "secondaryButton", hand.Hand == HandType.Left ? "buttonY" : "buttonB"),
                menu = ButtonDown(device, "thumbstickClicked", "primary2DAxisClick")
            };
            if (current.radio && !previous.radio) ui.ToggleRadio();
            if (current.card && !previous.card) ui.ToggleEquipment();
            if (current.menu && !previous.menu) ui.Back();

            if (!current.grip && previous.grip) hand.TryRelease();
            if (!current.trigger && previous.trigger) hand.TryDeactivateItem();
            if (ui.HasPanel)
            {
                if (current.trigger && !previous.trigger) ui.SelectWithRay(hand.AimRay);
            }
            else
            {
                if (current.grip && !previous.grip && !hand.TryGrab()) Interact(hand, true);
                if (current.trigger && !previous.trigger)
                {
                    if (hand.IsHoldingItem) hand.TryActivateItem();
                    else Interact(hand, false);
                }
            }
            previous = current;
        }

        // Some PC streaming drivers use Unity XR usage names instead of OpenXR control names.
        private static Vector2 ReadStick(XRController device)
        {
            if (device == null) return Vector2.zero;
            var stick = device.TryGetChildControl("thumbstick") as Vector2Control
                ?? device.TryGetChildControl("primary2DAxis") as Vector2Control;
            return stick?.ReadValue() ?? Vector2.zero;
        }

        private static bool ButtonDown(XRController device, string buttonPath, string alternatePath)
        {
            var button = device.TryGetChildControl(buttonPath) as ButtonControl
                ?? device.TryGetChildControl(alternatePath) as ButtonControl;
            return button != null && button.isPressed;
        }

        private static bool Down(XRController device, string buttonPath, string alternatePath, string axisPath)
        {
            return ButtonDown(device, buttonPath, alternatePath)
                || (device.TryGetChildControl(axisPath) as AxisControl)?.ReadValue() > 0.65f;
        }

        public void Interact(HandController hand, bool grab)
        {
            if (!Physics.Raycast(hand.AimRay, out RaycastHit hit, 2.8f, WorldLayers.AimMask, QueryTriggerInteraction.Collide)) return;
            var extinguisher = hit.collider.GetComponentInParent<FireExtinguisher>();
            if (extinguisher != null)
            {
                if (!grab || !hand.GrabItem(extinguisher)) ui.ShowEquipment(extinguisher.Card);
                return;
            }
            hit.collider.GetComponentInParent<WorldTarget>()?.Use();
        }

        private void Move(Vector2 input, bool sprint)
        {
            if (transform.position.y < -3.6f)
            {
                ResetToSpawn();
                return;
            }
            Vector3 forward = Vector3.ProjectOnPlane(head.transform.forward, Vector3.up).normalized;
            Vector3 rightAxis = Vector3.Cross(Vector3.up, forward);
            var movement = Vector3.ClampMagnitude(forward * input.y + rightAxis * input.x, 1f);

            if (body.isGrounded && fall < 0f) fall = -1.2f;
            fall += Physics.gravity.y * Time.deltaTime;
            if (xr)
            {
                Vector3 center = transform.InverseTransformPoint(head.transform.position);
                body.height = Mathf.Clamp(center.y, 1f, 2.1f);
                center.y = body.height * 0.5f;
                body.center = center;
            }
            body.Move((movement * (sprint ? 3.35f : 2.15f) + Vector3.up * fall) * Time.deltaTime);
        }

        private void SnapTurn(float angle) => transform.RotateAround(head.transform.position, Vector3.up, angle);

        public void StopEquipment()
        {
            left.TryDeactivateItem();
            right.TryDeactivateItem();
        }

        public void ConfigureSpawn(Vector3 position, Quaternion rotation)
        {
            spawn = position;
            spawnRotation = rotation;
        }

        public void ResetToSpawn()
        {
            left.TryRelease();
            right.TryRelease();
            body.enabled = false;
            transform.SetPositionAndRotation(spawn, spawnRotation);
            body.center = new Vector3(0f, 0.875f, 0f);
            body.height = 1.75f;
            body.enabled = true;
            fall = pitch = 0f;
            recenterRequested = true;
            if (!xr)
            {
                head.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.64f, 0f), Quaternion.identity);
                PositionDesktopHands();
            }
        }
    }
}
