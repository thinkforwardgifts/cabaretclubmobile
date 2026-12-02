using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// High-fidelity 2.5D character presenter seated inside a 3D velvet booth.
    /// Supports BOTH whole-outfit swaps (host_{id}_{dressId}.png) AND modular layered paper-doll
    /// customization (Base Body + Dress + Hairstyle + Makeup + Accessory) so outfits and characters
    /// can expand infinitely beyond the Yakuza universe with zero code changes.
    /// </summary>
    public class CharacterSprite3D : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public SpriteRenderer dressLayer;
        public SpriteRenderer hairLayer;
        public SpriteRenderer makeupLayer;
        public SpriteRenderer accessoryLayer;

        public bool isCustomer = false;
        public TableController table;
        public GameObject fallback3DMeshRoot;

        private float phaseOffset;
        private float reactionTimer = 0f;
        private bool reactionPositive = true;
        private Camera mainCam;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            EnsureWardrobeLayers();
            phaseOffset = Random.Range(0f, 6.28f);
        }

        private void Start()
        {
            mainCam = Camera.main;
        }

        private void EnsureWardrobeLayers()
        {
            if (spriteRenderer == null) return;
            var hostTr = spriteRenderer.transform;
            if (dressLayer == null) dressLayer = CreateOverlayLayer(hostTr, "Layer_Dress", 1, -0.004f);
            if (makeupLayer == null) makeupLayer = CreateOverlayLayer(hostTr, "Layer_Makeup", 2, -0.008f);
            if (hairLayer == null) hairLayer = CreateOverlayLayer(hostTr, "Layer_Hair", 3, -0.012f);
            if (accessoryLayer == null) accessoryLayer = CreateOverlayLayer(hostTr, "Layer_Accessory", 4, -0.016f);
        }

        private static SpriteRenderer CreateOverlayLayer(Transform parent, string layerName, int orderOffset, float zOffset)
        {
            var existing = parent.Find(layerName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(layerName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, zOffset);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var sr = go.GetComponent<SpriteRenderer>() ?? go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = orderOffset;
            return sr;
        }

        public bool ApplyHostess(HostessData hostess, string dressId = null, string hairId = null, string makeupId = null, string accessoryId = null)
        {
            if (hostess == null || spriteRenderer == null) return false;
            EnsureWardrobeLayers();

            // 1. Check for whole-outfit AI variant first: Characters/Hostesses/host_{id}_{dressId}
            Sprite baseSp = null;
            if (!string.IsNullOrEmpty(dressId))
                baseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_{hostess.id}_{dressId}");

            // 2. Fallback to character's default Path B cutout: Characters/Hostesses/host_{id}
            if (baseSp == null)
                baseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_{hostess.id}");

            if (baseSp == null)
            {
                Set2DActive(false);
                return false;
            }

            spriteRenderer.sprite = baseSp;
            // 3. Optional modular layered paper-doll PNGs in Resources/Characters/Wardrobe/{slot}_{itemId}
            ApplyLayer(dressLayer, string.IsNullOrEmpty(dressId) ? null : $"Characters/Wardrobe/dress_{dressId}");
            ApplyLayer(makeupLayer, string.IsNullOrEmpty(makeupId) ? null : $"Characters/Wardrobe/makeup_{makeupId}");
            ApplyLayer(hairLayer, string.IsNullOrEmpty(hairId) ? null : $"Characters/Wardrobe/hair_{hairId}");
            ApplyLayer(accessoryLayer, string.IsNullOrEmpty(accessoryId) ? null : $"Characters/Wardrobe/acc_{accessoryId}");

            Set2DActive(true);
            return true;
        }

        public bool ApplyCustomer(CustomerData customer)
        {
            if (customer == null || spriteRenderer == null) return false;
            int idx = Mathf.Clamp((int)customer.archetype + 1, 1, 20);
            var sp = Resources.Load<Sprite>($"Characters/Customers/cust_{idx:00}");
            if (sp == null)
            {
                Set2DActive(false);
                return false;
            }
            spriteRenderer.sprite = sp;
            ApplyLayer(dressLayer, null);
            ApplyLayer(makeupLayer, null);
            ApplyLayer(hairLayer, null);
            ApplyLayer(accessoryLayer, null);
            Set2DActive(true);
            return true;
        }

        private static void ApplyLayer(SpriteRenderer sr, string resourcePath)
        {
            if (sr == null) return;
            if (string.IsNullOrEmpty(resourcePath))
            {
                sr.sprite = null;
                sr.enabled = false;
                return;
            }
            var sp = Resources.Load<Sprite>(resourcePath);
            sr.sprite = sp;
            sr.enabled = sp != null;
        }

        private void Set2DActive(bool use2D)
        {
            if (spriteRenderer != null) spriteRenderer.gameObject.SetActive(use2D);
            if (fallback3DMeshRoot != null)
            {
                foreach (var r in fallback3DMeshRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SpriteRenderer) continue;
                    r.enabled = !use2D;
                }
            }
        }

        public void SetCharacterSprite(string resourcePath)
        {
            if (spriteRenderer == null || string.IsNullOrEmpty(resourcePath)) return;
            var sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null)
            {
                spriteRenderer.sprite = sp;
                Set2DActive(true);
            }
        }

        public void PlayReaction(bool positive)
        {
            reactionPositive = positive;
            reactionTimer = 1.2f;
        }

        private void LateUpdate()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                // Keep 2.5D character upright while smoothly facing the elevated management camera
                Vector3 toCam = mainCam.transform.position - transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }

            float t = Time.time + phaseOffset;
            bool walking = isCustomer && table != null && table.isGuestWalkingIn;

            // 1. Subtle breathing scale & stride bob when walking in from doorway
            float breath = 1f + Mathf.Sin(t * 2.2f) * 0.014f;
            float bobY = walking ? Mathf.Abs(Mathf.Sin(t * 9.5f)) * 0.06f : 0f;

            // 2. Social lean-in toward each other when seated together
            bool engaged = table != null && table.assignedHostess != null && table.currentCustomer != null && !walking;
            float socialTiltZ = engaged ? (isCustomer ? -3.5f : 3.5f) + Mathf.Sin(t * 1.4f) * 2.2f : Mathf.Sin(t * 0.9f) * 1.2f;

            // 3. Reaction bounce (Positive cheer / Negative recoil)
            float reactY = 0f;
            if (reactionTimer > 0f)
            {
                reactionTimer -= Time.deltaTime;
                if (reactionPositive)
                    reactY = Mathf.Abs(Mathf.Sin(reactionTimer * 10f)) * 0.09f;
                else
                    socialTiltZ += Mathf.Sin(reactionTimer * 18f) * 6f;
            }

            if (spriteRenderer != null)
            {
                var tr = spriteRenderer.transform;
                tr.localPosition = new Vector3(0f, bobY + reactY, 0f);
                tr.localScale = new Vector3(1f, breath, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, socialTiltZ);
            }
        }
    }
}
