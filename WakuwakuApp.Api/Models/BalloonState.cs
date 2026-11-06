namespace WakuwakuApp.Api.Models;

/// <summary>
/// The shared balloon. PopCount is how many balloons have popped so far.
/// Progress is how many clicks have gone into the current balloon.
/// </summary>
public record BalloonState(long TotalClicks, int ClicksPerBurst, long PopCount, int Progress);
