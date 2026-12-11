using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    /// <summary>
    /// Sleek, compact, semi-transparent dark Changelog detail modal backed by StreamingAssets/changelog.json.
    /// Also exposes release summaries for the Main Menu vertical release feed (+ major / - minor).
    /// </summary>
    public class ChangelogPanelView : MonoBehaviour
    {
        public struct ReleaseSummary
        {
            public int Index;
            public string Version;
            public string Title;
            public bool IsMajor;
        }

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
            public bool isMajor;
            public List<CategoryEntry> categories = new List<CategoryEntry>();
        }

        [Serializable]
        private class CategoryEntry
        {
            public string name;
            public List<string> items = new List<string>();
        }

        private GameObject _rootModal;
        private TextMeshProUGUI _headerTitle;
        private TextMeshProUGUI _bodyText;
        private ScrollRect _scrollRect;
        private ChangelogRoot _data;

        public bool IsOpen => _rootModal != null && _rootModal.activeSelf;

        public List<ReleaseSummary> GetSummaries()
        {
            if (_data == null) LoadData();
            var list = new List<ReleaseSummary>();
            for (int i = 0; i < _data.versions.Count; i++)
            {
                var v = _data.versions[i];
                list.Add(new ReleaseSummary
                {
                    Index = i,
                    Version = v.version,
                    Title = v.title,
                    IsMajor = v.isMajor
                });
            }
            return list;
        }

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
            bgImg.color = new Color(0.01f, 0.01f, 0.02f, 0.45f);

            // Clicking outside the modal closes it
            var bgBtn = _rootModal.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(Hide);

            // Smaller, sleek semi-transparent dark glass modal
            var panel = new GameObject("ChangelogPanel");
            panel.transform.SetParent(_rootModal.transform, false);
            var pRt = panel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.18f, 0.12f);
            pRt.anchorMax = new Vector2(0.82f, 0.88f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            var pImg = panel.AddComponent<Image>();
            pImg.color = new Color(0.16f, 0.19f, 0.23f, 0.92f);
            var pOut = panel.AddComponent<Outline>();
            pOut.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.85f);
            pOut.effectDistance = new Vector2(1f, -1f);

            // Title bar
            _headerTitle = PixelUITheme.CreatePixelText("Title", panel.transform,
                "<b>RELEASE NOTES</b>", 20f, Color.white, TextAlignmentOptions.MidlineLeft);
            _headerTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            _headerTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            _headerTitle.rectTransform.offsetMin = new Vector2(24f, -54f);
            _headerTitle.rectTransform.offsetMax = new Vector2(-24f, -12f);

            // Subtle gold divider line
            var divider = new GameObject("Divider");
            divider.transform.SetParent(panel.transform, false);
            var dRt = divider.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 1f);
            dRt.anchorMax = new Vector2(1f, 1f);
            dRt.offsetMin = new Vector2(22f, -58f);
            dRt.offsetMax = new Vector2(-22f, -56f);
            divider.AddComponent<Image>().color = new Color(0.86f, 0.67f, 0.28f, 0.45f);

            // Scrollable translucent content area
            var scrollGo = new GameObject("ScrollView");
            scrollGo.transform.SetParent(panel.transform, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(20f, 64f);
            scrollRt.offsetMax = new Vector2(-20f, -66f);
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
            vlg.padding = new RectOffset(6, 6, 4, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            _scrollRect.content = contentRt;

            _bodyText = PixelUITheme.CreatePixelText("Body", content.transform, "", 16.5f, new Color(0.92f, 0.91f, 0.88f, 1f), TextAlignmentOptions.TopLeft);
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.lineSpacing = 6f;

            // Centered subtle CLOSE button at bottom
            var closeGo = new GameObject("CloseBtn");
            closeGo.transform.SetParent(panel.transform, false);
            var cRt = closeGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.32f, 0f);
            cRt.anchorMax = new Vector2(0.68f, 0f);
            cRt.offsetMin = new Vector2(0f, 14f);
            cRt.offsetMax = new Vector2(0f, 48f);
            var cImg = closeGo.AddComponent<Image>();
            cImg.color = new Color(0.12f, 0.12f, 0.14f, 0.85f);
            var cOut = closeGo.AddComponent<Outline>();
            cOut.effectColor = new Color(0.55f, 0.52f, 0.45f, 0.55f);
            var closeBtn = closeGo.AddComponent<Button>();
            closeBtn.onClick.AddListener(Hide);
            PixelUITheme.CreatePixelText("CloseTxt", closeGo.transform, "CLOSE", 14.5f, PixelUITheme.TextLight, TextAlignmentOptions.Center);

            if (_data.versions.Count > 0) ShowVersion(0);
            _rootModal.SetActive(false);
        }

        public void Show()
        {
            ShowVersionByIndex(0);
        }

        public void ShowVersionByIndex(int idx)
        {
            if (_rootModal == null) return;
            ShowVersion(idx);
            _rootModal.SetActive(true);
            _rootModal.transform.SetAsLastSibling();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            if (_rootModal != null) _rootModal.SetActive(false);
        }

        private void ShowVersion(int idx)
        {
            if (_data == null || idx < 0 || idx >= _data.versions.Count) return;
            var v = _data.versions[idx];
            if (_headerTitle != null)
                _headerTitle.text = $"<b>{v.version.ToUpperInvariant()}</b>  <color=#DFCFA6><size=16>({v.title})</size></color>";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"<size=13.5><color=#B5AFA2>Released {v.date}</color></size>\n");
            foreach (var cat in v.categories)
            {
                sb.AppendLine($"<size=18><color=#FFD766><b>{cat.name}</b></color></size>");
                foreach (var item in cat.items)
                    sb.AppendLine($"  • {item}");
                sb.AppendLine();
            }

            if (_bodyText != null) _bodyText.text = sb.ToString();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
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
                            version = $"Release {Application.version}",
                            date = "2026-12-10",
                            title = "DANGAL Release",
                            isMajor = true,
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
