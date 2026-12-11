using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    /// <summary>
    /// Attaches Headliner-only 3D Accessories (Glasses, Necklace, TiaraCrown, Hairpin, Earrings)
    /// onto _v2 Blender Headliner rigs using J_Bip_C_Head and J_Bip_C_Neck, with per-material
    /// tint overrides and optional per-headliner fit offsets.
    /// </summary>
    public static class Accessory3DApplier
    {
        private const string TagPrefix = "Slot3D_Acc_";

        public readonly struct BoneTransformOffset
        {
            public readonly Vector3 localPosition;
            public readonly Vector3 localEuler;
            public readonly Vector3 localScale;

            public BoneTransformOffset(Vector3 pos, Vector3 euler, Vector3 scale)
            {
                localPosition = pos;
                localEuler = euler;
                localScale = scale;
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId     = Shader.PropertyToID("_Color");

        private static readonly Dictionary<AccessorySlot, BoneTransformOffset> DefaultSlotOffsets =
            new Dictionary<AccessorySlot, BoneTransformOffset>
            {
                { AccessorySlot.Glasses,    new BoneTransformOffset(new Vector3(0f,     0.058f, 0.114f), new Vector3(2f,  0f,  0f),   new Vector3(1.14f, 1.14f, 1.14f)) },
                { AccessorySlot.Necklace,   new BoneTransformOffset(new Vector3(0f,    -0.004f, 0.018f), new Vector3(16f, 0f,  0f),   new Vector3(0.98f, 0.98f, 0.98f)) },
                { AccessorySlot.TiaraCrown, new BoneTransformOffset(new Vector3(0f,     0.164f, 0.028f), new Vector3(-14f, 0f, 0f),   Vector3.one) },
                { AccessorySlot.Hairpin,    new BoneTransformOffset(new Vector3(0.086f, 0.112f, 0.042f), new Vector3(-8f, 52f, -12f), new Vector3(0.95f, 0.95f, 0.95f)) },
                { AccessorySlot.Earrings,   new BoneTransformOffset(new Vector3(0f,     0.032f, 0.006f), Vector3.zero,                Vector3.one) },
            };

        private static readonly Dictionary<(string hostessId, AccessorySlot slot), BoneTransformOffset> HeadlinerOverrides =
            new Dictionary<(string, AccessorySlot), BoneTransformOffset>
            {
                { ("hos_04", AccessorySlot.TiaraCrown), new BoneTransformOffset(new Vector3(0f,     0.176f, 0.025f), new Vector3(-14f, 0f,  0f),   Vector3.one) },
                { ("hos_04", AccessorySlot.Hairpin),    new BoneTransformOffset(new Vector3(0.098f, 0.114f, 0.044f), new Vector3(-8f,  52f, -12f), new Vector3(0.95f, 0.95f, 0.95f)) },
                { ("hos_06", AccessorySlot.Hairpin),    new BoneTransformOffset(new Vector3(0.095f, 0.112f, 0.042f), new Vector3(-8f, 52f, -12f), new Vector3(0.95f, 0.95f, 0.95f)) },
                { ("hos_08", AccessorySlot.Hairpin),    new BoneTransformOffset(new Vector3(0.095f, 0.112f, 0.042f), new Vector3(-8f, 52f, -12f), new Vector3(0.95f, 0.95f, 0.95f)) },
            };

        private static bool IsBackHairRenderer(string n) =>
            n.EndsWith("_Hair") ||
            n.IndexOf("Strands_Curve", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Hair_Braid", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Hair_Bun", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Hair_TallPony", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Hair_Tie", System.StringComparison.OrdinalIgnoreCase) >= 0;

        public static void ClearAccessories(GameObject hostessRoot)
        {
            if (hostessRoot == null) return;
            var toDestroy = new List<GameObject>();
            foreach (var tr in hostessRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.StartsWith(TagPrefix))
                    toDestroy.Add(tr.gameObject);
            }
            for (int i = 0; i < toDestroy.Count; i++)
                Object.Destroy(toDestroy[i]);

            foreach (var rend in hostessRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (rend == null) continue;
                if (!rend.enabled && (rend.name.IndexOf("Outfit", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      IsBackHairRenderer(rend.name)))
                    rend.enabled = true;
                int matCount = rend.sharedMaterials != null ? rend.sharedMaterials.Length : 0;
                for (int mi = 0; mi < matCount; mi++)
                    rend.SetPropertyBlock(null, mi);
            }
        }

        public static void ApplyAll(GameObject hostessRoot, string hostessId, IEnumerable<string> equippedAccessoryIds)
        {
            if (hostessRoot == null) return;
            ClearAccessories(hostessRoot);
            if (equippedAccessoryIds == null) return;

            var anim = hostessRoot.GetComponent<Animator>() ?? hostessRoot.GetComponentInChildren<Animator>();
            foreach (var accId in equippedAccessoryIds)
            {
                var def = AccessoryCatalog.GetById(accId);
                if (def == null) continue;
                if (def.slot == AccessorySlot.Dress && !string.IsNullOrEmpty(def.glbResourcePath))
                    AttachModularDress(hostessRoot, anim, def);
                else if (def.slot == AccessorySlot.HairStyle && !string.IsNullOrEmpty(def.glbResourcePath))
                    AttachModularHairstyle(hostessRoot, anim, def);
                else if (!string.IsNullOrEmpty(def.glbResourcePath))
                    AttachAccessory(hostessRoot.transform, hostessId, def);
                else if (def.tintOverrides != null && def.tintOverrides.Length > 0)
                    ApplyTintOverrides(hostessRoot, def.tintOverrides);
            }
        }

        private static void AttachModularDress(GameObject hostessRoot, Animator anim, AccessoryDef def)
        {
            var prefab = Resources.Load<GameObject>(def.glbResourcePath);
            if (prefab == null || anim == null) return;

            foreach (var r in hostessRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && r.name.IndexOf("Outfit", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    r.enabled = false;
            }

            Transform hipsBone = anim.GetBoneTransform(HumanBodyBones.Hips);
            Transform chestBone = anim.GetBoneTransform(HumanBodyBones.Chest);
            var rootInst = Object.Instantiate(prefab);
            rootInst.name = $"{TagPrefix}DressTemp_{def.id}";
            CabaretClub.Floor.CabaretCharacterShaderHelper.ApplyAnimeToonShader(rootInst);

            Transform partHips = FindBoneExact(rootInst.transform, "Part_Hips");
            Transform partChest = FindBoneExact(rootInst.transform, "Part_Chest");
            if (partHips != null && hipsBone != null)
            {
                partHips.SetParent(hipsBone, false);
                partHips.name = $"{TagPrefix}DressHips_{def.id}";
                partHips.localPosition = Vector3.zero;
                partHips.localRotation = Quaternion.identity;
                partHips.localScale = Vector3.one;
            }
            if (partChest != null && chestBone != null)
            {
                partChest.SetParent(chestBone, false);
                partChest.name = $"{TagPrefix}DressChest_{def.id}";
                partChest.localPosition = Vector3.zero;
                partChest.localRotation = Quaternion.identity;
                partChest.localScale = Vector3.one;
            }
            Object.Destroy(rootInst);
        }

        private static void AttachModularHairstyle(GameObject hostessRoot, Animator anim, AccessoryDef def)
        {
            var prefab = Resources.Load<GameObject>(def.glbResourcePath);
            if (prefab == null || anim == null) return;

            foreach (var r in hostessRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && IsBackHairRenderer(r.name))
                    r.enabled = false;
            }

            Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
            if (headBone == null) return;

            var inst = Object.Instantiate(prefab, headBone, false);
            inst.name = $"{TagPrefix}Hair_{def.id}";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            CabaretClub.Floor.CabaretCharacterShaderHelper.ApplyAnimeToonShader(inst);
            if (def.tintOverrides != null && def.tintOverrides.Length > 0)
                ApplyTintOverrides(inst, def.tintOverrides);
        }

        public static GameObject AttachAccessory(Transform root, string hostessId, AccessoryDef def)
        {
            if (root == null || def == null || string.IsNullOrEmpty(def.glbResourcePath))
                return null;

            var prefab = Resources.Load<GameObject>(def.glbResourcePath);
            if (prefab == null) return null;

            string boneName = def.slot == AccessorySlot.Necklace ? "J_Bip_C_Neck" : "J_Bip_C_Head";
            Transform bone = FindBoneExact(root, boneName) ?? root;

            var inst = Object.Instantiate(prefab, bone, false);
            inst.name = $"{TagPrefix}{def.slot}_{def.id}";

            BoneTransformOffset offset = ResolveOffset(hostessId, def.slot, def.glbResourcePath);
            inst.transform.localPosition    = offset.localPosition;
            inst.transform.localEulerAngles = offset.localEuler;
            inst.transform.localScale       = offset.localScale;

            ApplyTintOverrides(inst, def.tintOverrides);
            return inst;
        }

        private static readonly Dictionary<string, BoneTransformOffset> GlbOverrides =
            new Dictionary<string, BoneTransformOffset>
            {
                { "Props3D/Prop_Tiara_Crown",      new BoneTransformOffset(new Vector3(0f,     0.198f, 0.015f), new Vector3(-8f, 0f,  0f),  new Vector3(0.90f, 0.90f, 0.90f)) },
                { "Props3D/Prop_Necklace_Pendant", new BoneTransformOffset(new Vector3(0f,     0.012f, 0.024f), new Vector3(10f, 0f,  0f),  new Vector3(0.94f, 0.94f, 0.94f)) },
                { "Props3D/Prop_Hair_Bow",         new BoneTransformOffset(new Vector3(0.090f, 0.115f, 0.045f), new Vector3(-8f, 56f, -10f), new Vector3(1.05f, 1.05f, 1.05f)) },
            };

        private static readonly Dictionary<(string hostessId, string glbResourcePath), BoneTransformOffset> HeadlinerGlbOverrides =
            new Dictionary<(string, string), BoneTransformOffset>
            {
                { ("hos_04", "Props3D/Prop_Tiara_Crown"), new BoneTransformOffset(new Vector3(0f,     0.208f, 0.014f), new Vector3(-8f, 0f,  0f),   new Vector3(0.90f, 0.90f, 0.90f)) },
                { ("hos_04", "Props3D/Prop_Hair_Bow"),    new BoneTransformOffset(new Vector3(0.100f, 0.115f, 0.046f), new Vector3(-8f, 56f, -10f), new Vector3(1.05f, 1.05f, 1.05f)) },
                { ("hos_06", "Props3D/Prop_Hair_Bow"),    new BoneTransformOffset(new Vector3(0.098f, 0.115f, 0.046f), new Vector3(-8f, 56f, -10f), new Vector3(1.05f, 1.05f, 1.05f)) },
                { ("hos_08", "Props3D/Prop_Hair_Bow"),    new BoneTransformOffset(new Vector3(0.098f, 0.115f, 0.046f), new Vector3(-8f, 56f, -10f), new Vector3(1.05f, 1.05f, 1.05f)) },
            };

        public static BoneTransformOffset ResolveOffset(string hostessId, AccessorySlot slot, string glbResourcePath = null)
        {
            if (!string.IsNullOrEmpty(hostessId) && !string.IsNullOrEmpty(glbResourcePath) &&
                HeadlinerGlbOverrides.TryGetValue((hostessId, glbResourcePath), out var hostGlb))
                return hostGlb;

            if (!string.IsNullOrEmpty(hostessId) &&
                HeadlinerOverrides.TryGetValue((hostessId, slot), out var custom))
                return custom;

            if (!string.IsNullOrEmpty(glbResourcePath) &&
                GlbOverrides.TryGetValue(glbResourcePath, out var glbCustom))
                return glbCustom;

            return DefaultSlotOffsets.TryGetValue(slot, out var def)
                ? def
                : new BoneTransformOffset(Vector3.zero, Vector3.zero, Vector3.one);
        }

        public static void ApplyTintOverrides(GameObject target, MaterialTintOverride[] overrides)
        {
            if (target == null || overrides == null || overrides.Length == 0) return;

            var mpb = new MaterialPropertyBlock();
            foreach (var rend in target.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rend.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string matName = mats[mi].name;
                    string rendName = rend.name;
                    for (int oi = 0; oi < overrides.Length; oi++)
                    {
                        string key = overrides[oi].materialName;
                        if (matName.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            rendName.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            rend.GetPropertyBlock(mpb, mi);
                            mpb.SetColor(BaseColorId, overrides[oi].color);
                            mpb.SetColor(ColorId, overrides[oi].color);
                            rend.SetPropertyBlock(mpb, mi);
                            break;
                        }
                    }
                }
            }
        }

        private static Transform FindBoneExact(Transform root, string exactName)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name == exactName)
                    return tr;
            }
            return null;
        }
    }
}
