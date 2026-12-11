using UnityEngine;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Runtime-safe cel-shaded anime material converter for dynamically loaded 3D customer/hostess models.
    /// Mirrors Cabaret3DSceneBuilder.ApplyAnimeToonShader cleanly without Editor-only APIs.
    /// </summary>
    public static class CabaretCharacterShaderHelper
    {
        private static Texture2D cachedHairSilkMatCap;
        private static Texture2D cachedJewelMatCap;

        private static Texture2D GetHairSilkMatCap()
        {
            if (cachedHairSilkMatCap != null) return cachedHairSilkMatCap;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz * 2f - 1f;
                    float ny = (y + 0.5f) / sz * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    if (r2 > 1.05f) { tex.SetPixel(x, y, Color.black); continue; }
                    // Anisotropic angel-ring band + soft upper key sheen
                    float angelBand = Mathf.Exp(-Mathf.Pow((ny - 0.36f + nx * nx * 0.14f) * 6.5f, 2f));
                    float keyLobe = Mathf.Exp(-((nx + 0.25f) * (nx + 0.25f) + (ny - 0.42f) * (ny - 0.42f)) * 5.5f) * 0.55f;
                    float v = Mathf.Clamp01(angelBand * 0.85f + keyLobe);
                    tex.SetPixel(x, y, new Color(v, v * 0.94f, v * 0.86f, 1f));
                }
            }
            tex.Apply();
            cachedHairSilkMatCap = tex;
            return tex;
        }

        private static Texture2D GetJewelMatCap()
        {
            if (cachedJewelMatCap != null) return cachedJewelMatCap;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz * 2f - 1f;
                    float ny = (y + 0.5f) / sz * 2f - 1f;
                    float sharp = Mathf.Exp(-((nx + 0.3f) * (nx + 0.3f) + (ny - 0.35f) * (ny - 0.35f)) * 18f);
                    float rim = Mathf.Pow(Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny)), 3f) * 0.55f;
                    float v = Mathf.Clamp01(sharp + rim);
                    tex.SetPixel(x, y, new Color(v, v * 0.88f, v * 0.62f, 1f));
                }
            }
            tex.Apply();
            cachedJewelMatCap = tex;
            return tex;
        }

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

                    Texture normTex = sm.HasProperty("_BumpMap") ? sm.GetTexture("_BumpMap")
                                    : (sm.HasProperty("normalTexture") ? sm.GetTexture("normalTexture") : null);
                    if (normTex != null)
                    {
                        nm.SetTexture("_BumpMap", normTex);
                        nm.SetFloat("_BumpScale", 0.9f);
                    }

                    Texture emTex = sm.HasProperty("_EmissionMap") ? sm.GetTexture("_EmissionMap")
                                  : (sm.HasProperty("emissiveTexture") ? sm.GetTexture("emissiveTexture") : null);
                    if (emTex != null) nm.SetTexture("_EmissionMap", emTex);
                    if (sm.HasProperty("_EmissionColor")) nm.SetColor("_EmissionColor", sm.GetColor("_EmissionColor"));

                    Color baseCol = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor")
                                  : (sm.HasProperty("_Color") ? sm.GetColor("_Color")
                                  : (sm.HasProperty("baseColorFactor") ? sm.GetColor("baseColorFactor") : Color.white));
                    if (mainTex == null && baseCol == Color.white)
                    {
                        if (mn.Contains("skin") || rn.Contains("body_skin"))
                            baseCol = new Color(0.98f, 0.87f, 0.80f, 1f);
                        else if (mn.Contains("shoemat"))
                            baseCol = new Color(0.14f, 0.12f, 0.15f, 1f);
                    }
                    nm.SetColor("_BaseColor", baseCol);

                    bool needsCutout = mn.Contains("eyelash") || mn.Contains("lash") || mn.Contains("brow")
                                    || mn.Contains("eyeline") || mn.Contains("eyehighlight") || mn.Contains("eyeextra")
                                    || mn.Contains("hair") || mn.Contains("lace");
                    bool isClothAlpha = mn.Contains("cloth") || mn.Contains("onepiece") || mn.Contains("tops");
                    nm.SetFloat("_Cutoff", needsCutout ? 0.35f : (isClothAlpha ? 0.05f : 0.0f));
                    bool isDressSurface = rn.Contains("dress") || mn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("skirt");
                    nm.SetFloat("_ZOffsetFactor", isDressSurface ? -1f : 0f);
                    nm.SetFloat("_ZOffsetUnits", isDressSurface ? -1f : 0f);

                    if (rn.Contains("body_skin") || mn.Contains("skin") || (mn.Contains("face") && !needsCutout))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.78f, 0.58f, 0.68f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.16f);
                        nm.SetFloat("_SpecStrength", 0.05f);
                        nm.SetFloat("_RimStrength", 0.42f);
                        nm.SetColor("_SubsurfaceColor", new Color(0.98f, 0.44f, 0.36f, 1f));
                        nm.SetFloat("_SubsurfaceStrength", 0.26f);
                    }
                    else if (rn.Contains("eye") || mn.Contains("eye") || needsCutout)
                    {
                        nm.SetColor("_ShadowTint", new Color(0.95f, 0.93f, 0.96f, 1f));
                        nm.SetFloat("_ShadowSmooth", 0.25f);
                        nm.SetFloat("_SpecStrength", 0.36f);
                        nm.SetFloat("_RimStrength", 0.12f);
                        nm.SetFloat("_OutlineWidth", 0f);
                    }
                    else if (rn.Contains("hair") || mn.Contains("hair"))
                    {
                        nm.SetColor("_ShadowTint", new Color(0.58f, 0.42f, 0.62f, 1f));
                        nm.SetFloat("_SpecStrength", 0.38f);
                        nm.SetFloat("_SpecSmooth", 36f);
                        nm.SetFloat("_RimStrength", 0.72f);
                        nm.SetTexture("_MatCapMap", GetHairSilkMatCap());
                        nm.SetFloat("_MatCapStrength", 0.34f);
                    }
                    else
                    {
                        bool isSatin = rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress");
                        bool isJewel = mn.Contains("gold") || mn.Contains("silver") || mn.Contains("tiara") || mn.Contains("pearl") || mn.Contains("gem");
                        nm.SetColor("_ShadowTint", isSatin ? new Color(0.56f, 0.38f, 0.60f, 1f) : new Color(0.52f, 0.38f, 0.58f, 1f));
                        nm.SetFloat("_SpecStrength", isJewel ? 0.65f : isSatin ? 0.32f : 0.10f);
                        nm.SetFloat("_SpecSmooth", isJewel ? 48f : isSatin ? 28f : 16f);
                        nm.SetFloat("_RimStrength", isJewel ? 0.85f : isSatin ? 0.68f : 1.05f);
                        if (!isJewel && !isSatin)
                        {
                            nm.SetFloat("_RimPower", 2.2f);
                            nm.SetFloat("_OutlineWidth", 0.0018f);
                        }
                        if (isJewel)
                        {
                            nm.SetTexture("_MatCapMap", GetJewelMatCap());
                            nm.SetFloat("_MatCapStrength", 0.58f);
                        }
                        else if (isSatin)
                        {
                            nm.SetTexture("_MatCapMap", GetHairSilkMatCap());
                            nm.SetFloat("_MatCapStrength", 0.24f);
                        }
                    }
                    newMats[i] = nm;
                }
                r.sharedMaterials = newMats;
            }
        }
    }
}
