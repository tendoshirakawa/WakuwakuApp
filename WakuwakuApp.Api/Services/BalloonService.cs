using Microsoft.Extensions.Options;
using WakuwakuApp.Api.Models;
using WakuwakuApp.Api.Repositories;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// Works out the balloon from the total, so nothing about the balloon needs to be saved.
/// </summary>
// 学習メモ: 割り算の商が破裂した回数、余りが今の風船に入った回数になる。250回なら2回破裂して、今の風船は50。
// 状態を保存しないので、サーバーを再起動してもクリックの合計から同じ状態に戻せる。
public class BalloonService(
    IClickRepository clickRepository,
    IOptions<BalloonOptions> options) : IBalloonService
{
    public async Task<BalloonState> GetStateAsync(CancellationToken cancellationToken)
    {
        var total = await clickRepository.CountAsync(cancellationToken);
        var clicksPerBurst = options.Value.ClicksPerBurst;

        return new BalloonState(total, clicksPerBurst, total / clicksPerBurst, (int)(total % clicksPerBurst));
    }
}
