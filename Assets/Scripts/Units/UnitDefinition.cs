using UnityEngine;
using Dangal.Core;

namespace Dangal.Units
{
    [CreateAssetMenu(fileName = "UnitDefinition", menuName = "Dangal/Data/Unit Definition")]
    public class UnitDefinition : ScriptableObject
    {
        public UnitType Type;
        public string DisplayName;
        public UnitClass Class;
        public int CpCost;
        public int MaxHp;
        public int Move;
        public int MinRange = 1;
        public int Range;
        public int BaseDamage;
        public int SpeedChevrons = 1;
        public string ClassIconLabel;
        [TextArea(2, 4)]
        public string SpecialAbilityDescription;

        [Header("Classification Flags")]
        public bool IsInfantry = true;
        public bool IsMelee => Range == 1 && Type != UnitType.Kampamento;
        public bool IsRangedOrArtillery => Range >= 2;
        public bool IsGunpowder;
        public bool IsArtillery;
        public bool NeedsSetup;
        public bool IgnoresIlog;
        public bool IgnoresKasukalan;
        public bool ImmuneToHeatAndMoraleAttrition;
        public bool CannotEnterKasukalan;

        [Header("Visuals")]
        public Sprite TokenSprite;
    }
}
