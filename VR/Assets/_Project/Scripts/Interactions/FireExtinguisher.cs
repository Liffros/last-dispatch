using System;
using FirefighterVR.Core;
using FirefighterVR.Fire;
using UnityEngine;

namespace FirefighterVR.Interactions
{
    public sealed class FireExtinguisher : XRGrabbableItem
    {
        private const float Capacity = 10f;
        private const float Range = 3.2f;
        private MissionManager mission;
        private ParticleSystem stream;
        private Transform nozzle, pin, meshStream, lever;
        private FireSource target;
        private Action<FireExtinguisher> requestConfirmation;
        private float charge = Capacity;
        public EquipmentCard Card { get; private set; }
        public bool IsSpraying { get; private set; }
        public bool Prepared { get; private set; }
        public float ChargeFraction => charge / Capacity;

        public void Configure(EquipmentCard card, MissionManager manager, ParticleSystem spray, Transform muzzle,
            Transform safetyPin, Transform displayStream, Transform upperLever, Action<FireExtinguisher> confirm)
        {
            Card = card;
            mission = manager;
            stream = spray;
            nozzle = muzzle;
            pin = safetyPin;
            meshStream = displayStream;
            lever = upperLever;
            requestConfirmation = confirm;
        }

        public void Prepare()
        {
            if (!IsGrabbed || charge <= 0f || Prepared) return;
            Prepared = true;
            if (pin != null) pin.gameObject.SetActive(false);
        }

        public void Replace()
        {
            ResetPosition();
            Prepared = false;
            charge = Capacity;
            if (pin != null) pin.gameObject.SetActive(true);
        }

        public bool Confirm() => IsGrabbed && target != null && mission.ConfirmApplication(Card, Prepared);

        public override void OnActivate()
        {
            base.OnActivate();
            if (!IsGrabbed || !mission.InMission || charge <= 0f || mission.FireOut) return;
            if (!mission.IsApproved(Card))
            {
                ResolveAim(out _, out target);
                if (target != null) requestConfirmation?.Invoke(this);
                else mission.Notify("Направьте средство на очаг, чтобы подтвердить применение.");
                return;
            }
            IsSpraying = true;
            if (lever != null) lever.localRotation = Quaternion.Euler(0f, 0f, 13f);
        }

        public override void OnDeactivate()
        {
            base.OnDeactivate();
            Stop();
        }

        public override void OnReleased(Vector3 releaseVelocity)
        {
            Stop();
            if (mission.IsApproved(Card)) mission.CancelApproval();
            base.OnReleased(releaseVelocity);
        }

        private void Stop()
        {
            if (!IsSpraying) return;
            IsSpraying = false;
            stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            meshStream.gameObject.SetActive(false);
            if (lever != null) lever.localRotation = Quaternion.identity;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsSpraying) return;
            if (!mission.IsApproved(Card) || charge <= 0f)
            {
                Stop();
                return;
            }

            ResolveAim(out Vector3 destination, out FireSource fire);
            Vector3 direction = destination - nozzle.position;
            if (direction.sqrMagnitude > .004f)
            {
                stream.transform.SetPositionAndRotation(nozzle.position, Quaternion.LookRotation(direction));
                var main = stream.main;
                float distance = direction.magnitude;
                main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Max(.04f, distance / 10.2f),
                    Mathf.Max(.06f, distance / 7.9f));
                if (!stream.isEmitting) stream.Play();
                meshStream.SetPositionAndRotation(nozzle.position, Quaternion.LookRotation(-direction));
                meshStream.localScale = new Vector3(.73f, .73f, Mathf.Clamp(distance, .18f, 1.8f));
                meshStream.gameObject.SetActive(true);
            }

            float amount = Mathf.Min(charge, Time.deltaTime);
            charge -= amount;
            if (fire != null && !fire.IsExtinguished)
                fire.ApplyExtinguisher(Card, destination, amount);
            if (charge <= 0f)
            {
                Stop();
                mission.OnResourceEmpty(Card);
            }
        }

        private void ResolveAim(out Vector3 destination, out FireSource fire)
        {
            Ray aim = CurrentHand.SprayRay;
            bool hitObject = Physics.Raycast(aim, out RaycastHit hit, Range, WorldLayers.AimMask, QueryTriggerInteraction.Collide);
            destination = hitObject ? hit.point : aim.GetPoint(Range);
            fire = hitObject ? hit.collider.GetComponentInParent<FireSource>() : null;
            if (fire != null && Card.effect == "foam" && fire.HasCoverage
                && new Plane(Vector3.up, Vector3.up * .05f).Raycast(aim, out float floorDistance))
                destination = aim.GetPoint(floorDistance);
        }
    }

    public static class WorldLayers
    {
        public const int Held = 2;
        public const int Player = 8;
        public const int AimMask = ~((1 << Held) | (1 << Player));
    }
}

