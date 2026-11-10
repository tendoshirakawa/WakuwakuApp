namespace WakuwakuApp.Api.Models;

/// <summary>
/// A graph range that someone has just saved, sent to every open page. The times are in UTC.
/// </summary>
public record GraphRange(DateTime StartAt, DateTime EndAt);
