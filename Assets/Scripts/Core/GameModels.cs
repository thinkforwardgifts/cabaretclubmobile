using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public enum AppealTrait
    {
        Sexy,
        Beauty,
        Cute,
        Funny,
        Classy,
        Wild
    }

    public enum ServiceStat
    {
        Talk,
        Party,
        Love,
        Skill
    }

    public enum CustomerTier
    {
        Poor,
        Average,
        Wealthy,
        MegaRich
    }

    public enum CustomerArchetype
    {
        YoungSalaryman = 0,
        Mid30sBusinessman = 1,
        FlashySpender = 2,
        OlderDistinguished = 3,
        TiredOfficeWorker = 4,
        FriendlyParty = 5,
        SternHighRoller = 6,
        DrunkRegular = 7
    }

    public enum HandSignalType
    {
        GuestGlass,
        LadysGlass,
        Ice,
        Ashtray,
        Menu,
        Towel
    }

    [Serializable]
    public class HostessStats
    {
        public int sexy;
        public int beauty;
        public int cute;
        public int funny;
        public int classy = 60;
        public int wild = 60;

        public int talk;
        public int party;
        public int love;
        public int skill;

        public int GetAppeal(AppealTrait trait) => trait switch
        {
            AppealTrait.Sexy => sexy,
            AppealTrait.Beauty => beauty,
            AppealTrait.Cute => cute,
            AppealTrait.Funny => funny,
            AppealTrait.Classy => classy,
            AppealTrait.Wild => wild,
            _ => 0
        };
    }

    [Serializable]
    public class HostessData
    {
        public string id;
        public string displayName;
        public string japaneseName;
        public string archetype;
        public string bio;
        public int level = 1;
        public int xp = 0;
        public float maxStamina = 100f;
        public float currentStamina = 100f;
        public int hourlyWage = 1500;
        public HostessStats stats = new HostessStats();
    }

    [Serializable]
    public class HostessRosterWrapper
    {
        public List<HostessData> hostesses = new List<HostessData>();
    }

    [Serializable]
    public class CustomerData
    {
        public string customerName;
        public CustomerArchetype archetype = CustomerArchetype.YoungSalaryman;
        public string portraitKey = "cust_01";
        public CustomerTier tier;
        public AppealTrait preferredTrait;
        public ServiceStat preferredService = ServiceStat.Talk;
        public bool isLongSession = false;
        public string requestedHostessId; // Optional nomination / VIP regular
        public string requestedHostessName;
        public float patienceSeconds = 20f;
        public int baseSpendPerMinute = 5000;

        public Color SuitColor => archetype switch
        {
            CustomerArchetype.YoungSalaryman     => new Color(0.11f, 0.13f, 0.19f), // #1D2230 Charcoal-navy
            CustomerArchetype.Mid30sBusinessman  => new Color(0.13f, 0.14f, 0.16f), // #222428 Charcoal pinstripe
            CustomerArchetype.FlashySpender      => new Color(0.29f, 0.06f, 0.12f), // #4A101E Bubble-era burgundy
            CustomerArchetype.OlderDistinguished => new Color(0.12f, 0.09f, 0.08f), // #1E1815 Espresso bespoke
            CustomerArchetype.TiredOfficeWorker  => new Color(0.20f, 0.21f, 0.23f), // #34363A Rumpled slate-grey
            CustomerArchetype.FriendlyParty      => new Color(0.12f, 0.17f, 0.27f), // #1E2B44 Smart navy blazer
            CustomerArchetype.SternHighRoller    => new Color(0.08f, 0.08f, 0.09f), // #141416 Matte black bespoke
            CustomerArchetype.DrunkRegular       => new Color(0.23f, 0.16f, 0.12f), // #3B281E Warm brown tweed
            _                                    => new Color(0.14f, 0.15f, 0.20f)
        };

        public string ServiceDesireText => preferredService switch
        {
            ServiceStat.Party => "Wants to party",
            ServiceStat.Love  => "Wants love",
            ServiceStat.Skill => "Wants to be pampered",
            _                 => "Wants to talk"
        };
    }
}
