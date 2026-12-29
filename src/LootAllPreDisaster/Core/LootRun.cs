using System;
using System.Collections.Generic;
using System.Linq;

namespace LootAllPreDisaster.Core;

public enum TakeOutcome
{
    /// <summary>Everything fit; the run carries on.</summary>
    Emptied,

    /// <summary>Only part fit, so the run stops.</summary>
    StorageFull,
}

/// <summary>How many stacks a take moved out of a container, and how many stayed in it.</summary>
public readonly record struct TakeCount(int Taken, int Left);

/// <summary>How a run that went to the end turned out, so a run that looted nothing says why.</summary>
public abstract record RunEnding
{
    /// <summary>Every search ran, and in the modes that take, something was taken. Nothing to add.</summary>
    public sealed record Looted : RunEnding;

    /// <summary>The run lined up searches and none of them happened.</summary>
    public sealed record NothingSearched : RunEnding;

    /// <summary>Some of the run's searches happened and the rest never started.</summary>
    public sealed record SomeNotSearched(int Searched, int Planned) : RunEnding;

    /// <summary>Every container the run took from was empty.</summary>
    public sealed record NothingTaken : RunEnding;
}

/// <summary>
/// The run a press started, until it ends: which furniture it lined up and which containers it still has to empty. A
/// container is emptied once its search has opened it; one that does not fit stops the run.
/// </summary>
public sealed class LootRun
{
    /// <summary>
    /// How long the character must have nothing of the run left before it counts as over. A search can leave the
    /// character's line a moment before it opens its container, so ending at the first idle check could leave the last
    /// container unemptied, with its bag window open.
    /// </summary>
    public const float SettleSeconds = 1f;

    public static readonly LootRun None = new();

    private readonly HashSet<long> _targets;
    private readonly List<long> _toTake;
    private readonly HashSet<long> _takenFrom = new();
    private readonly IReadOnlyList<long> _searches;
    private IReadOnlyList<QueuedAction> _queue;
    private IReadOnlyList<QueuedAction> _toRestart = Array.Empty<QueuedAction>();
    private int _stacksTaken;
    private float? _idleSince;

    public LootRun(RunPlan plan, LootSettings settings)
    {
        _queue = plan.Queue;
        _targets = plan.Queue.Select(action => action.FurnitureId).ToHashSet();
        _toTake = settings.TakesContents ? plan.Leftovers.Concat(plan.Searches).Distinct().ToList() : new List<long>();
        _searches = plan.Searches.Distinct().ToList();
        IsActive = true;
    }

    private LootRun()
    {
        _queue = Array.Empty<QueuedAction>();
        _targets = new HashSet<long>();
        _toTake = new List<long>();
        _searches = Array.Empty<long>();
    }

    public bool IsActive { get; private set; }

    /// <summary>
    /// The character could not get to this furniture. The game then drops everything lined up with it, so what came
    /// after it has to be lined up again. Answers whether the furniture is one the run went for.
    /// </summary>
    public bool CouldNotReach(long furnitureId)
    {
        if (!IsActive) return false;

        var last = _queue.Select(action => action.FurnitureId).ToList().LastIndexOf(furnitureId);

        if (last < 0) return false;

        _toRestart = _queue.Skip(last + 1).ToList();

        return true;
    }

    /// <summary>
    /// The actions to line up again, handed out once. Each time leaves out the furniture that could not be reached and
    /// all before it, so a store where nothing can be reached still comes to an end.
    /// </summary>
    public IReadOnlyList<QueuedAction> TakeRestart()
    {
        var restart = _toRestart;

        _toRestart = Array.Empty<QueuedAction>();

        if (!IsActive || restart.Count == 0) return Array.Empty<QueuedAction>();

        _queue = restart;

        return restart;
    }

    /// <summary>The containers to empty now: those the run takes from that have been opened.</summary>
    public IReadOnlyList<long> DueForTake(Func<long, bool> isSearched) =>
        IsActive ? _toTake.Where(isSearched).ToList() : Array.Empty<long>();

    /// <summary>Kept after the run ends, so a bag window that shows late for a container it took from still closes.</summary>
    public bool WasTakenFrom(long containerId) => _takenFrom.Contains(containerId);

    public TakeOutcome Took(long containerId, TakeCount count)
    {
        _toTake.Remove(containerId);
        _takenFrom.Add(containerId);
        _stacksTaken += Math.Max(0, count.Taken);

        if (count.Left <= 0) return TakeOutcome.Emptied;

        End();

        return TakeOutcome.StorageFull;
    }

    /// <summary>The run's searches that never opened their container, for the log.</summary>
    public IReadOnlyList<long> NotSearched(Func<long, bool> isSearched) => _searches.Where(id => !isSearched(id)).ToList();

    /// <summary>
    /// How a run that went to the end turned out. A search the game turned down, or one taken off the character's line
    /// some other way, never opens its container. The game does not always say why, so the run says it instead.
    /// </summary>
    public RunEnding Ending(Func<long, bool> isSearched)
    {
        var searched = _searches.Count - NotSearched(isSearched).Count;

        if (_searches.Count > 0 && searched == 0) return new RunEnding.NothingSearched();
        if (searched < _searches.Count) return new RunEnding.SomeNotSearched(searched, _searches.Count);
        if (_takenFrom.Count > 0 && _stacksTaken == 0) return new RunEnding.NothingTaken();

        return new RunEnding.Looted();
    }

    /// <summary>How many stacks the run moved into the trunk and bag, for the log.</summary>
    public int StacksTaken => _stacksTaken;

    /// <summary>
    /// Over once the character has had none of the run's targets lined up, and nothing opened waiting to be emptied,
    /// for <see cref="SettleSeconds"/>. A container whose search the player broke off is never opened, so it does not
    /// hold the run open past that.
    /// </summary>
    public bool IsOver(Func<long, bool> isTargetQueued, Func<long, bool> isSearched, float now)
    {
        if (!IsActive) return true;

        if (_targets.Any(isTargetQueued) || DueForTake(isSearched).Count > 0)
        {
            _idleSince = null;

            return false;
        }

        _idleSince ??= now;

        return now - _idleSince.Value >= SettleSeconds;
    }

    public void End() => IsActive = false;
}
