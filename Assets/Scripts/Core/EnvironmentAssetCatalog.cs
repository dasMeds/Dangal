using System.Collections.Generic;
using UnityEngine;

namespace Dangal.Core
{
    /// <summary>
    /// Resources-backed catalog of imported 3D environment prefabs and ShoreLine URP water materials.
    /// Populated by DangalProjectSetup so all assets are guaranteed to be included in Windows EXE builds.
    /// </summary>
    [CreateAssetMenu(fileName = "EnvironmentAssetCatalog", menuName = "Dangal/Environment Asset Catalog")]
    public class EnvironmentAssetCatalog : ScriptableObject
    {
        public Material ShoreLineOceanMat;
        public Material ShoreLineRiverMat;
        public Material SimpleWaterMat;

        public List<GameObject> Trees = new List<GameObject>();
        public List<GameObject> Bushes = new List<GameObject>();
        public List<GameObject> Grasses = new List<GameObject>();
        public List<GameObject> Flowers = new List<GameObject>();
        public List<GameObject> Rocks = new List<GameObject>();
        public List<GameObject> Houses = new List<GameObject>();
        public List<GameObject> Fences = new List<GameObject>();
        public GameObject BridgePrefab;
        public GameObject BoatPrefab;
        public GameObject LanternPrefab;
        public GameObject CratePrefab;

        [Header("Uploaded Weather & Wildlife Assets")]
        public List<GameObject> BirdPrefabs = new List<GameObject>();
        public List<Texture2D> CloudTextures = new List<Texture2D>();
        public Material LowPolySkyboxMat;
        public Material RainSpriteMat;
        public Material RainGroundHitMat;

        private static EnvironmentAssetCatalog _cached;

        public static EnvironmentAssetCatalog Load()
        {
            if (_cached == null)
                _cached = Resources.Load<EnvironmentAssetCatalog>("EnvironmentAssetCatalog");
            return _cached;
        }

        /// <summary>
        /// Instantiates a prefab without colliders, scaled uniformly so its largest XZ/Y dimension matches targetSize.
        /// </summary>
        public static GameObject SpawnFitted(GameObject prefab, Transform parent, Vector3 localPos, float targetMaxSize, float yRotDeg = 0f, bool alignBottomToY = true)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRotDeg, 0f);
            go.transform.localScale = Vector3.one;

            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(col);

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f)
                {
                    float s = targetMaxSize / maxDim;
                    go.transform.localScale = Vector3.one * s;
                    if (alignBottomToY)
                    {
                        float bottomOffset = (go.transform.position.y - b.min.y) * s;
                        go.transform.localPosition = localPos + new Vector3(0f, bottomOffset, 0f);
                    }
                }
            }
            return go;
        }
    }
}
