using UnityEngine;
using FirefighterVR.Core;
using FirefighterVR.Environment;
using FirefighterVR.Interactions;

namespace FirefighterVR.Victim
{
    public sealed class VictimNPC : MonoBehaviour
    {
        private MissionManager mission;
        private SafeZoneArea safeZone;
        private Transform player;
        private ResponderVisual model;
        private CapsuleCollider body;
        private Vector3[] route;
        private int next;
        private VictimState state;

        public void Configure(MissionManager manager, SafeZoneArea zone, Transform head, ResponderVisual visual, WorldTarget target)
        {
            mission = manager;
            safeZone = zone;
            player = head;
            model = visual;
            body = GetComponent<CapsuleCollider>();
            target.Bind("Осмотреть пострадавшего / начать сопровождение", InteractWithPlayer);
        }

        public void ResetToInitialState(Vector3 position, Vector3[] waypoints)
        {
            transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(waypoints[0] - position, Vector3.up)));
            route = waypoints;
            next = 0;
            state = VictimState.WaitingInRoom;
            UpdatePose(false, true);
        }

        public void InteractWithPlayer()
        {
            if (state != VictimState.WaitingInRoom || !mission.InteractWithVictim()) return;
            state = VictimState.Following;
            UpdatePose(false);
        }

        private void Update()
        {
            if (state == VictimState.WaitingInRoom) return;
            if (!mission.InMission || state == VictimState.Rescued)
            {
                UpdatePose(false);
                return;
            }
            Vector3 difference = player.position - transform.position;
            difference.y = 0f;
            float distance = difference.magnitude;
            if (distance > 4.5f && state == VictimState.Following)
            {
                state = VictimState.PausedTooFar;
                mission.Notify("Пострадавший остановился. Вернитесь за ним.");
            }
            if (state == VictimState.PausedTooFar)
            {
                if (distance > 2.3f)
                {
                    UpdatePose(false);
                    return;
                }
                state = VictimState.Following;
                mission.Notify("Сопровождение продолжается.");
            }
            bool walking = next < route.Length;
            if (walking && WalkTo(transform, route[next], 1.85f))
            {
                next++;
                walking = false;
            }
            UpdatePose(walking);
            if (safeZone.Contains(transform.position))
            {
                state = VictimState.Rescued;
                UpdatePose(false);
                mission.OnVictimEnteredSafeZone();
            }
        }

        private void UpdatePose(bool walking, bool instant = false)
        {
            bool sitting = state == VictimState.WaitingInRoom;
            model.Pose(sitting, walking, instant);
            if (body != null)
            {
                body.height = sitting ? 1.28f : 1.74f;
                body.center = Vector3.up * (body.height * .5f);
            }
        }

        internal static bool WalkTo(Transform body, Vector3 point, float speed)
        {
            Vector3 difference = point - body.position;
            difference.y = 0f;
            if (difference.sqrMagnitude <= 0.0025f) return true;
            body.position = Vector3.MoveTowards(body.position, body.position + difference, speed * Time.deltaTime);
            body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(difference), Time.deltaTime * 9f);
            return false;
        }
    }
}
