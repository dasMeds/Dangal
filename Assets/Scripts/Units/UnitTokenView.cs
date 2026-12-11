using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.Units
{
    /// <summary>
    /// 2D flat tabletop token visual positioned on top of a 3D hex tile.
    /// No 3D character models or skeletal rigs.
    /// </summary>
    public class UnitTokenView : MonoBehaviour
    {
        public UnitInstance Unit { get; private set; }

        private SpriteRenderer _tokenRenderer;
        private SpriteRenderer _frameRenderer;
        private SpriteRenderer _selectionRing;
        private TextMeshPro _hpText;
        private TextMeshPro _attritionText;
        private TextMeshPro _labelText;
        private TextMeshPro _ownerBadge;
        private bool _hideHudLabels;

        private Vector3 _targetWorldPos;
        private bool _isSelected;
        private float _pulseTime;
        private Coroutine _moveRoutine;

        public void Initialize(UnitInstance unit, Sprite tokenSprite, Sprite circleSprite, Vector3 worldPos)
        {
            Unit = unit;
            _targetWorldPos = worldPos;
            transform.position = worldPos;

            // Tabletop flat-token disc tilted slightly toward isometric camera for crisp readability
            // For Kampamento structures, float cleanly above the 3D stronghold so there is zero clipping
            var discRoot = new GameObject("TokenDisc");
            discRoot.transform.SetParent(transform, false);
            bool isCommander = unit.Definition.Type == UnitType.CommandUnit;
            discRoot.transform.localPosition = unit.IsStructure
                ? new Vector3(0f, 0.92f, 0f)
                : (isCommander ? new Vector3(0f, 0.78f, 0f) : new Vector3(0f, 0.18f, 0f));
            discRoot.transform.localRotation = Quaternion.Euler(48f, 45f, 0f);
            if (unit.IsStructure) discRoot.transform.localScale = Vector3.one * 0.68f;
            else if (isCommander) discRoot.transform.localScale = Vector3.one * 0.60f;

            if (isCommander)
                BuildCommander3DModel(unit.Owner);

            // Selection ring
            // Hexagonal selection outline (matches flat-top hex troop cutout)
            var selGo = new GameObject("SelectionRing");
            selGo.transform.SetParent(discRoot.transform, false);
            selGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            selGo.transform.localScale = Vector3.one * 1.18f;
            _selectionRing = selGo.AddComponent<SpriteRenderer>();
            _selectionRing.sprite = circleSprite;
            _selectionRing.color = new Color(1f, 0.88f, 0.25f, 0.98f);
            _selectionRing.sortingOrder = 4;
            selGo.SetActive(false);

            // Tight hexagonal faction border frame
            var frameGo = new GameObject("FactionFrame");
            frameGo.transform.SetParent(discRoot.transform, false);
            frameGo.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            frameGo.transform.localScale = Vector3.one * (unit.IsStructure ? 1.10f : 1.06f);
            _frameRenderer = frameGo.AddComponent<SpriteRenderer>();
            _frameRenderer.sprite = circleSprite;
            _frameRenderer.color = GetFactionColor(unit.Owner);
            _frameRenderer.sortingOrder = 5;

            // 2D Token artwork sprite (team-colored Red/Blue manifest sprite, normalized to consistent size)
            var teamSprite = DangalDataRegistry.GetTeamUnitSprite(unit.Definition.Type, unit.Owner) ?? tokenSprite;
            var artGo = new GameObject("TokenArt");
            artGo.transform.SetParent(discRoot.transform, false);
            float normScale = 0.85f;
            if (teamSprite != null && teamSprite.bounds.size.x > 0.01f)
            {
                float maxDim = Mathf.Max(teamSprite.bounds.size.x, teamSprite.bounds.size.y);
                normScale = (unit.IsStructure ? 0.95f : 0.98f) / maxDim;
            }
            artGo.transform.localScale = Vector3.one * normScale;
            _tokenRenderer = artGo.AddComponent<SpriteRenderer>();
            _tokenRenderer.sprite = teamSprite;
            _tokenRenderer.sortingOrder = 6;

            // Clear Owner Tag (P1, P2 (AI), P2, or P1-A/P2-A in 2v2)
            string ownerTag = unit.Owner == Faction.Player1
                ? (GameSessionConfig.Mode == GameMode.Campaign2v2 ? "P1-A" : "P1")
                : (GameSessionConfig.Mode == GameMode.SinglePlayerAI ? "P2 (AI)" : (GameSessionConfig.Mode == GameMode.Campaign2v2 ? "P2-A" : "P2"));
            Color ownerColor = unit.Owner == Faction.Player1 ? new Color(1f, 0.86f, 0.35f) : new Color(0.55f, 0.92f, 1f);
            _ownerBadge = CreateWorldLabel("OwnerBadge", discRoot.transform, new Vector3(-0.34f, 0.44f, -0.02f), 1.85f, ownerColor);
            _ownerBadge.text = ownerTag;

            // Short Unit Code / Name badge
            _labelText = CreateWorldLabel("UnitBadge", discRoot.transform, new Vector3(0f, -0.44f, -0.02f), 2.1f, Color.white);
            _labelText.text = GetShortLabel(unit.Definition.Type);

            // HP indicator
            _hpText = CreateWorldLabel("HPBadge", discRoot.transform, new Vector3(0.36f, 0.36f, -0.02f), 2.5f, new Color(0.95f, 0.98f, 0.85f));
            // Attrition indicator
            _attritionText = CreateWorldLabel("AttritionBadge", discRoot.transform, new Vector3(-0.36f, 0.36f, -0.02f), 2.3f, new Color(1f, 0.45f, 0.25f));

            RefreshVisuals();
        }

        public void SetShowHudLabels(bool show)
        {
            _hideHudLabels = !show;
            if (_ownerBadge != null) _ownerBadge.gameObject.SetActive(show);
            if (_labelText != null) _labelText.gameObject.SetActive(show);
            if (_hpText != null) _hpText.gameObject.SetActive(show);
            if (_attritionText != null) _attritionText.gameObject.SetActive(show && Unit != null && Unit.AttritionTokens > 0);
        }

        private void BuildCommander3DModel(Faction owner)
        {
            var shader = DangalMaterials.GetLitTemplate().shader;
            var root = new GameObject("CommanderMiniature3D");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            root.transform.localRotation = Quaternion.Euler(0f, owner == Faction.Player1 ? 0f : 180f, 0f);

            Color factionCol = owner == Faction.Player1 ? new Color(0.82f, 0.16f, 0.16f) : new Color(0.16f, 0.38f, 0.74f);
            Color gold = new Color(0.92f, 0.74f, 0.24f);
            Color horseCol = owner == Faction.Player1 ? new Color(0.42f, 0.24f, 0.14f) : new Color(0.20f, 0.20f, 0.22f);
            Color uniform = owner == Faction.Player1 ? new Color(0.86f, 0.82f, 0.72f) : new Color(0.24f, 0.34f, 0.48f);

            // Gold-rimmed Command Pedestal
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(plinth.GetComponent<Collider>());
            plinth.transform.SetParent(root.transform, false);
            plinth.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            plinth.transform.localScale = new Vector3(0.56f, 0.03f, 0.56f);
            plinth.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(gold);

            var innerPlinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(innerPlinth.GetComponent<Collider>());
            innerPlinth.transform.SetParent(root.transform, false);
            innerPlinth.transform.localPosition = new Vector3(0f, 0.048f, 0f);
            innerPlinth.transform.localScale = new Vector3(0.48f, 0.02f, 0.48f);
            innerPlinth.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(factionCol);

            // Warhorse body, neck, head, legs
            SpawnPart(root.transform, "HorseBody", new Vector3(0.18f, 0.16f, 0.36f), new Vector3(0f, 0.21f, 0f), Quaternion.identity, horseCol, shader);
            SpawnPart(root.transform, "HorseNeck", new Vector3(0.11f, 0.18f, 0.12f), new Vector3(0f, 0.31f, 0.16f), Quaternion.Euler(26f, 0f, 0f), horseCol, shader);
            SpawnPart(root.transform, "HorseHead", new Vector3(0.09f, 0.09f, 0.16f), new Vector3(0f, 0.38f, 0.24f), Quaternion.Euler(18f, 0f, 0f), horseCol, shader);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    SpawnPart(root.transform, "HorseLeg", new Vector3(0.045f, 0.15f, 0.045f), new Vector3(lx * 0.06f, 0.11f, lz * 0.12f), Quaternion.identity, horseCol, shader);

            // Officer Rider (Torso, Hat, Raised Saber)
            SpawnPart(root.transform, "RiderTorso", new Vector3(0.14f, 0.19f, 0.12f), new Vector3(0f, 0.37f, -0.01f), Quaternion.identity, uniform, shader);
            SpawnPart(root.transform, "RiderSash", new Vector3(0.15f, 0.06f, 0.13f), new Vector3(0f, 0.36f, -0.01f), Quaternion.Euler(0f, 0f, 12f), factionCol, shader);
            SpawnPart(root.transform, "RiderHead", new Vector3(0.10f, 0.10f, 0.10f), new Vector3(0f, 0.50f, -0.01f), Quaternion.identity, new Color(0.84f, 0.68f, 0.54f), shader);
            SpawnPart(root.transform, "RiderHat", new Vector3(0.18f, 0.05f, 0.18f), new Vector3(0f, 0.56f, -0.01f), Quaternion.identity, gold, shader);
            SpawnPart(root.transform, "RiderSaber", new Vector3(0.025f, 0.24f, 0.025f), new Vector3(0.11f, 0.49f, 0.06f), Quaternion.Euler(22f, 0f, -18f), new Color(0.88f, 0.90f, 0.94f), shader);

            // Command Standard Flagpole behind rider
            SpawnPart(root.transform, "CmdPole", new Vector3(0.025f, 0.56f, 0.025f), new Vector3(-0.14f, 0.34f, -0.14f), Quaternion.identity, gold, shader);
            SpawnPart(root.transform, "CmdPennant", new Vector3(0.02f, 0.13f, 0.22f), new Vector3(-0.14f, 0.54f, -0.25f), Quaternion.identity, factionCol, shader);
        }

        private static void SpawnPart(Transform parent, string name, Vector3 scale, Vector3 pos, Quaternion rot, Color col, Shader shader)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(col);
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (_selectionRing != null)
                _selectionRing.gameObject.SetActive(selected);
        }

        public void MoveToPosition(Vector3 newWorldPos, TerrainType destTerrain = TerrainType.Kapatagan, System.Action onArrived = null)
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(SmoothGroundedMoveCoroutine(newWorldPos, destTerrain, onArrived));
        }

        public void MoveAlongPath(System.Collections.Generic.List<Vector3> worldWaypoints, TerrainType destTerrain = TerrainType.Kapatagan, System.Action onArrived = null)
        {
            if (worldWaypoints == null || worldWaypoints.Count == 0)
            {
                onArrived?.Invoke();
                return;
            }
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(TraversePathCoroutine(worldWaypoints, destTerrain, onArrived));
        }

        public void PlayAttackLunge(Vector3 targetWorldPos)
        {
            StartCoroutine(LungeCoroutine(targetWorldPos));
        }

        public void PlayRangedRecoil(Vector3 targetWorldPos)
        {
            StartCoroutine(RangedRecoilCoroutine(targetWorldPos));
        }

        public void PlayArtilleryFire(Vector3 targetWorldPos)
        {
            StartCoroutine(ArtilleryRecoilCoroutine(targetWorldPos));
        }

        public void PlayRiverRecoil(Vector3 riverPos, Vector3 originPos)
        {
            StartCoroutine(RecoilCoroutine(riverPos, originPos));
        }

        public void SetStealthVisual(bool stealthed)
        {
            if (_tokenRenderer == null) return;
            Color c = _tokenRenderer.color;
            c.a = stealthed ? 0.48f : 1f;
            _tokenRenderer.color = c;
        }

        private IEnumerator SmoothGroundedMoveCoroutine(Vector3 destPos, TerrainType destTerrain, System.Action onArrived)
        {
            _targetWorldPos = destPos;
            Vector3 start = transform.position;
            float dist = Vector3.Distance(start, destPos);
            float dur = Mathf.Clamp(dist * 0.90f, 1.35f, 2.80f);
            float elapsed = 0f;
            float nextPuffTime = 0.18f;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float raw = Mathf.Clamp01(elapsed / dur);
                // Gradual ease-in-out
                float u = raw * raw * (3f - 2f * raw);
                Vector3 p = Vector3.Lerp(start, destPos, u);
                // Subtle grounded marching step (no flying)
                p.y += Mathf.Abs(Mathf.Sin(raw * Mathf.PI * 4f)) * 0.045f;
                transform.position = p;

                if (elapsed >= nextPuffTime)
                {
                    nextPuffTime += 0.22f;
                    var vfx = Combat.CombatVFXController.Instance;
                    if (vfx != null)
                        vfx.PlayMoveTrail(p, destTerrain);
                    else
                        StartCoroutine(SpawnMoveEffectPuff(p, destTerrain));
                }
                yield return null;
            }

            transform.position = destPos;
            _moveRoutine = null;
            onArrived?.Invoke();
        }

        private IEnumerator TraversePathCoroutine(System.Collections.Generic.List<Vector3> waypoints, TerrainType destTerrain, System.Action onArrived)
        {
            foreach (var wp in waypoints)
            {
                yield return SmoothGroundedMoveCoroutine(wp, destTerrain, null);
            }
            _moveRoutine = null;
            onArrived?.Invoke();
        }

        private IEnumerator SpawnMoveEffectPuff(Vector3 groundPos, TerrainType terrain)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(puff.GetComponent<Collider>());
            puff.name = "VFX_MoveStep";
            Vector3 start = groundPos + new Vector3(Random.Range(-0.12f, 0.12f), 0.06f, Random.Range(-0.12f, 0.12f));
            puff.transform.position = start;

            Color c = terrain switch
            {
                TerrainType.Ilog => new Color(0.55f, 0.82f, 0.98f, 0.72f),
                TerrainType.Kasukalan => new Color(0.28f, 0.56f, 0.24f, 0.72f),
                _ => new Color(0.76f, 0.68f, 0.54f, 0.65f)
            };
            var mat = DangalMaterials.CreateUnlitInstance(c);
            puff.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.55f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = terrain == TerrainType.Ilog ? Mathf.Lerp(0.18f, 0.58f, u) : Mathf.Lerp(0.14f, 0.42f, u);
                puff.transform.localScale = terrain == TerrainType.Ilog ? new Vector3(s, 0.04f, s) : Vector3.one * s;
                puff.transform.position = start + Vector3.up * (terrain == TerrainType.Ilog ? 0.02f : u * 0.28f);
                Color cur = c;
                cur.a = c.a * (1f - u);
                mat.color = cur;
                yield return null;
            }
            Destroy(puff);
            Destroy(mat);
        }

        private IEnumerator LungeCoroutine(Vector3 targetWorldPos)
        {
            Vector3 start = _targetWorldPos;
            Vector3 dir = (targetWorldPos - start);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            Vector3 windup = start - dir * 0.18f;
            Vector3 strike = Vector3.Lerp(start, targetWorldPos, 0.45f) + Vector3.up * 0.14f;

            // Wind-up
            float t = 0f;
            while (t < 0.20f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, windup, t / 0.20f);
                yield return null;
            }
            // Strike lunge
            t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                float u = t / 0.22f;
                transform.position = Vector3.Lerp(windup, strike, u * u);
                yield return null;
            }
            // Return
            t = 0f;
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(strike, start, t / 0.28f);
                yield return null;
            }
            transform.position = start;
        }

        private IEnumerator RangedRecoilCoroutine(Vector3 targetWorldPos)
        {
            Vector3 start = _targetWorldPos;
            Vector3 dir = (targetWorldPos - start);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            Vector3 kickback = start - dir * 0.22f + Vector3.up * 0.06f;

            float t = 0f;
            while (t < 0.14f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, kickback, t / 0.14f);
                yield return null;
            }
            t = 0f;
            while (t < 0.30f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(kickback, start, t / 0.30f);
                yield return null;
            }
            transform.position = start;
        }

        private IEnumerator ArtilleryRecoilCoroutine(Vector3 targetWorldPos)
        {
            Vector3 start = _targetWorldPos;
            Vector3 dir = (targetWorldPos - start);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            Vector3 heavyKick = start - dir * 0.34f + Vector3.up * 0.10f;

            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, heavyKick, t / 0.18f);
                yield return null;
            }
            t = 0f;
            while (t < 0.42f)
            {
                t += Time.deltaTime;
                float u = t / 0.42f;
                Vector3 jitter = new Vector3(Mathf.Sin(u * 35f) * 0.03f * (1f - u), 0f, 0f);
                transform.position = Vector3.Lerp(heavyKick, start, u) + jitter;
                yield return null;
            }
            transform.position = start;
        }

        private IEnumerator RecoilCoroutine(Vector3 riverPos, Vector3 originPos)
        {
            Vector3 mid = Vector3.Lerp(originPos, riverPos, 0.45f);
            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(originPos, mid, t / 0.15f);
                yield return null;
            }
            t = 0f;
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(mid, originPos, t / 0.18f);
                yield return null;
            }
            transform.position = originPos;
        }

        public void RefreshVisuals()
        {
            if (Unit == null) return;
            if (_hpText != null)
                _hpText.text = $"{Unit.CurrentHp}/{Unit.EffectiveMaxHp}";
            if (_attritionText != null)
                _attritionText.text = Unit.AttritionTokens > 0 ? $"A:{Unit.AttritionTokens}" : "";
            if (_frameRenderer != null)
                _frameRenderer.color = GetFactionColor(Unit.Owner);
        }

        public void PlayDamagePopup(int dmg, string customText = null)
        {
            SpawnIndependentPopup(customText ?? $"-{dmg}", new Color(1f, 0.25f, 0.2f));
        }

        public void PlayHealPopup(string text)
        {
            SpawnIndependentPopup(text, new Color(0.35f, 0.95f, 0.45f));
        }

        private void SpawnIndependentPopup(string text, Color color)
        {
            var go = new GameObject("FloatingDamage");
            go.transform.position = transform.position + Vector3.up * 0.65f;
            go.transform.rotation = Quaternion.Euler(38f, 45f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 4.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 20;

            var runner = go.AddComponent<FloatingPopupRunner>();
            runner.Init(tmp, color, 0.85f);
        }

        private sealed class FloatingPopupRunner : MonoBehaviour
        {
            private TextMeshPro _tmp;
            private Color _col;
            private float _dur;
            private float _elapsed;
            private Vector3 _start;

            public void Init(TextMeshPro tmp, Color col, float dur)
            {
                _tmp = tmp;
                _col = col;
                _dur = dur;
                _start = transform.position;
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, _dur));
                transform.position = _start + Vector3.up * (t * 0.78f);
                if (_tmp != null)
                {
                    Color c = _col;
                    c.a = 1f - t;
                    _tmp.color = c;
                }
                if (_elapsed >= _dur)
                    Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (_moveRoutine == null)
                transform.position = Vector3.Lerp(transform.position, _targetWorldPos, Time.deltaTime * 10f);
            if (_isSelected && _selectionRing != null)
            {
                _pulseTime += Time.deltaTime * 4f;
                float s = 1.14f + Mathf.Sin(_pulseTime) * 0.08f;
                _selectionRing.transform.localScale = Vector3.one * s;
            }
        }

        private TextMeshPro CreateWorldLabel(string name, Transform parent, Vector3 localPos, float fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 10;
            tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.5f);
            return tmp;
        }

        private static Color GetFactionColor(Faction owner)
        {
            return owner switch
            {
                Faction.Player1 => new Color(0.80f, 0.18f, 0.16f),
                Faction.Player2 => new Color(0.18f, 0.42f, 0.78f),
                _ => Color.gray
            };
        }

        private static string GetShortLabel(UnitType type)
        {
            return type switch
            {
                UnitType.MakabebeScouts => "SCOUT",
                UnitType.MgaTulisan => "TULISAN",
                UnitType.Mangangaso => "SNIPER",
                UnitType.Lantaka => "LANTAKA",
                UnitType.Tiradores => "TIRADOR",
                UnitType.Sandatahan => "SANDATA",
                UnitType.Inhinyero => "ENG",
                UnitType.GuwardiyaSibil => "GUWARD",
                UnitType.Kabalyero => "CAV",
                UnitType.CommandUnit => "CMD",
                UnitType.Kampamento => "HQ",
                _ => "UNIT"
            };
        }
    }
}
