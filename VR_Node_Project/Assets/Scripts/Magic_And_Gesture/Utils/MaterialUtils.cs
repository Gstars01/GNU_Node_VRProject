using UnityEngine;

namespace Game.Systems
{
    public static class MaterialUtils
    {
        public static Material GetValidMaterial()
        {
            // 씬에 이미 존재하는 다른 MeshRenderer의 material을 가져옴 (쉐이더 유실 방지)
            MeshRenderer[] renderers = Object.FindObjectsOfType<MeshRenderer>();
            foreach (var renderer in renderers)
            {
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    return new Material(renderer.sharedMaterial);
                }
            }

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            return s != null ? new Material(s) : new Material(Shader.Find("Standard"));
        }

        public static void ApplyColor(Renderer r, Color c)
        {
            if (r == null) return;
            Material mat = GetValidMaterial();
            if (mat != null)
            {
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                r.material = mat;
            }
        }
    }
}
