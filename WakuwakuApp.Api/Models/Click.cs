namespace WakuwakuApp.Api.Models;

/// <summary>
/// One press of the Wakuwaku button.
/// </summary>
// 学習メモ: クリックにセッションの ID を持たせない。区間は「開始と終了の時刻」で決めるので、時刻があれば集計できる(ADR-0005)。
// 区間の時刻をあとから直しても、クリックのデータを書き換えなくて済む。
public class Click
{
    // long instead of int so that IDs never run out as clicks build up.
    public long Id { get; set; }

    // Identifies the browser that sent the click. It is not a user account.
    public Guid ClientId { get; set; }

    // The server time of the click, in UTC.
    // The server sets this value so that a wrong clock on a phone cannot affect the graph.
    public DateTime ClickedAt { get; set; }
}
