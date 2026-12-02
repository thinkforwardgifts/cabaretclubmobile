using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Hostesses
{
    [Serializable]
    public class TrainingChoice
    {
        public string choiceText;
        public ServiceStat targetStat;
        public int statBonus;
        public string replyText;
    }

    [Serializable]
    public class TrainingChapter
    {
        public string locationName; // e.g., "Cozy Jazz Cafe", "Rooftop Bar", "Yakiniku Restaurant", "Night Walk"
        public string prompt;
        public List<TrainingChoice> choices = new List<TrainingChoice>();
    }

    [Serializable]
    public class HostessTrainingArc
    {
        public string hostessId;
        public string nicheTitle;
        public string backstory;
        public int completedChapters;
        public bool wantsToTalk = true;
        public List<TrainingChapter> chapters = new List<TrainingChapter>();
    }

    /// <summary>
    /// Manages between-shift Special Training dates, (!) notification flags,
    /// hostess backstories, and niche-specific Service Stat upgrades.
    /// </summary>
    public class SpecialTrainingManager : MonoBehaviour
    {
        public List<HostessTrainingArc> arcs = new List<HostessTrainingArc>();

        public bool AnyHostessWantsToTalk =>
            arcs.Exists(a => a.wantsToTalk && a.completedChapters < a.chapters.Count);

        public HostessTrainingArc GetArc(string hostessId) =>
            arcs.Find(a => a.hostessId == hostessId);

        public void MarkReadyAfterShift(string hostessId)
        {
            var arc = GetArc(hostessId);
            if (arc != null && arc.completedChapters < arc.chapters.Count)
                arc.wantsToTalk = true;
        }

        public string ApplyChoice(HostessData hostess, int choiceIndex)
        {
            var arc = GetArc(hostess.id);
            if (arc == null || !arc.wantsToTalk || arc.completedChapters >= arc.chapters.Count)
                return string.Empty;

            var chapter = arc.chapters[arc.completedChapters];
            if (choiceIndex < 0 || choiceIndex >= chapter.choices.Count)
                return string.Empty;

            var choice = chapter.choices[choiceIndex];
            switch (choice.targetStat)
            {
                case ServiceStat.Talk:  hostess.stats.talk  = Mathf.Min(200, hostess.stats.talk + choice.statBonus); break;
                case ServiceStat.Party: hostess.stats.party = Mathf.Min(200, hostess.stats.party + choice.statBonus); break;
                case ServiceStat.Love:  hostess.stats.love  = Mathf.Min(200, hostess.stats.love + choice.statBonus); break;
                case ServiceStat.Skill: hostess.stats.skill = Mathf.Min(200, hostess.stats.skill + choice.statBonus); break;
            }

            arc.completedChapters++;
            arc.wantsToTalk = false;
            return choice.replyText;
        }
    }
}
