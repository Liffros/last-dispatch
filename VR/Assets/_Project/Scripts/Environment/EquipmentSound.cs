using FirefighterVR.Core;
using FirefighterVR.Interactions;
using UnityEngine;

namespace FirefighterVR.Environment
{
    internal sealed class EquipmentSound : MonoBehaviour
    {
        private FireExtinguisher item;
        private AudioSource stream, metal;
        private AudioClip pin;
        private MissionManager mission;
        private bool prepared;

        public void Bind(FireExtinguisher equipment, AudioSource jet, AudioSource body, AudioClip pull, MissionManager manager)
        {
            item = equipment;
            stream = jet;
            metal = body;
            pin = pull;
            mission = manager;
        }

        private void LateUpdate()
        {
            if (!mission.InMission || Time.timeScale == 0f) return;
            if (item.Prepared && !prepared) metal.PlayOneShot(pin);
            prepared = item.Prepared;
            if (item.IsSpraying == stream.isPlaying) return;
            if (item.IsSpraying) stream.Play(); else stream.Stop();
        }
    }
}
