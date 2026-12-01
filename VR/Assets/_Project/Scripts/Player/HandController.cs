using UnityEngine;
using FirefighterVR.Interactions;

namespace FirefighterVR.Player
{
    public enum HandType { Left, Right }

    public sealed class HandController : MonoBehaviour
    {
        private Vector3 previousPosition;
        private Vector3 velocity;
        private Camera desktopCamera;
        private GameObject glove;
        private bool desktop;
        private Vector3 trackedAimPosition;
        private Quaternion trackedAimRotation;
        public HandType Hand { get; private set; }
        public XRGrabbableItem HeldItem { get; private set; }
        public bool IsHoldingItem => HeldItem != null;
        public Ray AimRay => desktop ? new Ray(desktopCamera.transform.position, desktopCamera.transform.forward)
            : new Ray(transform.parent.TransformPoint(trackedAimPosition), transform.parent.rotation * trackedAimRotation * Vector3.forward);
        public Ray SprayRay => desktop ? AimRay : new Ray(AimRay.GetPoint(0.09f), AimRay.direction);

        public void Setup(HandType hand, Camera camera, GameObject handModel)
        {
            Hand = hand;
            desktopCamera = camera;
            glove = handModel;
        }

        public void SetDesktop(bool value)
        {
            desktop = value;
            glove.SetActive(!desktop);
        }

        public void SetTrackedAim(Vector3 position, Quaternion rotation)
        {
            trackedAimPosition = position;
            trackedAimRotation = rotation;
        }

        private void OnEnable() => previousPosition = transform.position;

        private void LateUpdate()
        {
            if (Time.deltaTime > 0f) velocity = (transform.position - previousPosition) / Time.deltaTime;
            previousPosition = transform.position;
        }

        public bool TryGrab()
        {
            if (IsHoldingItem) return false;
            XRGrabbableItem nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var hit in Physics.OverlapSphere(transform.position, 0.24f, WorldLayers.AimMask, QueryTriggerInteraction.Ignore))
            {
                var item = hit.GetComponentInParent<XRGrabbableItem>();
                if (item == null || item.IsGrabbed) continue;
                float candidate = (hit.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (candidate >= distance) continue;
                nearest = item;
                distance = candidate;
            }
            return GrabItem(nearest);
        }

        public bool GrabItem(XRGrabbableItem item)
        {
            if (item == null || IsHoldingItem || item.IsGrabbed) return false;
            HeldItem = item;
            item.OnGrabbed(this, transform);
            return true;
        }

        public void TryRelease()
        {
            if (!IsHoldingItem) return;
            var item = HeldItem;
            HeldItem = null;
            item.OnReleased(velocity);
        }

        public void TryActivateItem() => HeldItem?.OnActivate();
        public void TryDeactivateItem() => HeldItem?.OnDeactivate();
    }
}
