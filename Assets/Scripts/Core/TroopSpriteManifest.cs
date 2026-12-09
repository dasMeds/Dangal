using System;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Core
{
    [Serializable]
    public struct TroopSpriteEntry
    {
        public UnitType Type;
        public Sprite RedSprite;
        public Sprite BlueSprite;
    }

    /// <summary>
    /// Manifest mapping every UnitType to its Red and Blue team pixel-art sprites.
    /// </summary>
    [CreateAssetMenu(fileName = "TroopSpriteManifest", menuName = "Dangal/Config/Troop Sprite Manifest")]
    public class TroopSpriteManifest : ScriptableObject
    {
        public List<TroopSpriteEntry> Entries = new List<TroopSpriteEntry>();

        public Sprite GetSprite(UnitType type, Faction owner)
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Type == type)
                {
                    if (owner == Faction.Player2 && Entries[i].BlueSprite != null)
                        return Entries[i].BlueSprite;
                    if (Entries[i].RedSprite != null)
                        return Entries[i].RedSprite;
                }
            }

            string teamFolder = owner == Faction.Player2 ? "Blue" : "Red";
            return Resources.Load<Sprite>($"Art/Units/{teamFolder}/{type}")
                ?? Resources.Load<Sprite>($"Art/Units/{type}");
        }
    }
}
