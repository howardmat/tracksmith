using Shouldly;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class SmokeTests
{
    [Fact]
    public void TestProjectRuns() => true.ShouldBeTrue();
}
