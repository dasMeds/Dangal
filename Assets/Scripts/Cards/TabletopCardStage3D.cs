using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Cards
{
    /// <summary>
    /// Renders physical 3D fanned hand cards in front of the camera, opponent 3D hand backs,
    /// and thick 3D card stacks (Draw Deck, Discard Pile, Active Weather, Lock-In/Reveal slots)
    /// directly on the campaign tabletop beside the 3D hex board.
    /// </summary>
    public class TabletopCardStage3D : MonoBehaviour
    {
        private Transform _handFanRoot;
        private Transform _opponentFanRoot;
        private Transform _drawDeckObj;
        private Transform _discardBase;
        private MeshRenderer _discardTopRenderer;
        private MeshRenderer _weatherCardRenderer;
        private Transform _p1LockSlot;
        private Transform _p2LockSlot;

        private readonly List<GameObject> _playerFanCards = new List<GameObject>();
        private readonly List<Vector3> _playerFanBasePos = new List<Vector3>();
        private readonly List<GameObject> _opponentFanCards = new List<GameObject>();
        private readonly List<GameObject> _discardStackCards = new List<GameObject>();
        private Material _cardBackMat;

        public void Initialize(Transform cameraTransform, int mapRadius, float hexOuterRadius)
        {
            _cardBackMat = DangalMaterials.CreateLitInstance(new Color(0.32f, 0.12f, 0.11f));

            // 1. Player 3D Fanned Hand Arc anchored to the lower foreground of the camera
            if (_handFanRoot != null) Destroy(_handFanRoot.gameObject);
            var fanGo = new GameObject("Player3DHandFan");
            _handFanRoot = fanGo.transform;
            if (cameraTransform != null)
            {
                _handFanRoot.SetParent(cameraTransform, false);
                _handFanRoot.localPosition = new Vector3(0f, -3.95f, 9.2f);
                _handFanRoot.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }

            float tableX = Mathf.Max(11.8f, (mapRadius + 2.2f) * hexOuterRadius * 1.65f);

            // 2. Physical 3D Draw Deck, 3D-Stacked Diskarte Pile, & Active Weather Card on the open tabletop mat
            _drawDeckObj = Create3DCardStack("TableDrawDeck", new Vector3(-tableX, -0.32f, -2.0f), new Color(0.32f, 0.12f, 0.11f));
            _discardBase = Create3DCardStack("TableDiscardPile", new Vector3(-tableX, -0.38f, 0.0f), new Color(0.22f, 0.20f, 0.18f));
            _discardTopRenderer = CreateCardFaceQuad("DiscardFace", _discardBase, null);

            // 3. Active Weather Card placed alongside the Diskarte stack on the open tabletop mat
            var weatherBase = Create3DCardStack("TableWeatherSlot", new Vector3(-tableX, -0.32f, 2.0f), new Color(0.20f, 0.22f, 0.24f));
            weatherBase.localScale = new Vector3(1.15f, 0.08f, 1.55f);
            _weatherCardRenderer = CreateCardFaceQuad("WeatherFace", weatherBase, null);

            // 4. Simultaneous Lock-In & Reveal 3D Card Slots beside the tabletop mat
            _p1LockSlot = Create3DCardStack("P1LockInSlot3D", new Vector3(-tableX - 1.55f, -0.32f, -1.0f), new Color(0.35f, 0.14f, 0.14f));
            _p2LockSlot = Create3DCardStack("P2LockInSlot3D", new Vector3(-tableX - 1.55f, -0.32f, 1.0f), new Color(0.14f, 0.24f, 0.42f));
            _p1LockSlot.gameObject.SetActive(false);
            _p2LockSlot.gameObject.SetActive(false);

            // 5. Opponent 3D Fanned Card Backs on far side of board
            var oppGo = new GameObject("Opponent3DHandFan");
            _opponentFanRoot = oppGo.transform;
            _opponentFanRoot.SetParent(transform, false);
            _opponentFanRoot.position = new Vector3(0f, 0.2f, (mapRadius + 1.5f) * hexOuterRadius * 1.6f);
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
            // Rebuild player 3D fanned hand arc
            foreach (var c in _playerFanCards) if (c != null) Destroy(c);
            _playerFanCards.Clear();
            _playerFanBasePos.Clear();

            if (playerHand != null && _handFanRoot != null)
            {
                int n = playerHand.Count;
                for (int i = 0; i < n; i++)
                {
                    float t = n == 1 ? 0f : (i / (float)(n - 1)) * 2f - 1f;
                    var cardGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(cardGo.GetComponent<Collider>());
                    cardGo.name = $"HandCard3D_{playerHand[i].CardName}";
                    cardGo.transform.SetParent(_handFanRoot, false);
                    cardGo.transform.localScale = new Vector3(1.12f, 1.56f, 0.02f);
                    Vector3 basePos = new Vector3(t * Mathf.Min(3.8f, n * 0.68f), -Mathf.Abs(t) * 0.16f, -i * 0.03f);
                    cardGo.transform.localPosition = basePos;
                    cardGo.transform.localRotation = Quaternion.Euler(0f, 0f, 180f - t * 9f);

                    var mat = DangalMaterials.CreateUnlitInstance(Color.white);
                    if (playerHand[i].ArtworkSprite != null)
                        mat.mainTexture = playerHand[i].ArtworkSprite.texture;
                    cardGo.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    _playerFanCards.Add(cardGo);
                    _playerFanBasePos.Add(basePos);
                }
            }

            // Rebuild opponent 3D hand backs
            foreach (var c in _opponentFanCards) if (c != null) Destroy(c);
            _opponentFanCards.Clear();
            if (_opponentFanRoot != null)
            {
                for (int i = 0; i < opponentHandCount; i++)
                {
                    float t = opponentHandCount == 1 ? 0f : (i / (float)(opponentHandCount - 1)) * 2f - 1f;
                    var oppCard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(oppCard.GetComponent<Collider>());
                    oppCard.transform.SetParent(_opponentFanRoot, false);
                    oppCard.transform.localScale = new Vector3(0.75f, 1.05f, 0.02f);
                    oppCard.transform.localPosition = new Vector3(t * 1.8f, 0f, 0f);
                    oppCard.transform.localRotation = Quaternion.Euler(58f, 0f, -t * 8f);
                    oppCard.GetComponent<MeshRenderer>().sharedMaterial = _cardBackMat;
                    _opponentFanCards.Add(oppCard);
                }
            }

            // Scale physical 3D draw deck thickness
            if (_drawDeckObj != null)
            {
                float h = Mathf.Max(0.05f, deckCount * 0.018f);
                _drawDeckObj.localScale = new Vector3(1.0f, h, 1.4f);
                Vector3 p = _drawDeckObj.position;
                p.y = -0.44f + h * 0.5f;
                _drawDeckObj.position = p;
            }

            foreach (var c in _discardStackCards) if (c != null) Destroy(c);
            _discardStackCards.Clear();

            if (_discardBase != null && discardPile != null && discardPile.Count > 0)
            {
                if (_discardTopRenderer != null) _discardTopRenderer.gameObject.SetActive(false);
                Vector3 basePos = _discardBase.position;
                for (int i = 0; i < discardPile.Count; i++)
                {
                    var cardDef = discardPile[i];
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(slab.GetComponent<Collider>());
                    slab.name = $"StackedDiskarte_{i}_{cardDef?.CardName}";
                    slab.transform.SetParent(transform, false);
                    slab.transform.localScale = new Vector3(1.04f, 0.025f, 1.44f);
                    float yaw = ((i * 19) % 13) - 6f;
                    slab.transform.position = new Vector3(basePos.x, -0.28f + i * 0.028f, basePos.z);
                    slab.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    slab.GetComponent<MeshRenderer>().sharedMaterial = _cardBackMat;
                    if (cardDef != null && cardDef.ArtworkSprite != null)
                        CreateCardFaceQuad($"Face_{i}", slab.transform, cardDef.ArtworkSprite.texture);
                    _discardStackCards.Add(slab);
                }
            }
            else if (_discardTopRenderer != null)
            {
                _discardTopRenderer.gameObject.SetActive(topDiscard != null);
                if (topDiscard != null && topDiscard.ArtworkSprite != null)
                    _discardTopRenderer.sharedMaterial.mainTexture = topDiscard.ArtworkSprite.texture;
            }

            if (_weatherCardRenderer != null && activeWeather != null && activeWeather.ArtworkSprite != null)
            {
                _weatherCardRenderer.sharedMaterial.mainTexture = activeWeather.ArtworkSprite.texture;
            }

            if (_p1LockSlot != null) _p1LockSlot.gameObject.SetActive(showLockSlots);
            if (_p2LockSlot != null) _p2LockSlot.gameObject.SetActive(showLockSlots);
        }

        public void Play3DFlipReveal()
        {
            if (_p1LockSlot != null && _p1LockSlot.gameObject.activeSelf)
                StartCoroutine(FlipCardRoutine(_p1LockSlot));
            if (_p2LockSlot != null && _p2LockSlot.gameObject.activeSelf)
                StartCoroutine(FlipCardRoutine(_p2LockSlot));
        }

        private void Update()
        {
            for (int i = 0; i < _playerFanCards.Count && i < _playerFanBasePos.Count; i++)
            {
                var c = _playerFanCards[i];
                if (c == null) continue;
                Vector3 bp = _playerFanBasePos[i];
                bp.y += Mathf.Sin(Time.time * 2.2f + i * 0.7f) * 0.035f;
                c.transform.localPosition = bp;
            }
        }

        private IEnumerator FlipCardRoutine(Transform slot)
        {
            float t = 0f;
            float dur = 0.62f;
            Vector3 startPos = slot.position;
            Vector3 startScale = slot.localScale;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float lift = Mathf.Sin(u * Mathf.PI) * 1.15f;
                float scalePop = 1f + Mathf.Sin(u * Mathf.PI) * 0.35f;
                slot.position = startPos + Vector3.up * lift;
                slot.localScale = startScale * scalePop;
                slot.localRotation = Quaternion.Euler(0f, u * 360f, u * 180f);
                yield return null;
            }
            slot.position = startPos;
            slot.localScale = startScale;
            slot.localRotation = Quaternion.identity;
        }

        private Transform Create3DCardStack(string stackName, Vector3 pos, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = stackName;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.0f, 0.14f, 1.4f);
            go.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(color);
            return go.transform;
        }

        private MeshRenderer CreateCardFaceQuad(string quadName, Transform parent, Texture tex)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = quadName;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            var mat = DangalMaterials.CreateUnlitInstance(Color.white);
            if (tex != null) mat.mainTexture = tex;
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return mr;
        }
    }
}
