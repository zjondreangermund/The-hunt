using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheHunt.Player
{
    [CreateAssetMenu(menuName = "THE HUNT/Playable Character Roster")]
    public sealed class PlayableCharacterRoster : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string displayName;
            [TextArea] public string description;
            public Sprite portrait;
            public GameObject prefab;
        }

        public List<Entry> characters = new List<Entry>();
    }
}
