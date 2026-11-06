using WakuwakuApp.Api.Models;

namespace WakuwakuApp.Api.Repositories;

/// <summary>
/// Saves clicks. Other code uses this interface so it does not
/// depend on the database, and unit tests can replace it with a fake.
/// </summary>
// 学習メモ: インターフェースを挟む一番の理由は、テストで偽物に差し替えるため。
// ClickService が ClickRepository を直接使うと、Service のテストにも本物のDBが必要になる。
// テストでは、DBに保存せず受け取った Click を覚えておくだけの偽物を渡せば、DBなしで確かめられる。
// DBを変えるときも、別の実装クラスを作って Program.cs の登録を変えるだけで済み、Service は直さなくてよい。
public interface IClickRepository
{
    Task AddAsync(Click click, CancellationToken cancellationToken);
}
