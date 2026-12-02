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
        OverworkedClerk = 1,
        CheerfulSalesRep = 2,
        QuietAccountant = 3,
        TiredOfficeWorker = 4,
        FriendlyParty = 5,
        Mid30sBusinessman = 6,
        RealEstateBroker = 7,
        MediaProducer = 8,
        BankingManager = 9,
        RegionalBuyer = 10,
        FlashySpender = 11,
        IvoryPlayboy = 12,
        SternHighRoller = 13,
        NightclubInvestor = 14,
        OlderDistinguished = 15,
        ArtsPatron = 16,
        RetiredPresident = 17,
        DrunkRegular = 18,
        HardboiledRegular = 19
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
            CustomerArchetype.YoungSalaryman     => new Color(0.11f, 0.13f, 0.19f),
            CustomerArchetype.OverworkedClerk    => new Color(0.20f, 0.22f, 0.25f),
            CustomerArchetype.CheerfulSalesRep   => new Color(0.10f, 0.14f, 0.22f),
            CustomerArchetype.QuietAccountant    => new Color(0.15f, 0.13f, 0.12f),
            CustomerArchetype.TiredOfficeWorker  => new Color(0.19f, 0.20f, 0.21f),
            CustomerArchetype.FriendlyParty      => new Color(0.12f, 0.17f, 0.27f),
            CustomerArchetype.Mid30sBusinessman  => new Color(0.13f, 0.14f, 0.16f),
            CustomerArchetype.RealEstateBroker   => new Color(0.08f, 0.11f, 0.18f),
            CustomerArchetype.MediaProducer      => new Color(0.15f, 0.11f, 0.09f),
            CustomerArchetype.BankingManager     => new Color(0.11f, 0.12f, 0.13f),
            CustomerArchetype.RegionalBuyer      => new Color(0.25f, 0.23f, 0.21f),
            CustomerArchetype.FlashySpender      => new Color(0.29f, 0.06f, 0.12f),
            CustomerArchetype.IvoryPlayboy       => new Color(0.84f, 0.80f, 0.74f),
            CustomerArchetype.SternHighRoller    => new Color(0.08f, 0.08f, 0.09f),
            CustomerArchetype.NightclubInvestor  => new Color(0.06f, 0.19f, 0.17f),
            CustomerArchetype.OlderDistinguished => new Color(0.12f, 0.09f, 0.08f),
            CustomerArchetype.ArtsPatron         => new Color(0.17f, 0.13f, 0.16f),
            CustomerArchetype.RetiredPresident   => new Color(0.09f, 0.13f, 0.20f),
            CustomerArchetype.DrunkRegular       => new Color(0.23f, 0.16f, 0.12f),
            CustomerArchetype.HardboiledRegular  => new Color(0.15f, 0.16f, 0.14f),
            _                                    => new Color(0.14f, 0.15f, 0.20f)
        };

        public float HeightScale => archetype switch
        {
            CustomerArchetype.SternHighRoller or CustomerArchetype.IvoryPlayboy => 1.04f,
            CustomerArchetype.FlashySpender or CustomerArchetype.RealEstateBroker => 1.02f,
            CustomerArchetype.TiredOfficeWorker or CustomerArchetype.OverworkedClerk or CustomerArchetype.RetiredPresident => 0.96f,
            _ => 1.00f
        };

        public bool WearsGlasses => archetype is
            CustomerArchetype.OverworkedClerk or CustomerArchetype.QuietAccountant or
            CustomerArchetype.Mid30sBusinessman or CustomerArchetype.MediaProducer or
            CustomerArchetype.FlashySpender or CustomerArchetype.OlderDistinguished or CustomerArchetype.ArtsPatron;

        public string ServiceDesireText => preferredService switch
        {
            ServiceStat.Party => "Wants to party",
            ServiceStat.Love  => "Wants love",
            ServiceStat.Skill => "Wants to be pampered",
            _                 => "Wants to talk"
        };
    }
}
