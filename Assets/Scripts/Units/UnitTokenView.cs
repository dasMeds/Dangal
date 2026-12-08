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

        private Vector3 _targetWorldPos;
        private bool _isSelected;
        private float _pulseTime;

        public void Initialize(UnitInstance unit, Sprite tokenSprite, Sprite circleSprite, Vector3 worldPos)
        {
            Unit = unit;
            _targetWorldPos = worldPos;
            transform.position = worldPos;

            // Tabletop flat-token disc tilted slightly toward isometric camera for crisp readability
            var discRoot = new GameObject("TokenDisc");
            discRoot.transform.SetParent(transform, false);
            discRoot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            discRoot.transform.localRotation = Quaternion.Euler(52f, 45f, 0f);

            // Selection ring
            var selGo = new GameObject("SelectionRing");
            selGo.transform.SetParent(discRoot.transform, false);
            selGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            selGo.transform.localScale = Vector3.one * 1.18f;
            _selectionRing = selGo.AddComponent<SpriteRenderer>();
            _selectionRing.sprite = circleSprite;
            _selectionRing.color = new Color(1f, 0.88f, 0.25f, 0.9f);
            _selectionRing.sortingOrder = 1;
            selGo.SetActive(false);

            // Faction frame
            var frameGo = new GameObject("FactionFrame");
            frameGo.transform.SetParent(discRoot.transform, false);
            frameGo.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            frameGo.transform.localScale = Vector3.one * (unit.IsStructure ? 1.15f : 0.96f);
            _frameRenderer = frameGo.AddComponent<SpriteRenderer>();
            _frameRenderer.sprite = circleSprite;
            _frameRenderer.color = GetFactionColor(unit.Owner);
            _frameRenderer.sortingOrder = 2;

            // 2D Token artwork sprite
            var artGo = new GameObject("TokenArt");
            artGo.transform.SetParent(discRoot.transform, false);
            artGo.transform.localScale = Vector3.one * (unit.IsStructure ? 0.92f : 0.78f);
            _tokenRenderer = artGo.AddComponent<SpriteRenderer>();
            _tokenRenderer.sprite = tokenSprite;
            _tokenRenderer.sortingOrder = 3;

            // Short Unit Code / Name badge
            _labelText = CreateWorldLabel("UnitBadge", discRoot.transform, new Vector3(0f, -0.44f, -0.02f), 2.1f, Color.white);
            _labelText.text = GetShortLabel(unit.Definition.Type);

            // HP indicator
            _hpText = CreateWorldLabel("HPBadge", discRoot.transform, new Vector3(0.36f, 0.36f, -0.02f), 2.5f, new Color(0.95f, 0.98f, 0.85f));
            // Attrition indicator
            _attritionText = CreateWorldLabel("AttritionBadge", discRoot.transform, new Vector3(-0.36f, 0.36f, -0.02f), 2.3f, new Color(1f, 0.45f, 0.25f));

            RefreshVisuals();
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (_selectionRing != null)
                _selectionRing.gameObject.SetActive(selected);
        }

        public void MoveToPosition(Vector3 newWorldPos)
        {
            _targetWorldPos = newWorldPos;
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
            StartCoroutine(SpawnFloatingText(customText ?? $"-{dmg}", new Color(1f, 0.25f, 0.2f)));
        }

        public void PlayHealPopup(string text)
        {
            StartCoroutine(SpawnFloatingText(text, new Color(0.35f, 0.95f, 0.45f)));
        }

        private IEnumerator SpawnFloatingText(string text, Color color)
        {
            var go = new GameObject("FloatingDamage");
            go.transform.position = transform.position + Vector3.up * 0.6f;
            go.transform.rotation = Quaternion.Euler(38f, 45f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 4.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 20;

            float elapsed = 0f;
            float dur = 0.85f;
            Vector3 start = go.transform.position;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / dur;
                go.transform.position = start + Vector3.up * (t * 0.75f);
                color.a = 1f - t;
                tmp.color = color;
                yield return null;
            }
            Destroy(go);
        }

        private void Update()
        {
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
