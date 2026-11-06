using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Tests;

public class SegmentServiceTests
{
    private static readonly SegmentUpdate[] Updates = [new SegmentUpdate(1, "  Azbil  ", null, null)];

    [Fact]
    public async Task Names_are_trimmed_before_saving()
    {
        var repository = new FakeSegmentRepository();
        var service = new SegmentService(repository, new FakeGraphNotifier());

        await service.UpdateAsync(Updates, CancellationToken.None);

        Assert.Equal("Azbil", repository.SavedUpdates!.Single().Name);
    }

    [Fact]
    public async Task Open_pages_are_told_after_a_save()
    {
        var notifier = new FakeGraphNotifier();
        var service = new SegmentService(new FakeSegmentRepository(), notifier);

        await service.UpdateAsync(Updates, CancellationToken.None);

        Assert.Equal(1, notifier.SettingsChangedCount);
    }

    [Fact]
    public async Task Open_pages_are_not_told_when_nothing_was_saved()
    {
        var notifier = new FakeGraphNotifier();
        var service = new SegmentService(new FakeSegmentRepository { UpdateResult = false }, notifier);

        await service.UpdateAsync(Updates, CancellationToken.None);

        Assert.Equal(0, notifier.SettingsChangedCount);
    }
}
