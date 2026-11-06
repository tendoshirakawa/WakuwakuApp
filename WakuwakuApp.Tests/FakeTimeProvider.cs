namespace WakuwakuApp.Tests;

/// <summary>
/// A clock that always returns the same time, so that tests give the same result on every run.
/// </summary>
public class FakeTimeProvider(DateTime utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(utcNow);
}
