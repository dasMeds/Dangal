using System;
using UnityEngine;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.Units
{
    [Serializable]
    public class UnitInstance
    {
        public int InstanceId;
        public UnitDefinition Definition;
        public Faction Owner;
        public HexCoord Coord;
        public HexCoord PreviousCoord;

        public int CurrentHp;
        public int AttritionTokens;
        public bool IsLantakaSetUp;
        public int PowderShotsRemaining = 2;
        public bool HasMovedThisRound;
        public bool HasAttackedThisRound;
        public int ApSpentThisRound;
        public int AttacksThisRound;
        public int MovedHexesThisTurn;
        public bool HasAttackedThisRoundForStealth;

        // Status flags from Diskarte cards / Traps
        public bool CannotMoveNextRound;
        public bool CannotReceiveApNextRound;
        public bool NextAttackNegated;
        public bool NightRaidBuffActive;
        public bool HeavyRiverAutoCrossActive;
        public int MovePenaltyThisRound;
        public int MovePenaltyNextRound;

        public UnitTokenView View { get; set; }

        public int EffectiveMaxHp => Mathf.Max(0, Definition.MaxHp - AttritionTokens);
        public bool IsAlive => CurrentHp > 0;
        public bool IsStructure => Definition.Type == UnitType.Kampamento;
        public bool IsCommanderUnit => Definition.Type == UnitType.CommandUnit;

        public UnitInstance(int id, UnitDefinition def, Faction owner, HexCoord coord)
        {
            InstanceId = id;
            Definition = def;
            Owner = owner;
            Coord = coord;
            PreviousCoord = coord;
            CurrentHp = def.MaxHp;
            PowderShotsRemaining = def.Type == UnitType.Lantaka ? 2 : 0;
        }

        public void ResetRoundState()
        {
            HasMovedThisRound = false;
            HasAttackedThisRound = false;
            ApSpentThisRound = 0;
            AttacksThisRound = 0;
            MovedHexesThisTurn = 0;
            HasAttackedThisRoundForStealth = false;
            NextAttackNegated = false;
            NightRaidBuffActive = false;
            HeavyRiverAutoCrossActive = false;
        }

        /// <summary>
        /// Applies 1 Attrition token: reduces max HP by 1, deals 1 damage if CurrentHp exceeds new max.
        /// Returns true if the unit should be routed (2+ Attrition on non-Commander).
        /// </summary>
        public bool AddAttritionToken(int amount = 1)
        {
            if (IsStructure) return false;
            AttritionTokens += amount;
            if (CurrentHp > EffectiveMaxHp)
            {
                CurrentHp = Mathf.Max(0, EffectiveMaxHp);
            }
            if (View != null) View.RefreshVisuals();
            return !IsCommanderUnit && AttritionTokens >= 2;
        }

        public void RemoveAttritionToken(int amount = 1)
        {
            AttritionTokens = Mathf.Max(0, AttritionTokens - amount);
            if (View != null) View.RefreshVisuals();
        }

        public void Heal(int amount)
        {
            CurrentHp = Mathf.Min(EffectiveMaxHp, CurrentHp + amount);
            if (View != null) View.RefreshVisuals();
        }
    }
}
