using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

public class SegmentServiceTests
{
    [Fact]
    public async Task Names_are_trimmed_before_saving()
    {
        var repository = new FakeSegmentRepository();
        var service = new SegmentService(repository);

        await service.UpdateAsync([new SegmentUpdate(1, "  Azbil  ", null, null)], CancellationToken.None);

        Assert.Equal("Azbil", repository.SavedUpdates!.Single().Name);
    }
}
