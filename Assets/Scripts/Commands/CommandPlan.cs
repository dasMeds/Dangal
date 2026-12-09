using System;
using System.Collections.Generic;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Cards;

namespace Dangal.Commands
{
    [Serializable]
    public class PlannedAction
    {
        public ActionType Type;
        public int UnitInstanceId;
        public HexCoord TargetCoord;
        public int ApCost;
        public string Description;
    }

    public class PlayerLockInPlan
    {
        public Faction Owner;
        public LockedCardSelection SelectedCard;
        public List<LockedCardSelection> StackedCards = new List<LockedCardSelection>();
        public List<PlannedAction> Actions = new List<PlannedAction>();
        public int TotalApAllocated;
        public bool IsLockedIn;

        public void Clear()
        {
            SelectedCard = null;
            StackedCards.Clear();
            Actions.Clear();
            TotalApAllocated = 0;
            IsLockedIn = false;
        }
    }
}
