using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Cards
{
    /// <summary>
    /// Renders clean, symmetrical 2-slot 3D tabletop card mats on BOTH sides of the battlefield:
    /// Left (-X): Active Weather Card (top) + Shared Upside-Down Card Draw Deck (bottom).
    /// Right (+X): Player 2 Spent Cards (top) + Player 1 Spent Cards (bottom).
    /// </summary>
    public class TabletopCardStage3D : MonoBehaviour
    {
        private Transform _weatherSlotBase;
        private MeshRenderer _weatherFaceRenderer;
        private Transform _drawDeckObj;
        private Transform _p1DiscardBase;
        private Transform _p2DiscardBase;
        private MeshRenderer _p1DiscardTopRenderer;
        private MeshRenderer _p2DiscardTopRenderer;

        private readonly List<GameObject> _p1DiscardStackCards = new List<GameObject>();
        private readonly List<GameObject> _p2DiscardStackCards = new List<GameObject>();
        private Material _cardBackMat;
        private Material _cardBackTrimMat;

        public void Initialize(Transform cameraTransform, int mapRadius, float hexOuterRadius)
        {
            _cardBackMat = DangalMaterials.CreateLitInstance(new Color(0.36f, 0.11f, 0.11f));
            _cardBackTrimMat = DangalMaterials.CreateLitInstance(new Color(0.84f, 0.65f, 0.24f));

            float tableX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            Texture2D woodTex = DangalTextures.GetWoodGrainTexture();

            // LEFT SIDE (-X): Top = Active Weather Card, Bottom = Shared Card Draw Deck
            _weatherSlotBase = Create3DCardStack("Weather_ActiveSlot", new Vector3(-tableX, -0.13f, 1.40f), new Color(0.60f, 0.43f, 0.24f), woodTex);
            _weatherSlotBase.localScale = new Vector3(1.50f, 0.05f, 2.05f);
            _weatherFaceRenderer = CreateCardFaceQuad("Weather_ActiveFace", _weatherSlotBase, null);
            _weatherFaceRenderer.gameObject.SetActive(false);

            _drawDeckObj = CreateFaceDownDeck("Shared_DrawDeck", new Vector3(-tableX, -0.05f, -1.40f));

            // RIGHT SIDE (+X): Top = P2 Spent Cards, Bottom = P1 Spent Cards
            _p2DiscardBase = Create3DCardStack("P2_SpentPile", new Vector3(tableX, -0.13f, 1.40f), new Color(0.60f, 0.43f, 0.24f), woodTex);
            _p2DiscardBase.localScale = new Vector3(1.50f, 0.05f, 2.05f);
            _p2DiscardTopRenderer = CreateCardFaceQuad("P2_SpentFace", _p2DiscardBase, null);
            _p2DiscardTopRenderer.gameObject.SetActive(false);

            _p1DiscardBase = Create3DCardStack("P1_SpentPile", new Vector3(tableX, -0.13f, -1.40f), new Color(0.60f, 0.43f, 0.24f), woodTex);
            _p1DiscardBase.localScale = new Vector3(1.50f, 0.05f, 2.05f);
            _p1DiscardTopRenderer = CreateCardFaceQuad("P1_SpentFace", _p1DiscardBase, null);
            _p1DiscardTopRenderer.gameObject.SetActive(false);
        }

        private Transform CreateFaceDownDeck(string name, Vector3 pos)
        {
            var deck = Create3DCardStack(name, pos, new Color(0.36f, 0.11f, 0.11f));
            deck.localScale = new Vector3(1.50f, 0.32f, 2.05f);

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
            IReadOnlyList<DiskarteCardDefinition> discardPile = null,
            IReadOnlyList<DiskarteCardDefinition> p1SpentPile = null,
            IReadOnlyList<DiskarteCardDefinition> p2SpentPile = null)
        {
            float h = Mathf.Clamp(0.08f + deckCount * 0.018f, 0.08f, 0.42f);
            UpdateDeckHeight(_drawDeckObj, h);

            if (_weatherFaceRenderer != null)
            {
                bool hasWeatherArt = activeWeather != null && activeWeather.ArtworkSprite != null;
                _weatherFaceRenderer.gameObject.SetActive(hasWeatherArt);
                if (hasWeatherArt)
                    _weatherFaceRenderer.sharedMaterial.mainTexture = activeWeather.ArtworkSprite.texture;
            }

            RebuildSpentStack(_p2DiscardBase, _p2DiscardTopRenderer, _p2DiscardStackCards, p2SpentPile, flipToOpponent: true);
            RebuildSpentStack(_p1DiscardBase, _p1DiscardTopRenderer, _p1DiscardStackCards, p1SpentPile, flipToOpponent: false);
        }

        private static void UpdateDeckHeight(Transform deck, float h)
        {
            if (deck == null) return;
            deck.localScale = new Vector3(1.50f, h, 2.05f);
            Vector3 p = deck.position;
            p.y = -0.15f + h * 0.5f;
            deck.position = p;
        }

        private void RebuildSpentStack(Transform baseSlot, MeshRenderer fallbackFace, List<GameObject> cache,
            IReadOnlyList<DiskarteCardDefinition> spentPile, bool flipToOpponent)
        {
            foreach (var c in cache) if (c != null) Destroy(c);
            cache.Clear();
            if (baseSlot == null) return;
            if (fallbackFace != null) fallbackFace.gameObject.SetActive(false);

            if (spentPile != null && spentPile.Count > 0)
            {
                Vector3 basePos = baseSlot.position;
                for (int i = 0; i < spentPile.Count; i++)
                {
                    var cardDef = spentPile[i];
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(slab.GetComponent<Collider>());
                    slab.name = $"SpentCard_{baseSlot.name}_{i}";
                    slab.transform.SetParent(transform, false);
                    slab.transform.localScale = new Vector3(1.50f, 0.03f, 2.05f);
                    float yaw = ((i * 19) % 11) - 5f + (flipToOpponent ? 180f : 0f);
                    slab.transform.position = new Vector3(basePos.x, -0.09f + i * 0.032f, basePos.z);
                    slab.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    slab.GetComponent<MeshRenderer>().sharedMaterial = _cardBackMat;
                    if (cardDef != null && cardDef.ArtworkSprite != null)
                        CreateCardFaceQuad($"Face_{i}", slab.transform, cardDef.ArtworkSprite.texture);
                    cache.Add(slab);
                }
            }
        }

        public void Play3DFlipReveal() { }

        private Transform Create3DCardStack(string name, Vector3 pos, Color color, Texture2D tex = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.GetComponent<MeshRenderer>().sharedMaterial = tex != null
                ? DangalMaterials.CreateLitTextured(color, tex, 0.22f)
                : DangalMaterials.CreateLitInstance(color);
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
