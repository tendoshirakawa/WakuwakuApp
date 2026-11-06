namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The settings sent to the graph page. A value is null until someone sets it.
/// </summary>
public record SettingsResponse(DateTime? GraphStartAt, DateTime? GraphEndAt, int? ViewerCount);
