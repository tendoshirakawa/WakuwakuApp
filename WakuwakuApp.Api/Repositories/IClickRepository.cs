using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// Saves clicks and reads the counts for the graph. Other code uses this interface so it does not
/// depend on the database, and unit tests can replace it with a fake.
/// </summary>
// 学習メモ: インターフェースを挟む一番の理由は、テストで偽物に差し替えるため。
// ClickService が ClickRepository を直接使うと、Service のテストにも本物のDBが必要になる。
// テストでは、DBに保存せず受け取った Click を覚えておくだけの偽物を渡せば、DBなしで確かめられる。
// DBを変えるときも、別の実装クラスを作って Program.cs の登録を変えるだけで済み、Service は直さなくてよい。
public interface IClickRepository
{
    Task AddAsync(Click click, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the number of clicks saved so far.
    /// </summary>
    Task<long> CountAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the number of clicks in each minute from "from" up to, but not including, "to".
    /// Minutes with no clicks are not returned. "from" must be on a whole minute.
    /// </summary>
    Task<IReadOnlyList<MinuteOffsetCount>> GetCountsPerMinuteAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken);
}
