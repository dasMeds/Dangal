using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    /// <summary>
    /// Scrollable pixel-art parchment/ledger Changelog modal backed by StreamingAssets/changelog.json.
    /// </summary>
    public class ChangelogPanelView : MonoBehaviour
    {
        [Serializable]
        private class ChangelogRoot
        {
            public List<VersionEntry> versions = new List<VersionEntry>();
        }

        [Serializable]
        private class VersionEntry
        {
            public string version;
            public string date;
            public string title;
            public List<CategoryEntry> categories = new List<CategoryEntry>();
        }

        [Serializable]
        private class CategoryEntry
        {
            public string name;
            public List<string> items = new List<string>();
        }

        private GameObject _rootModal;
        private Transform _tabsRow;
        private TextMeshProUGUI _bodyText;
        private ScrollRect _scrollRect;
        private ChangelogRoot _data;
        private readonly List<Button> _tabButtons = new List<Button>();

        public bool IsOpen => _rootModal != null && _rootModal.activeSelf;

        public void Build(Transform canvasRoot)
        {
            LoadData();

            _rootModal = new GameObject("ChangelogModalBackdrop");
            _rootModal.transform.SetParent(canvasRoot, false);
            var bgRt = _rootModal.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = _rootModal.AddComponent<Image>();
            bgImg.color = new Color(0.02f, 0.02f, 0.02f, 0.72f);

            var panel = PixelUITheme.CreatePixelPanel(
                "ChangelogPanel", _rootModal.transform,
                PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f),
                Vector2.zero, Vector2.zero);

            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -48f), new Vector2(-12f, -10f));
            var hTxt = PixelUITheme.CreatePixelText("Title", header.transform,
                $"<b>DANGAL PATCH NOTES & CHANGELOG  (v{Application.version})</b>", 15f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            hTxt.rectTransform.offsetMin = new Vector2(12f, 2f);

            var closeBtn = PixelUITheme.CreatePixelButton("CloseBtn", header.transform, "X CLOSE", PixelUITheme.CrimsonBtn, 12f);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0.5f);
            cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.sizeDelta = new Vector2(90f, 28f);
            cRt.anchoredPosition = new Vector2(-8f, 0f);
            closeBtn.onClick.AddListener(Hide);

            // Version Tabs Row
            var tabsGo = new GameObject("TabsRow");
            tabsGo.transform.SetParent(panel.transform, false);
            var tabsRt = tabsGo.AddComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.offsetMin = new Vector2(16f, -90f);
            tabsRt.offsetMax = new Vector2(-16f, -54f);
            var hlg = tabsGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            _tabsRow = tabsGo.transform;

            // Scrollable Parchment Ledger
            var scrollFrame = PixelUITheme.CreatePixelPanel(
                "ScrollLedger", panel.transform,
                new Color(0.13f, 0.11f, 0.09f, 0.98f), PixelUITheme.GoldTrim,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(16f, 16f), new Vector2(-16f, -98f));

            var scrollGo = new GameObject("ScrollView");
            scrollGo.transform.SetParent(scrollFrame.transform, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(8f, 8f);
            scrollRt.offsetMax = new Vector2(-8f, -8f);
            _scrollRect = scrollGo.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.scrollSensitivity = 28f;

            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            var vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            _scrollRect.viewport = vpRt;

            var content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            var csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 12);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            _scrollRect.content = contentRt;

            _bodyText = PixelUITheme.CreatePixelText("Body", content.transform, "", 13.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _bodyText.textWrappingMode = TextWrappingModes.Normal;

            BuildTabs();
            if (_data.versions.Count > 0) ShowVersion(0);
            _rootModal.SetActive(false);
        }

        public void Show()
        {
            if (_rootModal == null) return;
            _rootModal.SetActive(true);
            _rootModal.transform.SetAsLastSibling();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            if (_rootModal != null) _rootModal.SetActive(false);
        }

        private void BuildTabs()
        {
            _tabButtons.Clear();
            if (_tabsRow == null || _data == null) return;
            for (int i = 0; i < _data.versions.Count; i++)
            {
                int idx = i;
                var v = _data.versions[i];
                var btn = PixelUITheme.CreatePixelButton($"Tab_{v.version}", _tabsRow, v.version, i == 0 ? PixelUITheme.CobaltBtn : PixelUITheme.PlaqueDark, 13f);
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 110f;
                btn.onClick.AddListener(() => ShowVersion(idx));
                _tabButtons.Add(btn);
            }
        }

        private void ShowVersion(int idx)
        {
            if (_data == null || idx < 0 || idx >= _data.versions.Count) return;
            var v = _data.versions[idx];
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"<size=17><color=#F5C451><b>{v.version} — {v.title}</b></color></size>");
            sb.AppendLine($"<size=11><color=#B5A890>Released: {v.date}</color></size>\n");

            foreach (var cat in v.categories)
            {
                sb.AppendLine($"<color=#88D498><b>[ {cat.name.ToUpperInvariant()} ]</b></color>");
                foreach (var item in cat.items)
                    sb.AppendLine($"  • {item}");
                sb.AppendLine();
            }

            if (_bodyText != null) _bodyText.text = sb.ToString();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;

            for (int i = 0; i < _tabButtons.Count; i++)
            {
                var img = _tabButtons[i].GetComponent<Image>();
                if (img != null)
                    img.sprite = PixelUITheme.GetNineSliceFrame(PixelUITheme.GoldTrim, i == idx ? PixelUITheme.CobaltBtn : PixelUITheme.PlaqueDark);
            }
        }

        private void LoadData()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "changelog.json");
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    _data = JsonUtility.FromJson<ChangelogRoot>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Failed to parse changelog.json: {ex.Message}");
                }
            }

            if (_data == null || _data.versions == null || _data.versions.Count == 0)
            {
                _data = new ChangelogRoot
                {
                    versions = new List<VersionEntry>
                    {
                        new VersionEntry
                        {
                            version = $"v{Application.version}",
                            date = "2026-12-10",
                            title = "DANGAL Release",
                            categories = new List<CategoryEntry>
                            {
                                new CategoryEntry
                                {
                                    name = "Notes",
                                    items = new List<string> { "See CHANGELOG.md in the project root for full patch history." }
                                }
                            }
                        }
                    }
                };
            }
        }
    }
}
