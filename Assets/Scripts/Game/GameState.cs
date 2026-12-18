using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestStage
{
    Intro,
    CheckMailbox,
    CheckRecipeBook,
    FindLantern,
    FindFirstIngredient,
    ExploreForest,
    BrewPotion
}

public static class GameState
{
    public static bool HasFinishedMorningIntro { get; private set; }
    public static bool HasReadLetter { get; private set; }
    public static bool HasCheckedRecipeBook { get; private set; }

    public static bool HasLantern { get; private set; }

    public static bool HasFirstIngredient { get; private set; }
    public static bool HasSecondIngredient { get; private set; }
    public static bool HasThirdIngredient { get; private set; }

    [Serializable]
    public class Progress
    {
        public bool morning, letter, book, lantern, first, second, third, zone2Intro, zone31Intro;
        public int[] mushrooms;
        public string[] shards;
    }

    public static bool Zone2IntroSeen { get; private set; }
    public static bool Zone31IntroSeen { get; private set; }
    private static readonly HashSet<string> _shards = new HashSet<string>();
    public static int ShardCount => _shards.Count;
    public static bool HasShard(string id) => _shards.Contains(id);
    public static void CollectShard(string id) { _shards.Add(id); }
    public static void MarkZone2Intro() { Zone2IntroSeen = true; }
    public static void MarkZone31Intro() { Zone31IntroSeen = true; }

    public static Progress CaptureProgress()
    {
        return new Progress {
            morning = HasFinishedMorningIntro, letter = HasReadLetter, book = HasCheckedRecipeBook,
            lantern = HasLantern, first = HasFirstIngredient, second = HasSecondIngredient,
            third = HasThirdIngredient, zone2Intro = Zone2IntroSeen, zone31Intro = Zone31IntroSeen,
            mushrooms = new List<int>(_collectedGhostMushrooms).ToArray(),
            shards = new List<string>(_shards).ToArray()
        };
    }

    public static void RestoreProgress(Progress p)
    {
        HasFinishedMorningIntro = p.morning; HasReadLetter = p.letter; HasCheckedRecipeBook = p.book;
        HasLantern = p.lantern; HasFirstIngredient = p.first; HasSecondIngredient = p.second;
        HasThirdIngredient = p.third; Zone2IntroSeen = p.zone2Intro; Zone31IntroSeen = p.zone31Intro;
        _collectedGhostMushrooms.Clear(); _shards.Clear();
        if (p.mushrooms != null) foreach (int id in p.mushrooms) _collectedGhostMushrooms.Add(id);
        if (p.shards != null) foreach (string id in p.shards) _shards.Add(id);
        UpdateQuest(false);
    }

    public static void StartNewGame() { RestoreProgress(new Progress()); }

    private static readonly HashSet<int> _collectedGhostMushrooms = new HashSet<int>();

    public static int GhostMushroomCount => _collectedGhostMushrooms.Count;

    public static bool HasGhostMushroom(int id)
    {
        return _collectedGhostMushrooms.Contains(id);
    }

    public static int IngredientCount
    {
        get
        {
            int count = 0;

            if (HasFirstIngredient)
                count++;

            if (HasSecondIngredient)
                count++;

            if (HasThirdIngredient)
                count++;

            return count;
        }
    }

    public static QuestStage CurrentQuest { get; private set; }

    public static event Action OnStateChanged;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        HasFinishedMorningIntro = false;
        HasReadLetter = false;
        HasCheckedRecipeBook = false;

        HasLantern = false;

        HasFirstIngredient = false;
        HasSecondIngredient = false;
        HasThirdIngredient = false;
        _collectedGhostMushrooms.Clear();
        _shards.Clear();
        Zone2IntroSeen = Zone31IntroSeen = false;

        CurrentQuest = QuestStage.Intro;

        OnStateChanged = null;
    }

    public static void CompleteMorningIntro()
    {
        if (HasFinishedMorningIntro)
            return;

        HasFinishedMorningIntro = true;
        UpdateQuest();
    }

    public static void ReadLetter()
    {
        if (HasReadLetter)
            return;

        HasReadLetter = true;
        UpdateQuest();
    }

    public static void CheckRecipeBook()
    {
        if (HasCheckedRecipeBook)
            return;

        HasCheckedRecipeBook = true;
        UpdateQuest();
    }

    public static void CollectLantern()
    {
        if (HasLantern)
            return;

        HasLantern = true;
        UpdateQuest();
    }

    public static void CollectFirstIngredient()
    {
        if (HasFirstIngredient)
            return;

        HasFirstIngredient = true;
        UpdateQuest();
    }

    public static void CollectSecondIngredient()
    {
        if (HasSecondIngredient)
            return;

        HasSecondIngredient = true;
        UpdateQuest();
    }

    public static bool CollectGhostMushroom(int id)
    {
        if (id < 0 || id > 2 || !_collectedGhostMushrooms.Add(id))
        {
            return false;
        }

        if (_collectedGhostMushrooms.Count == 3)
        {
            HasSecondIngredient = true;
        }

        UpdateQuest();
        return true;
    }

    public static void CollectThirdIngredient()
    {
        if (HasThirdIngredient)
            return;

        HasThirdIngredient = true;
        UpdateQuest();
    }

    private static void UpdateQuest(bool notify = true)
    {
        if (!HasFinishedMorningIntro)
        {
            CurrentQuest = QuestStage.Intro;
        }
        else if (!HasReadLetter)
        {
            CurrentQuest = QuestStage.CheckMailbox;
        }
        else if (!HasCheckedRecipeBook)
        {
            CurrentQuest = QuestStage.CheckRecipeBook;
        }
        else if (!HasLantern)
        {
            CurrentQuest = QuestStage.FindLantern;
        }
        else if (IngredientCount == 0)
        {
            CurrentQuest = QuestStage.FindFirstIngredient;
        }
        else if (IngredientCount < 3)
        {
            CurrentQuest = QuestStage.ExploreForest;
        }
        else
        {
            CurrentQuest = QuestStage.BrewPotion;
        }

        if (notify) OnStateChanged?.Invoke();
    }

    public static string GetQuestDescription()
    {
        switch (CurrentQuest)
        {
            case QuestStage.Intro:
                return "";

            case QuestStage.CheckMailbox:
                return "Check the mailbox";

            case QuestStage.CheckRecipeBook:
                return "Check the recipe book";

            case QuestStage.FindLantern:
                return "Pick up the lantern";

            case QuestStage.FindFirstIngredient:
                return "Find Lunar Leaf";

            case QuestStage.ExploreForest:
                if (!HasSecondIngredient)
                {
                    return "Collect Ghost Mushrooms (" + GhostMushroomCount + "/3)";
                }
                return "Find Anima";

            case QuestStage.BrewPotion:
                return "Brew the potion";

            default:
                return "";
        }
    }
}
