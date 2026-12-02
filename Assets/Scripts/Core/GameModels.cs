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
        public CustomerTier tier;
        public AppealTrait preferredTrait;
        public ServiceStat preferredService = ServiceStat.Talk;
        public bool isLongSession = false;
        public string requestedHostessId; // Optional nomination / VIP regular
        public string requestedHostessName;
        public float patienceSeconds = 20f;
        public int baseSpendPerMinute = 5000;

        public string ServiceDesireText => preferredService switch
        {
            ServiceStat.Party => "Wants to party",
            ServiceStat.Love  => "Wants love",
            ServiceStat.Skill => "Wants to be pampered",
            _                 => "Wants to talk"
        };
    }
}
