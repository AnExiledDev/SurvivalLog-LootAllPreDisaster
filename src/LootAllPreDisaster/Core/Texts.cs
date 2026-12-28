using System;
using System.Globalization;
using ExiledToolkit.Kit;

namespace LootAllPreDisaster.Core;

/// <summary>Everything the mod says to the player, in English and Simplified Chinese.</summary>
public static class Texts
{
    public static readonly Phrase Source = new("Loot All Pre-Disaster", "灾变前全部搜寻");

    public static readonly Phrase MenuLabel = new("Loot this store", "搜寻整家店");

    public static readonly Phrase MenuTitle = new(
        "Search every container and use every daily reward in the store you're in",
        "搜寻你所在商店的所有容器，并使用所有还有每日奖励的互动");

    public static readonly Phrase NoGame = new("Load a game first.", "请先载入存档。");

    public static readonly Phrase AfterDisaster = new("This only works before the disaster.", "仅在灾变前可用。");

    public static readonly Phrase AtHome = new("You are at home. Go to a store first.", "你在家里。请先前往商店。");

    public static readonly Phrase NothingLeft = new("Nothing left to loot in this store today.", "这家店今天没有可搜寻的东西了。");

    public static readonly Phrase Failed = new(
        "The run couldn't start. Check BepInEx\\loot-all-pre-disaster.log.",
        "无法开始搜寻。请查看 BepInEx\\loot-all-pre-disaster.log。");

    public static readonly Phrase TrunkAndBagFull = new(
        "Your trunk and bag are full. Unload at home, then click Loot this store again to carry on.",
        "后备箱和背包都满了。回家卸货后，再点一次「搜寻整家店」即可继续。");

    public static readonly Phrase BagFull = new(
        "Your bag is full. Unload at home, then click Loot this store again to carry on.",
        "背包满了。回家卸货后，再点一次「搜寻整家店」即可继续。");

    public static readonly Phrase NothingSearched = new(
        "No container was searched. Each search was stopped before it started. Try searching one container yourself to see why.",
        "一个容器都没有搜寻。每次搜寻都在开始前被停下了。你可以自己搜寻一个容器，看看是什么原因。");

    public static readonly Phrase SomeNotSearched = new(
        "Searched {0} of {1} containers. The rest were stopped before they started.",
        "搜寻了 {1} 个容器中的 {0} 个。其余的在开始前被停下了。");

    public static readonly Phrase NothingTaken = new(
        "The containers were empty, so there was nothing to take.",
        "这些容器都是空的，没有东西可拿。");

    public static readonly Counted Containers = new(new("{0} container", "{0} 个容器"), new("{0} containers", "{0} 个容器"));

    public static readonly Counted Interactions = new(new("{0} interaction", "{0} 项互动"), new("{0} interactions", "{0} 项互动"));

    public static readonly Phrase LootingBoth = new("Looting {0} and {1}.", "正在搜寻 {0}，进行 {1}。");

    public static readonly Phrase LootingContainers = new("Looting {0}.", "正在搜寻 {0}。");

    public static readonly Phrase StartingInteractions = new("Starting {0}.", "开始进行 {0}。");

    /// <summary>The toast when a run starts. A run with nothing of one kind leaves that kind out.</summary>
    public static string Started(bool isChinese, int containers, int rewards)
    {
        if (rewards == 0) return LootingContainers.Say(isChinese, Containers.Say(isChinese, containers));
        if (containers == 0) return StartingInteractions.Say(isChinese, Interactions.Say(isChinese, rewards));

        return LootingBoth.Say(isChinese, Containers.Say(isChinese, containers), Interactions.Say(isChinese, rewards));
    }

    /// <summary>The toast when a run ends, or null when it went fine and the bag shows what it got.</summary>
    public static string? Ended(bool isChinese, RunEnding ending) => ending switch
    {
        RunEnding.Looted => null,
        RunEnding.NothingSearched => NothingSearched.Pick(isChinese),
        RunEnding.SomeNotSearched some => SomeNotSearched.Say(isChinese, some.Searched.ToString("#,0", CultureInfo.InvariantCulture), some.Planned.ToString("#,0", CultureInfo.InvariantCulture)),
        RunEnding.NothingTaken => NothingTaken.Pick(isChinese),
        _ => throw new ArgumentOutOfRangeException(nameof(ending), ending, "unknown run ending"),
    };
}
