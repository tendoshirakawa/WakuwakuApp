namespace WakuwakuApp.Api.Services;

/// <summary>
/// A flag shared by all requests. It is safe to use from many threads at once.
/// </summary>
// 学習メモ: 複数のリクエストが同時にこのフラグを触る。Interlocked.Exchange は「読む」と「書く」を割り込まれずに1回で行う。
// 普通に読んでから書くと、その間に立ったフラグを消してしまい、クリックの通知が漏れることがある。
public class ClickChangeTracker : IClickChangeTracker
{
    private int hasChanges;

    public void MarkChanged()
    {
        Interlocked.Exchange(ref hasChanges, 1);
    }

    public bool TakeChanges()
    {
        return Interlocked.Exchange(ref hasChanges, 0) == 1;
    }
}
