using System;
using UnityEngine;
using UnityEngine.Events;

namespace FirefighterVR.Interactions
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class XRGrabbableItem : MonoBehaviour
    {
        private Rigidbody body;
        private Quaternion homeRotation;
        private Vector3 homePosition;
        private Transform homeParent;
        private Collider shape;
        private Vector3 gripOffset;
        public UnityEvent onGrab = new UnityEvent();
        public UnityEvent onRelease = new UnityEvent();
        public UnityEvent onActivate = new UnityEvent();
        public UnityEvent onDeactivate = new UnityEvent();
        public Player.HandController CurrentHand { get; private set; }
        public bool IsGrabbed => CurrentHand != null;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 4f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            shape = GetComponent<Collider>();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            homeParent = transform.parent;
            Freeze();
        }

        public void SetGripOffset(Vector3 value) => gripOffset = value;

        protected virtual void Update()
        {
            if (!IsGrabbed && (transform.position.y < -3.6f || Mathf.Abs(transform.position.x) > 24f
                || Mathf.Abs(transform.position.z) > 24f))
                ResetPosition();
        }

        public virtual void OnGrabbed(Player.HandController hand, Transform attach)
        {
            CurrentHand = hand;
            Freeze();
            body.interpolation = RigidbodyInterpolation.None;
            shape.enabled = false;
            transform.SetParent(attach, false);
            transform.localPosition = gripOffset;
            transform.localRotation = Quaternion.identity;
            onGrab.Invoke();
        }

        public virtual void OnReleased(Vector3 velocity)
        {
            Vector3 releasePosition = transform.position;
            Quaternion releaseRotation = transform.rotation;
            CurrentHand = null;
            transform.SetParent(homeParent, true);
            body.position = releasePosition;
            body.rotation = releaseRotation;
            shape.enabled = true;
            body.isKinematic = false;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = Vector3.ClampMagnitude(velocity, 5f);
            onRelease.Invoke();
        }

        public virtual void OnActivate() => onActivate.Invoke();
        public virtual void OnDeactivate() => onDeactivate.Invoke();

        private void Freeze()
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.useGravity = false;
        }

        public void ResetPosition()
        {
            if (IsGrabbed) CurrentHand.TryRelease();
            Freeze();
            transform.SetPositionAndRotation(homePosition, homeRotation);
            body.position = homePosition;
            body.rotation = homeRotation;
        }
    }
}
