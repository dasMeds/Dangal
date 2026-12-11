using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Cards
{
    /// <summary>
    /// Renders physical 3D tabletop card decks on BOTH sides of the battlefield:
    /// Left (Player 1): Active Weather Card, Upside-Down Draw Deck, and 3D Spent/Discard Stack.
    /// Right (Player 2 / AI): Upside-Down Draw Deck and 3D Spent/Discard Stack.
    /// </summary>
    public class TabletopCardStage3D : MonoBehaviour
    {
        private Transform _p1DrawDeckObj;
        private Transform _p2DrawDeckObj;
        private Transform _p1DiscardBase;
        private Transform _p2DiscardBase;
        private MeshRenderer _p1DiscardTopRenderer;
        private MeshRenderer _p2DiscardTopRenderer;
        private MeshRenderer _weatherCardRenderer;

        private readonly List<GameObject> _p1DiscardStackCards = new List<GameObject>();
        private readonly List<GameObject> _p2DiscardStackCards = new List<GameObject>();
        private Material _cardBackMat;
        private Material _cardBackTrimMat;

        public void Initialize(Transform cameraTransform, int mapRadius, float hexOuterRadius)
        {
            _cardBackMat = DangalMaterials.CreateLitInstance(new Color(0.36f, 0.11f, 0.11f));
            _cardBackTrimMat = DangalMaterials.CreateLitInstance(new Color(0.84f, 0.65f, 0.24f));

            float tableX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);

            // LEFT SIDE (Player 1): Weather Card + Upside-Down Draw Deck + Spent Card Stack
            var weatherBase = Create3DCardStack("TableWeatherSlot", new Vector3(-tableX, -0.17f, 2.05f), new Color(0.20f, 0.22f, 0.24f));
            weatherBase.localScale = new Vector3(1.50f, 0.08f, 2.05f);
            _weatherCardRenderer = CreateCardFaceQuad("WeatherFace", weatherBase, null);

            _p1DrawDeckObj = CreateFaceDownDeck("P1_DrawDeck", new Vector3(-tableX, -0.10f, 0.0f));

            _p1DiscardBase = Create3DCardStack("P1_SpentPile", new Vector3(-tableX, -0.18f, -2.05f), new Color(0.22f, 0.20f, 0.18f));
            _p1DiscardBase.localScale = new Vector3(1.50f, 0.05f, 2.05f);
            _p1DiscardTopRenderer = CreateCardFaceQuad("P1_SpentFace", _p1DiscardBase, null);
            _p1DiscardTopRenderer.gameObject.SetActive(false);

            // RIGHT SIDE (Player 2 / AI): Upside-Down Draw Deck + Spent Card Stack
            _p2DrawDeckObj = CreateFaceDownDeck("P2_DrawDeck", new Vector3(tableX, -0.10f, 1.15f));

            _p2DiscardBase = Create3DCardStack("P2_SpentPile", new Vector3(tableX, -0.18f, -1.15f), new Color(0.22f, 0.20f, 0.18f));
            _p2DiscardBase.localScale = new Vector3(1.50f, 0.05f, 2.05f);
            _p2DiscardTopRenderer = CreateCardFaceQuad("P2_SpentFace", _p2DiscardBase, null);
            _p2DiscardTopRenderer.gameObject.SetActive(false);
        }

        private Transform CreateFaceDownDeck(string name, Vector3 pos)
        {
            var deck = Create3DCardStack(name, pos, new Color(0.36f, 0.11f, 0.11f));
            deck.localScale = new Vector3(1.50f, 0.32f, 2.05f);

            // Gold decorative border frame on top of upside-down deck
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(trim.GetComponent<Collider>());
            trim.name = "CardBackTrim";
            trim.transform.SetParent(deck, false);
            trim.transform.localPosition = new Vector3(0f, 0.51f, 0f);
            trim.transform.localScale = new Vector3(0.86f, 0.04f, 0.88f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = _cardBackTrimMat;

            var inner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(inner.GetComponent<Collider>());
            inner.name = "CardBackCenter";
            inner.transform.SetParent(deck, false);
            inner.transform.localPosition = new Vector3(0f, 0.53f, 0f);
            inner.transform.localScale = new Vector3(0.76f, 0.04f, 0.78f);
            inner.GetComponent<MeshRenderer>().sharedMaterial = _cardBackMat;

            return deck;
        }

        public void RefreshTableState(
            List<DiskarteCardDefinition> playerHand,
            int opponentHandCount,
            int deckCount,
            DiskarteCardDefinition topDiscard,
            WeatherCardDefinition activeWeather,
            bool showLockSlots,
            IReadOnlyList<DiskarteCardDefinition> discardPile = null)
        {
            // Scale both upside-down Draw Decks by remaining cards
            float h = Mathf.Clamp(0.08f + deckCount * 0.018f, 0.08f, 0.42f);
            UpdateDeckHeight(_p1DrawDeckObj, h);
            UpdateDeckHeight(_p2DrawDeckObj, Mathf.Clamp(0.08f + Mathf.Max(4, deckCount) * 0.016f, 0.08f, 0.40f));

            // Rebuild 3D spent stacks on both sides of the board
            RebuildSpentStack(_p1DiscardBase, _p1DiscardTopRenderer, _p1DiscardStackCards, discardPile, topDiscard, evenFilter: 0);
            RebuildSpentStack(_p2DiscardBase, _p2DiscardTopRenderer, _p2DiscardStackCards, discardPile, topDiscard, evenFilter: 1);

            if (_weatherCardRenderer != null && activeWeather != null && activeWeather.ArtworkSprite != null)
                _weatherCardRenderer.sharedMaterial.mainTexture = activeWeather.ArtworkSprite.texture;
        }

        private static void UpdateDeckHeight(Transform deck, float h)
        {
            if (deck == null) return;
            deck.localScale = new Vector3(1.50f, h, 2.05f);
            Vector3 p = deck.position;
            p.y = -0.21f + h * 0.5f;
            deck.position = p;
        }

        private void RebuildSpentStack(Transform baseSlot, MeshRenderer fallbackFace, List<GameObject> cache,
            IReadOnlyList<DiskarteCardDefinition> discardPile, DiskarteCardDefinition topDiscard, int evenFilter)
        {
            foreach (var c in cache) if (c != null) Destroy(c);
            cache.Clear();
            if (baseSlot == null) return;

            if (discardPile != null && discardPile.Count > 0)
            {
                if (fallbackFace != null) fallbackFace.gameObject.SetActive(false);
                Vector3 basePos = baseSlot.position;
                int stackIdx = 0;
                for (int i = 0; i < discardPile.Count; i++)
                {
                    if (discardPile.Count > 1 && (i % 2) != evenFilter) continue;
                    var cardDef = discardPile[i];
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(slab.GetComponent<Collider>());
                    slab.name = $"SpentCard_{evenFilter}_{stackIdx}";
                    slab.transform.SetParent(transform, false);
                    slab.transform.localScale = new Vector3(1.50f, 0.03f, 2.05f);
                    float yaw = ((stackIdx * 19) % 11) - 5f;
                    slab.transform.position = new Vector3(basePos.x, -0.14f + stackIdx * 0.032f, basePos.z);
                    slab.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    slab.GetComponent<MeshRenderer>().sharedMaterial = _cardBackMat;
                    if (cardDef != null && cardDef.ArtworkSprite != null)
                        CreateCardFaceQuad($"Face_{stackIdx}", slab.transform, cardDef.ArtworkSprite.texture);
                    cache.Add(slab);
                    stackIdx++;
                }
            }
            else if (fallbackFace != null)
            {
                fallbackFace.gameObject.SetActive(topDiscard != null && evenFilter == 0);
                if (topDiscard != null && topDiscard.ArtworkSprite != null)
                    fallbackFace.sharedMaterial.mainTexture = topDiscard.ArtworkSprite.texture;
            }
        }

        public void Play3DFlipReveal() { }

        private Transform Create3DCardStack(string name, Vector3 pos, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(color);
            return go.transform;
        }

        private static MeshRenderer CreateCardFaceQuad(string name, Transform parent, Texture tex)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            var mat = DangalMaterials.CreateUnlitInstance(Color.white);
            if (tex != null) mat.mainTexture = tex;
            mr.sharedMaterial = mat;
            return mr;
        }
    }
}
