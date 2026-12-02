using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.Customization
{
    /// <summary>
    /// Manages hostess dress-up customization: layered 2D portrait preview,
    /// equipping Dress/Hair/Makeup/Accessories, and live stat preview.
    /// </summary>
    public class DressUpController : MonoBehaviour
    {
        [Header("Layered Portrait UI")]
        public Image baseBodyLayer;
        public Image dressLayer;
        public Image hairLayer;
        public Image makeupLayer;
        public Image accessoryLayer;

        [Header("Stat Preview Text")]
        public TMP_Text hostessNameText;
        public TMP_Text appealStatsText;   // Sexy / Beauty / Cute / Funny
        public TMP_Text serviceStatsText;  // Talk / Party / Love / Skill

        [Header("Catalog & Loadouts")]
        public List<WardrobeItem> catalog = new List<WardrobeItem>();
        private readonly Dictionary<string, HostessLoadout> loadouts = new Dictionary<string, HostessLoadout>();
        private readonly HashSet<string> unlockedItemIds = new HashSet<string>();

        private HostessData currentHostess;

        private void Awake()
        {
            LoadCatalogFromJson();
        }

        public void OpenForHostess(HostessData hostess)
        {
            currentHostess = hostess;
            if (!loadouts.ContainsKey(hostess.id))
            {
                loadouts[hostess.id] = new HostessLoadout { hostessId = hostess.id };
            }
            RefreshPreview();
        }

        public HostessLoadout GetLoadout(string hostessId)
        {
            return loadouts.TryGetValue(hostessId, out var loadout) ? loadout : null;
        }

        public bool IsUnlocked(string itemId) => unlockedItemIds.Contains(itemId);

        public bool TryUnlockAndEquip(string itemId, ref int clubCash)
        {
            WardrobeItem item = catalog.Find(i => i.id == itemId);
            if (item == null) return false;

            if (!unlockedItemIds.Contains(itemId))
            {
                if (clubCash < item.price)
                    return false;

                clubCash -= item.price;
                unlockedItemIds.Add(itemId);
            }

            EquipItem(item);
            return true;
        }

        public void EquipItem(WardrobeItem item)
        {
            if (currentHostess == null || item == null)
                return;

            if (!loadouts.TryGetValue(currentHostess.id, out var loadout))
            {
                loadout = new HostessLoadout { hostessId = currentHostess.id };
                loadouts[currentHostess.id] = loadout;
            }

            loadout.SetEquippedId(item.slot, item.id);
            RefreshPreview();
        }

        public void RefreshPreview()
        {
            if (currentHostess == null) return;

            HostessLoadout loadout = GetLoadout(currentHostess.id);
            ApplyLayer(dressLayer, loadout?.dressId);
            ApplyLayer(hairLayer, loadout?.hairstyleId);
            ApplyLayer(makeupLayer, loadout?.makeupId);
            ApplyLayer(accessoryLayer, loadout?.accessoryId);

            HostessStats effective = HostessStatsCalculator.GetEffectiveStats(currentHostess, loadout, catalog);

            if (hostessNameText != null)
                hostessNameText.text = $"{currentHostess.displayName} ({currentHostess.japaneseName})";

            if (appealStatsText != null)
            {
                appealStatsText.text =
                    $"Sexy: {effective.sexy}\nBeauty: {effective.beauty}\n" +
                    $"Cute: {effective.cute}\nFunny: {effective.funny}";
            }

            if (serviceStatsText != null)
            {
                serviceStatsText.text =
                    $"Talk: {effective.talk}\nParty: {effective.party}\n" +
                    $"Love: {effective.love}\nSkill: {effective.skill}";
            }
        }

        private void ApplyLayer(Image targetLayer, string itemId)
        {
            if (targetLayer == null) return;

            if (string.IsNullOrEmpty(itemId))
            {
                targetLayer.enabled = false;
                return;
            }

            WardrobeItem item = catalog.Find(i => i.id == itemId);
            if (item != null && item.layeredSprite != null)
            {
                targetLayer.sprite = item.layeredSprite;
                targetLayer.enabled = true;
            }
            else
            {
                targetLayer.enabled = false;
            }
        }

        private void LoadCatalogFromJson()
        {
            TextAsset json = Resources.Load<TextAsset>("Data/wardrobe");
            if (json == null) return;

            var wrapper = JsonUtility.FromJson<WardrobeCatalogWrapper>(json.text);
            if (wrapper?.items == null) return;

            catalog = wrapper.items;
            foreach (var item in catalog)
            {
                if (item.unlockedByDefault)
                    unlockedItemIds.Add(item.id);
            }
        }
    }
}
