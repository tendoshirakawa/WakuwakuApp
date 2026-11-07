namespace WakuwakuApp.Api.Models;

/// <summary>
/// One session of the event, defined by its start time and, if set, its end time. The number of sessions is fixed.
/// </summary>
// 学習メモ: クリックはこの表を参照しない(ADR-0005)。どのセッションのクリックかは、時刻がこの範囲に入るかで決まる。
// 時刻をあとから直しても、クリックのデータを書き換えなくて済む。
public class Segment
{
    public int Id { get; set; }
    public required string Name { get; set; }

    // The color on the graph, such as "#f6c945".
    public required string Color { get; set; }

    // All times are in UTC. Both are null until someone sets them.
    // The end can stay null: the session then lasts until the next session starts.
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
}
