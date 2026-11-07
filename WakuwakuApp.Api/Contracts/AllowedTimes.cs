namespace WakuwakuApp.Api.Contracts;

/// <summary>
/// The times that the API accepts. The app is for one event, so a time far in the past or future is a mistake.
/// </summary>
// 学習メモ: 9999-12-31 のような値を保存すると、グラフを作るときに分を足した結果が DateTime の上限を超え、/api/stats が 500 になっていた。
// 保存する前に入口(Contract)で止めれば、壊れた値が DB に入らない。一度入ると、直すまで毎回エラーになるので、入口で止める方が安全。
public static class AllowedTimes
{
    public static readonly DateTimeOffset Min = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // Max itself is not accepted, for an end time too, so 2100-01-01T00:00Z is rejected.
    public static readonly DateTimeOffset Max = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public const string Message = "Times must be from the year 2000 to 2099 (UTC).";

    // 学習メモ: DateTimeOffset どうしの比較は、時差を除いた同じ瞬間かどうかで比べる。+09:00 の時刻もそのまま比べられる。
    public static bool Contains(DateTimeOffset time) => time >= Min && time < Max;
}
