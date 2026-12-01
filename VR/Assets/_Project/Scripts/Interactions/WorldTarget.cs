using System;
using UnityEngine;

namespace FirefighterVR.Interactions
{
    public sealed class WorldTarget : MonoBehaviour
    {
        public string Prompt { get; private set; }
        private Action interact;

        public void Bind(string prompt, Action action)
        {
            Prompt = prompt;
            interact = action;
        }

        public void Use() => interact?.Invoke();
    }
}
