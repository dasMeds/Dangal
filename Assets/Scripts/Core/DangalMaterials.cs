using UnityEngine;

namespace Dangal.Core
{
    /// <summary>
    /// Provides guaranteed-included URP Lit and Unlit materials for both Editor and Standalone .exe builds.
    /// Avoids Shader.Find() returning null when shaders are stripped from builds.
    /// </summary>
    public static class DangalMaterials
    {
        private static Material _litTemplate;
        private static Material _unlitTemplate;

        public static Material GetLitTemplate()
        {
            if (_litTemplate == null)
                _litTemplate = Resources.Load<Material>("Materials/URP_Lit");
            if (_litTemplate == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null) _litTemplate = new Material(shader);
            }
            if (_litTemplate == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _litTemplate = new Material(temp.GetComponent<MeshRenderer>().sharedMaterial);
                Object.Destroy(temp);
            }
            return _litTemplate;
        }

        public static Material GetUnlitTemplate()
        {
            if (_unlitTemplate == null)
                _unlitTemplate = Resources.Load<Material>("Materials/URP_Unlit");
            if (_unlitTemplate == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader != null) _unlitTemplate = new Material(shader);
            }
            return _unlitTemplate ?? GetLitTemplate();
        }

        public static Material CreateLitInstance(Color color)
        {
            var mat = new Material(GetLitTemplate());
            mat.color = color;
            return mat;
        }

        public static Material CreateUnlitInstance(Color color)
        {
            var mat = new Material(GetUnlitTemplate());
            mat.color = color;
            return mat;
        }
    }
}
