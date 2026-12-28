using ExiledToolkit.Kit;
using LootAllPreDisaster.Core;
using Xunit;

namespace LootAllPreDisaster.Tests;

public class TextsTests
{
    [Fact]
    public void Every_line_has_both_languages_and_matching_slots()
    {
        var problems = TextsCheck.Problems(new[] { typeof(Texts) });

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData(3, 2, "Looting 3 containers and 2 interactions.")]
    [InlineData(1, 1, "Looting 1 container and 1 interaction.")]
    [InlineData(4, 0, "Looting 4 containers.")]
    [InlineData(1, 0, "Looting 1 container.")]
    [InlineData(0, 2, "Starting 2 interactions.")]
    [InlineData(0, 1, "Starting 1 interaction.")]
    public void The_start_toast_counts_each_kind_and_leaves_out_a_kind_with_none(int containers, int rewards, string says)
    {
        Assert.Equal(says, Texts.Started(isChinese: false, containers, rewards));
    }

    [Theory]
    [InlineData(3, 2, "正在搜寻 3 个容器，进行 2 项互动。")]
    [InlineData(4, 0, "正在搜寻 4 个容器。")]
    [InlineData(0, 1, "开始进行 1 项互动。")]
    public void A_chinese_game_gets_the_start_toast_in_chinese(int containers, int rewards, string says)
    {
        Assert.Equal(says, Texts.Started(isChinese: true, containers, rewards));
    }

    [Fact]
    public void A_run_that_looted_nothing_never_ends_silently()
    {
        Assert.Equal(Texts.NothingSearched.En, Texts.Ended(isChinese: false, new RunEnding.NothingSearched()));
        Assert.Equal(Texts.NothingTaken.En, Texts.Ended(isChinese: false, new RunEnding.NothingTaken()));
        Assert.Equal("Searched 2 of 10 containers. The rest were stopped before they started.", Texts.Ended(isChinese: false, new RunEnding.SomeNotSearched(2, 10)));
    }

    [Fact]
    public void A_run_that_went_fine_shows_no_end_toast()
    {
        Assert.Null(Texts.Ended(isChinese: false, new RunEnding.Looted()));
    }
}
