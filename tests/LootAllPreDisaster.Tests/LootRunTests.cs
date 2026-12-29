using LootAllPreDisaster.Core;
using Xunit;

namespace LootAllPreDisaster.Tests;

public class LootRunTests
{
    private static readonly LootSettings Take = new(LootMode.WalkAndTake);
    private static readonly LootSettings Open = new(LootMode.WalkAndOpen);

    private static RunPlan Plan(long[] searches, long[]? leftovers = null) => new(
        searches.SelectMany(id => new[] { new QueuedAction(100, id), new QueuedAction(1919, id) }).ToList(),
        searches,
        0,
        leftovers ?? Array.Empty<long>());

    [Fact]
    public void A_container_is_due_for_taking_once_its_search_has_opened_it()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Take);

        Assert.Empty(run.DueForTake(_ => false));
        Assert.Equal(new long[] { 2 }, run.DueForTake(id => id == 2));
    }

    [Fact]
    public void Leftovers_are_due_at_once_and_before_the_searches()
    {
        var run = new LootRun(Plan(new long[] { 1 }, new long[] { 9 }), Take);

        Assert.Equal(new long[] { 9, 1 }, run.DueForTake(_ => true));
    }

    [Fact]
    public void Mode_one_takes_nothing_for_the_player()
    {
        var run = new LootRun(Plan(new long[] { 1 }, new long[] { 9 }), Open);

        Assert.Empty(run.DueForTake(_ => true));
    }

    [Fact]
    public void A_container_emptied_is_not_taken_from_again()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.Equal(TakeOutcome.Emptied, run.Took(1, new TakeCount(2, 0)));
        Assert.Empty(run.DueForTake(_ => true));
        Assert.True(run.IsActive);
    }

    [Fact]
    public void The_run_remembers_what_it_took_from_after_it_ends()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Take);

        run.Took(1, new TakeCount(2, 0));
        run.End();

        Assert.True(run.WasTakenFrom(1));
        Assert.False(run.WasTakenFrom(2));
    }

    [Fact]
    public void A_container_that_only_part_fits_stops_the_run()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Take);

        Assert.Equal(TakeOutcome.StorageFull, run.Took(1, new TakeCount(1, 3)));
        Assert.False(run.IsActive);
        Assert.Empty(run.DueForTake(_ => true));
    }

    [Fact]
    public void The_run_is_not_over_while_a_target_is_still_lined_up()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.False(run.IsOver(id => id == 1, _ => false, 0f));
        Assert.False(run.IsOver(id => id == 1, _ => false, 60f));
    }

    [Fact]
    public void The_run_is_not_over_while_an_opened_container_waits_to_be_emptied()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.False(run.IsOver(_ => false, _ => true, 0f));
        Assert.False(run.IsOver(_ => false, _ => true, 60f));
    }

    [Fact]
    public void An_idle_run_only_ends_once_it_has_stayed_idle_for_the_settle_time()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.False(run.IsOver(_ => false, _ => false, 10f));
        Assert.False(run.IsOver(_ => false, _ => false, 10f + LootRun.SettleSeconds / 2));
        Assert.True(run.IsOver(_ => false, _ => false, 10f + LootRun.SettleSeconds));
    }

    [Fact]
    public void A_container_that_opens_during_the_settle_time_is_still_emptied()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.False(run.IsOver(_ => false, _ => false, 10f));
        Assert.Equal(new long[] { 1 }, run.DueForTake(_ => true));
        Assert.False(run.IsOver(_ => false, _ => true, 10.5f));
        run.Took(1, new TakeCount(2, 0));
        Assert.False(run.IsOver(_ => false, _ => true, 11f));
        Assert.True(run.IsOver(_ => false, _ => true, 11f + LootRun.SettleSeconds));
    }

    [Fact]
    public void A_search_the_player_broke_off_does_not_hold_the_run_open()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        Assert.False(run.IsOver(_ => false, _ => false, 0f));
        Assert.True(run.IsOver(_ => false, _ => false, LootRun.SettleSeconds));
    }

    // The game drops the whole line when one walk fails, so a blocked first container used to mean nothing was looted.
    [Fact]
    public void A_container_out_of_reach_is_skipped_and_the_rest_is_lined_up_again()
    {
        var run = new LootRun(Plan(new long[] { 1, 2, 3 }), Open);

        Assert.True(run.CouldNotReach(1));
        Assert.Equal(new long[] { 2, 2, 3, 3 }, run.TakeRestart().Select(action => action.FurnitureId));
        Assert.Empty(run.TakeRestart());
    }

    [Fact]
    public void What_came_before_the_container_out_of_reach_is_not_lined_up_again()
    {
        var run = new LootRun(Plan(new long[] { 1, 2, 3 }), Open);

        run.CouldNotReach(2);

        Assert.Equal(new long[] { 3, 3 }, run.TakeRestart().Select(action => action.FurnitureId));
    }

    [Fact]
    public void A_store_where_nothing_can_be_reached_runs_out_of_things_to_line_up()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Open);

        run.CouldNotReach(1);
        Assert.Equal(2, run.TakeRestart().Count);
        run.CouldNotReach(2);
        Assert.Empty(run.TakeRestart());
        Assert.False(run.CouldNotReach(1));
        Assert.Empty(run.TakeRestart());
    }

    [Fact]
    public void A_failed_walk_to_something_else_does_not_restart_the_run()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Open);

        Assert.False(run.CouldNotReach(99));
        Assert.Empty(run.TakeRestart());
    }

    [Fact]
    public void An_order_from_the_player_after_a_failed_walk_still_ends_the_run()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Open);

        run.CouldNotReach(1);
        run.End();

        Assert.Empty(run.TakeRestart());
        Assert.False(run.CouldNotReach(2));
    }

    [Fact]
    public void An_ended_run_is_over_at_once()
    {
        var run = new LootRun(Plan(new long[] { 1 }), Take);

        run.End();

        Assert.True(run.IsOver(id => id == 1, _ => true, 0f));
        Assert.False(LootRun.None.IsActive);
    }

    // The report this guards: the start toast counted the containers, then nothing was searched and the run ended
    // without a word.
    [Fact]
    public void A_run_whose_searches_all_never_started_says_nothing_was_searched()
    {
        var run = new LootRun(Plan(new long[] { 1, 2, 3 }), Open);

        Assert.Equal(new RunEnding.NothingSearched(), run.Ending(_ => false));
        Assert.Equal(new long[] { 1, 2, 3 }, run.NotSearched(_ => false));
    }

    [Fact]
    public void A_run_where_only_some_searches_ran_says_how_many()
    {
        var run = new LootRun(Plan(new long[] { 1, 2, 3 }), Open);

        Assert.Equal(new RunEnding.SomeNotSearched(2, 3), run.Ending(id => id != 3));
        Assert.Equal(new long[] { 3 }, run.NotSearched(id => id != 3));
    }

    [Fact]
    public void A_run_that_emptied_only_empty_containers_says_there_was_nothing_to_take()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Take);

        run.Took(1, new TakeCount(0, 0));
        run.Took(2, new TakeCount(0, 0));

        Assert.Equal(new RunEnding.NothingTaken(), run.Ending(_ => true));
    }

    [Fact]
    public void A_run_that_took_something_ends_quietly()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Take);

        run.Took(1, new TakeCount(0, 0));
        run.Took(2, new TakeCount(3, 0));

        Assert.Equal(new RunEnding.Looted(), run.Ending(_ => true));
    }

    [Fact]
    public void Mode_one_ends_quietly_once_every_container_is_open_since_the_player_takes_the_items()
    {
        var run = new LootRun(Plan(new long[] { 1, 2 }), Open);

        Assert.Equal(new RunEnding.Looted(), run.Ending(_ => true));
    }

    [Fact]
    public void A_run_with_only_interactions_ends_quietly()
    {
        var run = new LootRun(new RunPlan(new[] { new QueuedAction(500, 7) }, Array.Empty<long>(), 1, Array.Empty<long>()), Take);

        Assert.Equal(new RunEnding.Looted(), run.Ending(_ => false));
    }
}
