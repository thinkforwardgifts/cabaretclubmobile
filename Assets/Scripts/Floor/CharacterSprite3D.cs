using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    public enum CharacterAnimState
    {
        IdleSeated,
        Chatting,
        HandSignal,
        ReactPositive,
        ReactNegative,
        FeverCheer,
        Walking,
        Waving
    }

    /// <summary>
    /// Full modular 2.5D character animation, reaction, chatting & Yakuza 0 Hand-Signal presenter.
    /// Layers (back to front):
    ///   0. Base Body (supports whole-outfit & pose overrides: host_{id}_{dressId}, host_{id}_happy, host_{id}_sig_{signal})
    ///   1. Modular Dress overlay (Wardrobe/dress_{id})
    ///   2. Modular Makeup overlay (Wardrobe/makeup_{id})
    ///   3. Modular Hair overlay (Wardrobe/hair_{id})
    ///   4. Modular Accessory overlay (Wardrobe/acc_{id})
    ///   5. Animated Yakuza 0 Hand-Signal Gesture (Gestures/sig_{signal}) with distinct physical motion per signal
    ///   6. Live Social / Reaction Emote (Emotes/emote_chat, laugh, drink, heart, money, annoyed)
    /// </summary>
    public class CharacterSprite3D : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public SpriteRenderer dressLayer;
        public SpriteRenderer hairLayer;
        public SpriteRenderer makeupLayer;
        public SpriteRenderer accessoryLayer;
        public SpriteRenderer handSignalLayer;
        public SpriteRenderer emoteLayer;

        public bool isCustomer = false;
        public TableController table;
        public GameObject fallback3DMeshRoot;

        public CharacterAnimState currentState = CharacterAnimState.IdleSeated;
        public HandSignalType? activeHandSignal = null;

        private string currentCharacterId;
        private string currentDressId;
        private Sprite defaultBaseSprite;

        private float phaseOffset;
        private float reactionTimer = 0f;
        private bool reactionPositive = true;
        private float socialEmoteTimer = 0f;
        private float socialEmoteShowRemaining = 0f;
        private float currentMood = 70f;
        private Camera mainCam;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            EnsureLayers();
            phaseOffset = Random.Range(0f, 6.28f);
            socialEmoteTimer = Random.Range(2.5f, 5.5f);
        }

        private void Start()
        {
            mainCam = Camera.main;
        }

        private void EnsureLayers()
        {
            if (spriteRenderer == null) return;
            var hostTr = spriteRenderer.transform;
            int baseOrder = spriteRenderer.sortingOrder;
            if (dressLayer == null) dressLayer = CreateOverlayLayer(hostTr, "Layer_Dress", baseOrder + 1, -0.004f, Vector3.zero, Vector3.one);
            if (makeupLayer == null) makeupLayer = CreateOverlayLayer(hostTr, "Layer_Makeup", baseOrder + 2, -0.008f, Vector3.zero, Vector3.one);
            if (hairLayer == null) hairLayer = CreateOverlayLayer(hostTr, "Layer_Hair", baseOrder + 3, -0.012f, Vector3.zero, Vector3.one);
            if (accessoryLayer == null) accessoryLayer = CreateOverlayLayer(hostTr, "Layer_Accessory", baseOrder + 4, -0.016f, Vector3.zero, Vector3.one);

            // Hand-signal gesture sits right beside the hostess's raised hand/shoulder (unmistakably readable!)
            if (handSignalLayer == null)
                handSignalLayer = CreateOverlayLayer(hostTr, "Layer_HandSignal", baseOrder + 10, -0.04f, new Vector3(0.55f, 1.38f, -0.04f), Vector3.one * 0.42f);

            // Live chatting/laughing/drinking/mood emote floats cleanly near head level
            if (emoteLayer == null)
                emoteLayer = CreateOverlayLayer(hostTr, "Layer_SocialEmote", baseOrder + 9, -0.035f, new Vector3(isCustomer ? -0.46f : 0.46f, 1.56f, -0.035f), Vector3.one * 0.36f);
        }

        private static SpriteRenderer CreateOverlayLayer(Transform parent, string layerName, int sortingOrder, float zOffset, Vector3 localPos, Vector3 localScale)
        {
            var existing = parent.Find(layerName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(layerName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, zOffset);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            sr.enabled = false;
            return sr;
        }

        public bool ApplyHostess(HostessData hostess, string dressId = null, string hairId = null, string makeupId = null, string accessoryId = null)
        {
            if (hostess == null || spriteRenderer == null) return false;
            EnsureLayers();
            currentCharacterId = hostess.id;
            currentDressId = dressId;

            // 1. Check whole-outfit AI variant first: host_{id}_{dressId}
            Sprite baseSp = null;
            if (!string.IsNullOrEmpty(dressId))
                baseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_{hostess.id}_{dressId}");

            // 2. Character default cutout: host_{id}
            if (baseSp == null)
                baseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_{hostess.id}");

            // 3. Fallback to Sakura/Reiko/Kaguya realistic cutout so zero anime/placeholder ever appears
            if (baseSp == null)
            {
                int hash = Mathf.Abs(hostess.id.GetHashCode()) % 12 + 1;
                baseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_h{hash}") ?? Resources.Load<Sprite>("Characters/Hostesses/host_h1");
            }

            if (baseSp == null)
            {
                Set2DActive(false);
                return false;
            }

            defaultBaseSprite = baseSp;
            spriteRenderer.sprite = baseSp;
            spriteRenderer.transform.localScale = Vector3.one * 0.72f;

            // Modular layered paper-doll wardrobe overlays
            ApplyLayer(dressLayer, string.IsNullOrEmpty(dressId) ? null : $"Characters/Wardrobe/dress_{dressId}");
            ApplyLayer(makeupLayer, string.IsNullOrEmpty(makeupId) ? null : $"Characters/Wardrobe/makeup_{makeupId}");
            ApplyLayer(hairLayer, string.IsNullOrEmpty(hairId) ? null : $"Characters/Wardrobe/hair_{hairId}");
            ApplyLayer(accessoryLayer, string.IsNullOrEmpty(accessoryId) ? null : $"Characters/Wardrobe/acc_{accessoryId}");

            ClearHandSignal();
            Set2DActive(true);
            return true;
        }

        public bool ApplyCustomer(CustomerData customer)
        {
            if (customer == null || spriteRenderer == null) return false;
            EnsureLayers();
            int idx = Mathf.Clamp((int)customer.archetype + 1, 1, 20);
            currentCharacterId = $"cust_{idx:00}";
            var sp = Resources.Load<Sprite>($"Characters/Customers/cust_{idx:00}") ?? Resources.Load<Sprite>("Characters/Customers/cust_01");
            if (sp == null)
            {
                Set2DActive(false);
                return false;
            }
            defaultBaseSprite = sp;
            spriteRenderer.sprite = sp;
            spriteRenderer.transform.localScale = Vector3.one * 0.68f;
            ApplyLayer(dressLayer, null);
            ApplyLayer(makeupLayer, null);
            ApplyLayer(hairLayer, null);
            ApplyLayer(accessoryLayer, null);
            ClearHandSignal();
            Set2DActive(true);
            return true;
        }

        public void SetLiveState(CharacterAnimState state, float mood, HandSignalType? signal = null)
        {
            currentMood = mood;
            if (state == CharacterAnimState.HandSignal && signal.HasValue)
            {
                if (activeHandSignal != signal || currentState != CharacterAnimState.HandSignal)
                    SetHandSignal(signal.Value);
                currentState = CharacterAnimState.HandSignal;
                return;
            }

            if (activeHandSignal.HasValue)
                ClearHandSignal();

            if (currentState != state)
            {
                currentState = state;
                RefreshExpressionOverride();
            }
        }

        public void SetHandSignal(HandSignalType signal)
        {
            EnsureLayers();
            activeHandSignal = signal;
            currentState = CharacterAnimState.HandSignal;
            string key = signal switch
            {
                HandSignalType.GuestGlass => "guestglass",
                HandSignalType.LadysGlass => "ladysglass",
                HandSignalType.Ice        => "ice",
                HandSignalType.Ashtray    => "ashtray",
                HandSignalType.Menu       => "menu",
                HandSignalType.Towel      => "towel",
                _                         => "guestglass"
            };

            // If user dropped a custom full-body hand-signal pose (host_{id}_sig_{key}.png), swap to it!
            if (!isCustomer && !string.IsNullOrEmpty(currentCharacterId))
            {
                var poseSp = Resources.Load<Sprite>($"Characters/Hostesses/host_{currentCharacterId}_sig_{key}");
                if (poseSp != null) spriteRenderer.sprite = poseSp;
            }

            // Show the animated Yakuza 0 Hand-Signal Gesture right beside the hostess
            ApplyLayer(handSignalLayer, $"Characters/Gestures/sig_{key}");
            if (emoteLayer != null) emoteLayer.enabled = false;
        }

        public void ClearHandSignal()
        {
            activeHandSignal = null;
            if (handSignalLayer != null)
            {
                handSignalLayer.sprite = null;
                handSignalLayer.enabled = false;
            }
            if (defaultBaseSprite != null && spriteRenderer != null)
                spriteRenderer.sprite = defaultBaseSprite;
        }

        public void PlayReaction(bool positive, bool bigSpend = false)
        {
            EnsureLayers();
            reactionPositive = positive;
            reactionTimer = 1.6f;
            ShowEmote(bigSpend ? "emote_money" : (positive ? "emote_heart" : "emote_annoyed"), 1.6f);
            RefreshExpressionOverride();
        }

        private void RefreshExpressionOverride()
        {
            if (spriteRenderer == null || defaultBaseSprite == null) return;
            string folder = isCustomer ? "Characters/Customers" : "Characters/Hostesses";
            string prefix = isCustomer ? currentCharacterId : $"host_{currentCharacterId}";
            if (string.IsNullOrEmpty(prefix)) return;

            Sprite overrideSp = null;
            if (currentState == CharacterAnimState.FeverCheer || (reactionTimer > 0f && reactionPositive))
                overrideSp = Resources.Load<Sprite>($"{folder}/{prefix}_happy");
            else if (currentState == CharacterAnimState.ReactNegative || (reactionTimer > 0f && !reactionPositive))
                overrideSp = Resources.Load<Sprite>($"{folder}/{prefix}_angry");

            spriteRenderer.sprite = overrideSp != null ? overrideSp : defaultBaseSprite;
        }

        private void ShowEmote(string emoteKey, float duration)
        {
            if (emoteLayer == null || activeHandSignal.HasValue) return;
            ApplyLayer(emoteLayer, $"Characters/Emotes/{emoteKey}");
            socialEmoteShowRemaining = duration;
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

        private void LateUpdate()
        {
            if (spriteRenderer == null || !spriteRenderer.gameObject.activeSelf) return;

            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                // Keep 2.5D character upright facing the elevated management camera
                Vector3 toCam = mainCam.transform.position - transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }

            float dt = Time.deltaTime;
            float t = Time.time + phaseOffset;
            bool walking = currentState == CharacterAnimState.Walking || (isCustomer && table != null && table.isGuestWalkingIn);

            // Base scale per role
            float baseS = isCustomer ? 0.68f : 0.72f;
            float breath = 1f + Mathf.Sin(t * 2.1f) * 0.015f;
            float posY = 0f;
            float posX = 0f;
            float tiltZ = 0f;

            if (walking)
            {
                // Stride bob + slight forward lean while walking in/out
                posY = Mathf.Abs(Mathf.Sin(t * 9.5f)) * 0.07f;
                tiltZ = Mathf.Sin(t * 9.5f) * 3.5f;
            }
            else if (currentState == CharacterAnimState.HandSignal && activeHandSignal.HasValue)
            {
                // Hostess perks up, faces manager urgently, and pulses warm highlight
                posY = 0.04f + Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.03f;
                tiltZ = Mathf.Sin(t * 5.2f) * 3.2f;
                AnimateHandSignalGesture(t, activeHandSignal.Value);
            }
            else if (currentState == CharacterAnimState.FeverCheer)
            {
                posY = Mathf.Abs(Mathf.Sin(t * 7.5f)) * 0.085f;
                tiltZ = Mathf.Sin(t * 7.5f) * 6.5f;
                if (socialEmoteShowRemaining <= 0f) ShowEmote("emote_money", 1.8f);
            }
            else if (currentState == CharacterAnimState.ReactNegative)
            {
                tiltZ = (isCustomer ? 6.0f : -5.0f) + Mathf.Sin(t * 14f) * 2.5f;
                if (socialEmoteShowRemaining <= 0f) ShowEmote("emote_annoyed", 1.6f);
            }
            else if (currentState == CharacterAnimState.Waving)
            {
                posY = Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.04f;
                tiltZ = Mathf.Sin(t * 6.5f) * 5.5f;
            }
            else if (currentState == CharacterAnimState.Chatting)
            {
                // Live natural chatting: rhythmic conversational lean-in toward each other + animated head-nods + ambient emotes!
                float towardPartner = isCustomer ? -3.8f : 3.8f;
                float talkNod = Mathf.Sin(t * 3.2f) * 2.4f + Mathf.Sin(t * 6.4f) * 0.8f;
                tiltZ = towardPartner + talkNod;
                posY = Mathf.Max(0f, Mathf.Sin(t * 3.2f)) * 0.022f;
                posX = (isCustomer ? 0.03f : -0.03f) * (0.5f + 0.5f * Mathf.Sin(t * 1.1f));

                // Periodically pop a live ambient social emote (chatting, laughing, drinking toast, or heart)
                socialEmoteTimer -= dt;
                if (socialEmoteTimer <= 0f && socialEmoteShowRemaining <= 0f)
                {
                    socialEmoteTimer = Random.Range(3.2f, 6.2f);
                    float roll = Random.value;
                    if (currentMood >= 78f && roll < 0.35f) ShowEmote("emote_heart", 1.7f);
                    else if (currentMood >= 60f && roll < 0.65f) ShowEmote("emote_laugh", 1.6f);
                    else if (roll < 0.85f) ShowEmote("emote_drink", 1.6f);
                    else ShowEmote("emote_chat", 1.8f);
                }
            }
            else // IdleSeated (waiting calmly with natural breathing + subtle look-around sway)
            {
                tiltZ = Mathf.Sin(t * 0.95f) * 1.6f;
            }

            // Reaction impulse overlay
            if (reactionTimer > 0f)
            {
                reactionTimer -= dt;
                if (reactionPositive)
                    posY += Mathf.Abs(Mathf.Sin(reactionTimer * 10f)) * 0.085f;
                else
                    tiltZ += Mathf.Sin(reactionTimer * 18f) * 5.5f;
                if (reactionTimer <= 0f) RefreshExpressionOverride();
            }

            // Animate floating social emote bob & auto-hide
            if (emoteLayer != null && emoteLayer.enabled)
            {
                socialEmoteShowRemaining -= dt;
                if (socialEmoteShowRemaining <= 0f)
                {
                    emoteLayer.enabled = false;
                }
                else
                {
                    float eBob = Mathf.Sin(t * 5.5f) * 0.045f;
                    float ePulse = 0.36f * (1f + Mathf.Sin(t * 6.5f) * 0.07f);
                    emoteLayer.transform.localPosition = new Vector3(isCustomer ? -0.44f : 0.44f, 1.54f + eBob, -0.035f);
                    emoteLayer.transform.localScale = Vector3.one * ePulse;
                }
            }

            var tr = spriteRenderer.transform;
            tr.localPosition = new Vector3(posX, posY, 0f);
            tr.localScale = new Vector3(baseS, baseS * breath, baseS);
            tr.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
        }

        private void AnimateHandSignalGesture(float t, HandSignalType sig)
        {
            if (handSignalLayer == null || !handSignalLayer.enabled) return;
            var htr = handSignalLayer.transform;
            Vector3 basePos = new Vector3(0.55f, 1.38f, -0.04f);
            float baseScale = 0.44f;

            switch (sig)
            {
                case HandSignalType.Towel:
                    // Distinct wringing / twisting motion
                    htr.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 4f) * 0.02f, 0f);
                    htr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 9.5f) * 18f);
                    htr.localScale = Vector3.one * (baseScale * (1f + Mathf.Sin(t * 9.5f) * 0.06f));
                    break;
                case HandSignalType.Menu:
                    // Book-opening horizontal spread pulse
                    htr.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 4.5f) * 0.025f, 0f);
                    htr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4.5f) * 6f);
                    htr.localScale = new Vector3(baseScale * (1f + Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.14f), baseScale, baseScale);
                    break;
                case HandSignalType.Ice:
                    // Pinching vertical ice-drop dip
                    htr.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 8.0f) * 0.065f, 0f);
                    htr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4.0f) * 7f);
                    htr.localScale = Vector3.one * baseScale;
                    break;
                case HandSignalType.Ashtray:
                    // Flat horizontal tray-swap slide
                    htr.localPosition = basePos + new Vector3(Mathf.Sin(t * 6.5f) * 0.07f, 0f, 0f);
                    htr.localRotation = Quaternion.identity;
                    htr.localScale = Vector3.one * baseScale;
                    break;
                default:
                    // GuestGlass / LadysGlass: raising-glass toast tilt
                    htr.localPosition = basePos + new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.055f, 0f);
                    htr.localRotation = Quaternion.Euler(0f, 0f, 6f + Mathf.Sin(t * 5.5f) * 10f);
                    htr.localScale = Vector3.one * (baseScale * (1f + Mathf.Sin(t * 5.5f) * 0.06f));
                    break;
            }
        }
    }
}
