namespace WakuwakuApp.Api.Services;

/// <summary>
/// The business rules for clicks. The controller calls this interface
/// so that it only needs to handle HTTP.
/// </summary>
// 学習メモ: これはクラスではなくインターフェース。「このメソッドを持つこと」という約束だけを書き、処理は何も実装しない。
// new IClickService() のようにオブジェクトは作れない。実際の処理は ClickService.cs にある。
// 実装が1つなので、この小さなアプリでは効果はまだ小さい。層の形をそろえるために入れている。
public interface IClickService
{
    // 学習メモ: 決めているのはメソッド名、受け取るもの、返すものの3つだけ。{ } の処理本体がなく ; で終わる。
    Task RecordAsync(int sessionId, Guid clientId, CancellationToken cancellationToken);
}
