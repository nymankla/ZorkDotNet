using Xunit;
using ZorkDotNet.Game;

namespace ZorkDotNet.Tests;

/// <summary>
/// The rope (act1.38 ROPE-FUNCTION): away from the dome only TIE and UNTIE get an answer; in the dome it is tied to the
/// railing, taken back, refused while tied, and dropped over the railing while untied.
/// </summary>
public class RopeTests
{
    private static string Do(GameRunner runner, string command)
    {
        var mark = runner.GetOutput().Length;
        runner.Execute(command);
        return runner.GetOutputSince(mark);
    }

    private static GameRunner WithLight(string roomId)
    {
        var runner = new GameRunner();
        runner.Give("LAMP").LightAmount = 1;
        runner.Teleport(roomId);
        return runner;
    }

    private static GameObject Rope(GameRunner runner) => runner.State.World.FindObject(Obj.Rope)!;

    [Theory]
    [InlineData("TAKE ROPE")]
    [InlineData("GET ROPE")]
    [InlineData("CARRY ROPE")]
    public void The_rope_can_be_taken_in_the_attic(string command)
    {
        // Issue #28: every verb but TIE answered "It is not tied to anything.", so the rope could never be taken.
        using var runner = WithLight("ATTIC");

        var output = Do(runner, command);

        Assert.Contains("Taken.", output);
        Assert.DoesNotContain("It is not tied to anything.", output);
        Assert.Equal(runner.State.Winner, Rope(runner).Carrier);
    }

    [Fact]
    public void Away_from_the_dome_tie_and_untie_still_answer()
    {
        using var runner = WithLight("ATTIC");
        Do(runner, "TAKE ROPE");

        Assert.Contains("There is nothing it can be tied to.", Do(runner, "TIE ROPE"));
        Assert.Contains("It is not tied to anything.", Do(runner, "UNTIE ROPE"));
        Assert.Contains("Dropped.", Do(runner, "DROP ROPE"));
        Assert.Equal("ATTIC", Rope(runner).InRoom?.Id);
    }

    [Fact]
    public void The_rope_from_the_attic_takes_you_down_from_the_dome()
    {
        using var runner = WithLight("ATTIC");
        Do(runner, "TAKE ROPE");
        runner.Teleport("DOME");

        Assert.Contains("The rope drops over the side and comes within ten feet of the floor.", Do(runner, "TIE ROPE TO RAILING"));
        Do(runner, "DOWN");

        Assert.Equal("MTORC", runner.State.Here.Id);
    }

    [Fact]
    public void A_tied_rope_cannot_be_taken_and_is_not_described_as_a_coil()
    {
        using var runner = WithLight("DOME");
        runner.Give("ROPE");
        Do(runner, "TIE ROPE TO RAILING");

        Assert.Contains("The rope is tied to the railing.", Do(runner, "TAKE ROPE"));
        Assert.Equal("DOME", Rope(runner).InRoom?.Id);
        var look = Do(runner, "LOOK");
        Assert.Contains("Hanging down from the railing is a rope", look);
        Assert.DoesNotContain("coil of rope", look);

        Assert.Contains("Although you tied it incorrectly, the rope becomes free.", Do(runner, "UNTIE ROPE"));
        Assert.Contains("coil of rope", Do(runner, "LOOK"));
        Assert.Contains("Taken.", Do(runner, "TAKE ROPE"));
    }

    [Fact]
    public void An_untied_rope_dropped_in_the_dome_falls_to_the_torch_room()
    {
        using var runner = WithLight("DOME");
        runner.Give("ROPE");

        var output = Do(runner, "DROP ROPE");

        Assert.Contains("The rope drops gently to the floor below.", output);
        Assert.DoesNotContain("Dropped.", output);
        Assert.Equal("MTORC", Rope(runner).InRoom?.Id);
    }

    [Fact]
    public void In_the_dome_the_rope_ties_only_to_the_railing()
    {
        // TIE (act1.38) answers when ROPE-FUNCTION has nothing to say about the other object.
        using var runner = WithLight("DOME");
        runner.Give("ROPE");

        Assert.Contains("You can't tie it to that.", Do(runner, "TIE ROPE TO LAMP"));
        Assert.False(runner.State.GetFlag(Flag.Dome));
    }
}
