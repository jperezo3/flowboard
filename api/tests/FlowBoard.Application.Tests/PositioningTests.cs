using FlowBoard.Domain;
using FluentAssertions;

namespace FlowBoard.Application.Tests;

public sealed class PositioningTests
{
    [Fact]
    public void Between_two_cards_lands_on_the_midpoint()
    {
        Positioning.Between(1000, 2000).Should().Be(1500);
    }

    [Fact]
    public void Between_two_cards_is_strictly_inside_the_gap()
    {
        var position = Positioning.Between(1000, 1001);

        position.Should().BeGreaterThan(1000).And.BeLessThan(1001);
    }

    [Fact]
    public void Empty_column_starts_at_one_step()
    {
        Positioning.Between(null, null).Should().Be(Positioning.Step);
    }

    [Fact]
    public void Appending_goes_one_step_after_the_last_card()
    {
        Positioning.Between(3000, null).Should().Be(4000);
    }

    [Fact]
    public void Inserting_at_the_top_goes_one_step_before_the_first_card()
    {
        Positioning.Between(null, 1000).Should().Be(0);
    }

    [Fact]
    public void Repeated_inserts_at_the_same_spot_eventually_ask_for_a_rebalance()
    {
        double before = 1000, after = 2000;
        var inserts = 0;
        while (!Positioning.NeedsRebalance(before, after))
        {
            after = Positioning.Between(before, after);
            inserts++;
        }

        inserts.Should().BeGreaterThan(20, "halving a gap of 1000 takes many inserts before it drops under 1e-6");
        (after - before).Should().BeLessThan(Positioning.MinGap);
    }

    [Fact]
    public void Spread_renumbers_in_steps_of_one_thousand()
    {
        Positioning.Spread(3).Should().Equal(1000, 2000, 3000);
    }
}
