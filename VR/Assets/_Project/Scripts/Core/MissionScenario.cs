using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FirefighterVR.Core
{
    [Serializable]
    public sealed class MissionScenario
    {
        public string id, title, fire_class, material, power, power_response, location, result;
        public bool rescue;
        public string[] loadout, allowed, goals;

        public ScenarioKind Kind => (ScenarioKind)(id[2] - '1');
        public string Title => title;
        public IReadOnlyList<EquipmentCard> Loadout => Array.ConvertAll(loadout,
            key => EquipmentCard.Stock.First(card => card.id == key));
        public FireClass ConfirmedClass => Enum.Parse<FireClass>(fire_class);
        public bool Allows(EquipmentCard card) => Array.IndexOf(allowed, card.id) >= 0;
    }

    [Serializable]
    public sealed class EquipmentCard
    {
        public string id, title, mark, agent, effect, text;
        public string[] classes;
        public static IReadOnlyList<EquipmentCard> Stock { get; internal set; }
        public string Model => mark;
        public string Agent => title;
        public string Classes => string.Join(", ", classes);
        public string Limits => text;
    }

    [Serializable]
    public sealed class CalloutCatalog
    {
        public EquipmentCard[] equipment;
        public MissionScenario[] scenarios;
    }
}

