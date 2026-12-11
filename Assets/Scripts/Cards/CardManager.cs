using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Cards
{
    public class LockedCardSelection
    {
        public bool IsSignatureCard;
        public int HandIndex = -1;
        public DiskarteCardDefinition DiskarteCard;
        public CommanderDefinition CommanderSignature;

        public int Initiative => IsSignatureCard
            ? (CommanderSignature != null ? CommanderSignature.SignatureInitiative : 0)
            : (DiskarteCard != null ? DiskarteCard.Initiative : 0);

        public string DisplayName => IsSignatureCard
            ? (CommanderSignature != null ? CommanderSignature.SignatureCardName : "Signature")
            : (DiskarteCard != null ? DiskarteCard.CardName : "None");
    }

    /// <summary>
    /// Manages Diskarte hands, shared/mirror deck drawing, discard pile, and Commander Signature usage.
    /// </summary>
    public class CardManager : MonoBehaviour
    {
        private readonly List<DiskarteCardDefinition> _deck = new List<DiskarteCardDefinition>();
        private readonly List<DiskarteCardDefinition> _discard = new List<DiskarteCardDefinition>();
        private readonly List<DiskarteCardDefinition> _p1Spent = new List<DiskarteCardDefinition>();
        private readonly List<DiskarteCardDefinition> _p2Spent = new List<DiskarteCardDefinition>();
        private readonly Dictionary<Faction, List<DiskarteCardDefinition>> _hands = new Dictionary<Faction, List<DiskarteCardDefinition>>();
        private readonly Dictionary<Faction, bool> _signatureUsed = new Dictionary<Faction, bool>();

        public IReadOnlyList<DiskarteCardDefinition> DiscardPile => _discard;
        public IReadOnlyList<DiskarteCardDefinition> P1SpentPile => _p1Spent;
        public IReadOnlyList<DiskarteCardDefinition> P2SpentPile => _p2Spent;

        public void InitializeDecks(List<DiskarteCardDefinition> allCards, int startingHandSize)
        {
            _deck.Clear();
            _discard.Clear();
            _p1Spent.Clear();
            _p2Spent.Clear();
            _hands[Faction.Player1] = new List<DiskarteCardDefinition>();
            _hands[Faction.Player2] = new List<DiskarteCardDefinition>();
            _signatureUsed[Faction.Player1] = false;
            _signatureUsed[Faction.Player2] = false;

            // Populate 24-card deck with 1 copy of each of the 24 unique Diskarte cards (no duplicate draws!)
            foreach (var c in allCards)
                _deck.Add(c);
            Shuffle(_deck);

            for (int i = 0; i < startingHandSize; i++)
            {
                DrawCard(Faction.Player1, 7);
                DrawCard(Faction.Player2, 7);
            }
        }

        public List<DiskarteCardDefinition> GetHand(Faction faction)
        {
            return _hands.TryGetValue(faction, out var list) ? list : new List<DiskarteCardDefinition>();
        }

        public bool IsSignatureUsed(Faction faction) => _signatureUsed.TryGetValue(faction, out bool used) && used;

        public void MarkSignatureUsed(Faction faction)
        {
            _signatureUsed[faction] = true;
        }

        public void ResetSignatureCooldown(Faction faction)
        {
            _signatureUsed[faction] = false;
        }

        public DiskarteCardDefinition DrawCard(Faction faction, int handLimit)
        {
            var hand = GetHand(faction);
            if (hand.Count >= handLimit) return null;

            if (_deck.Count == 0)
            {
                if (_discard.Count == 0) return null;
                _deck.AddRange(_discard);
                _discard.Clear();
                _p1Spent.Clear();
                _p2Spent.Clear();
                Shuffle(_deck);
            }

            var top = _deck[0];
            _deck.RemoveAt(0);
            hand.Add(top);
            return top;
        }

        public void DiscardFromHand(Faction faction, DiskarteCardDefinition card)
        {
            if (card == null) return;
            var hand = GetHand(faction);
            if (hand.Remove(card))
            {
                _discard.Add(card);
                if (faction == Faction.Player1) _p1Spent.Add(card);
                else if (faction == Faction.Player2) _p2Spent.Add(card);
            }
        }

        public int DeckCount => _deck.Count;
        public int DiscardCount => _discard.Count;
        public DiskarteCardDefinition TopDiscard => _discard.Count > 0 ? _discard[_discard.Count - 1] : null;

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
