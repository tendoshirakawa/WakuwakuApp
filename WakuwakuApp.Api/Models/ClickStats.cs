namespace WakuwakuApp.Api.Models;

/// <summary>
/// The number of clicks in one minute. MinuteOffset is the number of minutes after the start of the range.
/// </summary>
public record MinuteOffsetCount(int MinuteOffset, int Count);

/// <summary>
/// The clicks in one minute of the graph. This is one bar.
/// Cumulative is the total from the start of the range up to and including this minute.
/// SegmentId is the session that the minute belongs to. It is null if no session covers the minute.
/// </summary>
public record MinuteClicks(DateTime Minute, int Count, int Cumulative, int? SegmentId);

/// <summary>
/// The data for the graph. From is included and To is not.
/// ClicksPerViewer is the total for the range divided by the viewers. It is null if the viewers are not set.
/// </summary>
// 学習メモ: これは DB のテーブルではなく、計算した結果を入れる型。テーブルと違って中身を画面に見せる前提なので、そのまま JSON で返す。
public record ClickStats(DateTime From, DateTime To, IReadOnlyList<MinuteClicks> Minutes, double? ClicksPerViewer);
