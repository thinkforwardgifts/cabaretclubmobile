using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Runtime-safe cel-shaded anime material converter for dynamically loaded 3D customer/hostess models.
    /// Mirrors Cabaret3DSceneBuilder.ApplyAnimeToonShader cleanly without Editor-only APIs.
    /// </summary>
    public static class CabaretCharacterShaderHelper
    {
        public static void ApplyAnimeToonShader(GameObject root)
        {
            if (root == null) return;
            var toonShader = Shader.Find("CabaretClub/URP/AnimeToon");
            if (toonShader == null) return;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                var srcMats = r.sharedMaterials;
                var newMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    var sm = srcMats[i];
                    if (sm == null) continue;
                    var nm = new Material(toonShader);
                    nm.name = sm.name + "_AnimeToon";
                    string mn = sm.name.ToLower();

                    Texture mainTex = sm.HasProperty("_BaseMap") ? sm.GetTexture("_BaseMap")
                                    : (sm.HasProperty("_MainTex") ? sm.GetTexture("_MainTex")
                                    : (sm.HasProperty("baseColorTexture") ? sm.GetTexture("baseColorTexture") : sm.mainTexture));
                    if (mainTex != null) nm.SetTexture("_BaseMap", mainTex);

                    Color baseCol = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor")
                                  : (sm.HasProperty("_Color") ? sm.GetColor("_Color")
                                  : (sm.HasProperty("baseColorFactor") ? sm.GetColor("baseColorFactor") : Color.white));
                    if (mainTex == null && baseCol == Color.white)
                    {
                        if (mn.Contains("bodyskin") || rn.Contains("body_skin"))
                            baseCol = new Color(0.98f, 0.87f, 0.80f, 1f);
                        else if (mn.Contains("shoemat"))
                            baseCol = new Color(0.14f, 0.12f, 0.15f, 1f);
                    }
                    nm.SetColor("_BaseColor", baseCol);

                    bool needsCutout = mn.Contains("eyelash") || mn.Contains("lash") || mn.Contains("brow")
                                    || mn.Contains("eyeline") || mn.Contains("eyehighlight") || mn.Contains("eyeextra")
                                    || mn.Contains("hair") || mn.Contains("lace") || mn.Contains("cloth")
                                    || mn.Contains("onepiece") || mn.Contains("tops");
                    nm.SetFloat("_Cutoff", needsCutout ? 0.35f : 0.0f);

                    if (rn.Contains("body_skin") || mn.Contains("skin") || (mn.Contains("face") && !needsCutout))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.86f, 0.72f, 0.75f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.18f);
                        nm.SetFloat("_SpecStrength", 0.02f);
                        nm.SetFloat("_RimStrength", 0.28f);
                    }
                    else if (rn.Contains("eye") || mn.Contains("eye"))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.95f, 0.93f, 0.96f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.25f);
                        nm.SetFloat("_SpecStrength", 0.28f);
                        nm.SetFloat("_RimStrength", 0.08f);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair"))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.72f, 0.60f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", 0.22f);
                        nm.SetFloat("_SpecSmooth", 32f);
                        nm.SetFloat("_RimStrength", 0.45f);
                    }
                    else
                    {
                        bool isSatin = rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress");
                        nm.SetColor("_ShadowTint", isSatin ? new Color(0.70f, 0.58f, 0.66f, 1f) : new Color(0.68f, 0.62f, 0.68f, 1f));
                        nm.SetFloat("_SpecStrength", isSatin ? 0.14f : 0.04f);
                        nm.SetFloat("_SpecSmooth", isSatin ? 24f : 12f);
                        nm.SetFloat("_RimStrength", isSatin ? 0.42f : 0.35f);
                    }
                    newMats[i] = nm;
                }
                r.sharedMaterials = newMats;
            }
        }
    }
}
