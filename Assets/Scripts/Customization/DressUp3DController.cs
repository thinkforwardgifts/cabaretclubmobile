using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Customization
{
    public enum DressUp3DSlot
    {
        Dress,
        Hairstyle,
        Tiara,
        Makeup,
        Glasses,
        Earrings,
        Necklace,
        ArmAccessory,
        Stockings,
        Heels
    }

    [Serializable]
    public class DressUp3DOption
    {
        public string id;
        public string optionName;
        public DressUp3DSlot slot;
        public int price;
        public Color tintColor = Color.white;
        public GameObject meshPrefab; // Optional 3D mesh/prop prefab
        public int sexyMod, beautyMod, cuteMod, funnyMod;
    }

    /// <summary>
    /// Customizes 3D Platinum hostesses in Unity: swaps/tints 3D Dresses, Hairstyles,
    /// Tiaras, Necklaces, Arm Accessories (gloves/bracelets), Heels, and Glasses.
    /// </summary>
    public class DressUp3DController : MonoBehaviour
    {
        [Header("Target 3D Hostess")]
        public GameObject targetHostessRoot;
        public Transform headAttachPoint;
        public Transform neckAttachPoint;
        public Transform armAttachPoint;

        [Header("Catalog")]
        public List<DressUp3DOption> options = new List<DressUp3DOption>();
        private readonly Dictionary<DressUp3DSlot, GameObject> spawnedProps = new Dictionary<DressUp3DSlot, GameObject>();

        public void ApplyOption(HostessData hostess, DressUp3DOption opt)
        {
            if (targetHostessRoot == null || opt == null) return;

            // Tint modular 3D MPFB2 (and legacy) materials for Dress / Hairstyle / Stockings / Heels
            if (opt.slot == DressUp3DSlot.Dress || opt.slot == DressUp3DSlot.Hairstyle ||
                opt.slot == DressUp3DSlot.Stockings || opt.slot == DressUp3DSlot.Heels)
            {
                string[] keys = opt.slot switch
                {
                    DressUp3DSlot.Dress     => new[] { "dress", "onepiece", "gown" },
                    DressUp3DSlot.Hairstyle => new[] { "hair" },
                    DressUp3DSlot.Stockings => new[] { "socks", "stocking" },
                    DressUp3DSlot.Heels     => new[] { "shoe", "heel" },
                    _ => System.Array.Empty<string>()
                };

                foreach (var rend in targetHostessRoot.GetComponentsInChildren<Renderer>(true))
                {
                    string rn = rend.name.ToLower();
                    foreach (var mat in rend.materials)
                    {
                        string mn = mat.name.ToLower();
                        foreach (var k in keys)
                        {
                            if (rn.Contains(k) || mn.Contains(k))
                            {
                                mat.color = opt.tintColor;
                                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", opt.tintColor);
                                break;
                            }
                        }
                    }
                }
            }

            // Swap 3D prop prefab for Tiara / Necklace / ArmAccessory / Glasses / Hair mesh
            if (opt.meshPrefab != null)
            {
                if (spawnedProps.TryGetValue(opt.slot, out var oldProp) && oldProp != null)
                    Destroy(oldProp);

                Transform parent = opt.slot switch
                {
                    DressUp3DSlot.Necklace     => neckAttachPoint != null ? neckAttachPoint : targetHostessRoot.transform,
                    DressUp3DSlot.ArmAccessory => armAttachPoint  != null ? armAttachPoint  : targetHostessRoot.transform,
                    _                          => headAttachPoint != null ? headAttachPoint : targetHostessRoot.transform
                };
                spawnedProps[opt.slot] = Instantiate(opt.meshPrefab, parent, false);
            }

            if (hostess != null)
            {
                hostess.stats.sexy   = Mathf.Clamp(hostess.stats.sexy   + opt.sexyMod,   0, 100);
                hostess.stats.beauty = Mathf.Clamp(hostess.stats.beauty + opt.beautyMod, 0, 100);
                hostess.stats.cute   = Mathf.Clamp(hostess.stats.cute   + opt.cuteMod,   0, 100);
                hostess.stats.funny  = Mathf.Clamp(hostess.stats.funny  + opt.funnyMod,  0, 100);
            }
        }
    }
}
