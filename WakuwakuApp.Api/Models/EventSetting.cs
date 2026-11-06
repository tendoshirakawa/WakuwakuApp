namespace WakuwakuApp.Api.Models;

/// <summary>
/// Settings for the event. The table always has exactly one row.
/// </summary>
// 学習メモ: 1行だけのテーブルにしている。設定は1イベントに1組で、クリックのように増えていかないから。
public class EventSetting
{
    // The Id of the only row.
    public const int SingleRowId = 1;

    public int Id { get; set; }

    // The time range shown on the graph, in UTC. Null until someone sets it.
    public DateTime? GraphStartAt { get; set; }
    public DateTime? GraphEndAt { get; set; }

    // The number of people watching, entered by hand. Null until someone sets it.
    public int? ViewerCount { get; set; }
}
