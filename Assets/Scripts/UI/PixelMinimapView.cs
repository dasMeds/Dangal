using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.UI
{
    /// <summary>
    /// Collapsible Pixel Minimap rendering terrain, Kampamentos, Baryos, and Red/Blue units
    /// onto a small FilterMode.Point Texture2D in the bottom-right corner.
    /// </summary>
    public class PixelMinimapView : MonoBehaviour
    {
        private GameObject _panel;
        private RawImage _mapImage;
        private Texture2D _tex;
        private const int TexSize = 64;

        public void Build(Transform canvasTransform)
        {
            _panel = PixelUITheme.CreatePixelPanel("PixelMinimap", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 76), new Vector2(-8, 218));

            var hdr = PixelUITheme.CreatePixelPanel("Hdr", _panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -20), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", hdr.transform, "<b>MINIMAP</b>", 9.5f, PixelUITheme.GoldSoft, TMPro.TextAlignmentOptions.Center);

            var imgGo = new GameObject("MapTex");
            imgGo.transform.SetParent(_panel.transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(5, 5);
            rt.offsetMax = new Vector2(-5, -22);
            _mapImage = imgGo.AddComponent<RawImage>();

            _tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };
            _mapImage.texture = _tex;
        }

        public void SetVisible(bool visible)
        {
            if (_panel != null) _panel.SetActive(visible);
        }

        public void Refresh(GridManager grid, UnitManager units)
        {
            if (_tex == null || grid == null || grid.Tiles.Count == 0) return;

            var bg = new Color32(18, 22, 18, 255);
            var pixels = new Color32[TexSize * TexSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var kvp in grid.Tiles)
            {
                Vector3 p = kvp.Value.transform.position;
                if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z; if (p.z > maxZ) maxZ = p.z;
            }
            float spanX = Mathf.Max(1f, maxX - minX);
            float spanZ = Mathf.Max(1f, maxZ - minZ);

            foreach (var kvp in grid.Tiles)
            {
                var t = kvp.Value;
                Vector3 p = t.transform.position;
                int px = Mathf.Clamp(Mathf.RoundToInt(((p.x - minX) / spanX) * (TexSize - 8)) + 4, 2, TexSize - 3);
                int py = Mathf.Clamp(Mathf.RoundToInt(((p.z - minZ) / spanZ) * (TexSize - 8)) + 4, 2, TexSize - 3);
                Color32 c = t.Terrain switch
                {
                    TerrainType.Ilog => new Color32(55, 130, 195, 255),
                    TerrainType.Kasukalan => new Color32(42, 96, 48, 255),
                    TerrainType.Burol => new Color32(150, 126, 86, 255),
                    TerrainType.Baryo => t.OwnerFaction == Faction.Player1 ? new Color32(220, 75, 65, 255)
                                       : (t.OwnerFaction == Faction.Player2 ? new Color32(75, 145, 235, 255) : new Color32(235, 200, 110, 255)),
                    _ => new Color32(110, 148, 74, 255)
                };
                Stamp(pixels, px, py, 1, c);
            }

            if (units != null)
            {
                foreach (var u in units.AllUnits)
                {
                    if (!u.IsAlive) continue;
                    var tile = grid.GetTile(u.Coord);
                    if (tile == null) continue;
                    Vector3 p = tile.transform.position;
                    int px = Mathf.Clamp(Mathf.RoundToInt(((p.x - minX) / spanX) * (TexSize - 8)) + 4, 2, TexSize - 3);
                    int py = Mathf.Clamp(Mathf.RoundToInt(((p.z - minZ) / spanZ) * (TexSize - 8)) + 4, 2, TexSize - 3);
                    Color32 uc = u.IsStructure
                        ? new Color32(255, 225, 70, 255)
                        : (u.Owner == Faction.Player1 ? new Color32(255, 50, 40, 255) : new Color32(50, 160, 255, 255));
                    Stamp(pixels, px, py, u.IsStructure ? 2 : 1, uc);
                }
            }

            _tex.SetPixels32(pixels);
            _tex.Apply();
        }

        private static void Stamp(Color32[] pixels, int cx, int cy, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x >= 0 && x < TexSize && y >= 0 && y < TexSize)
                        pixels[y * TexSize + x] = c;
                }
            }
        }
    }
}
