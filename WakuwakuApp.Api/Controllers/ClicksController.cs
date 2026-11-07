using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WakuwakuApp.Api.Contracts;
using WakuwakuApp.Api.RateLimiting;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoint for clicks. Business rules belong in the service.
/// [ApiController] returns 400 automatically when the request is invalid.
/// </summary>
[ApiController]
[Route("api/clicks")]
// 学習メモ: clickService の変数の型は IClickService だが、指している中身は本物の ClickService。
// 変数の型はコンパイル時に呼べるメソッドを決め、中身のオブジェクトが実行時に動く処理を決める(ポリモーフィズム)。
// 中身は Program.cs の登録をもとに、ASP.NET Core が Controller を作るときに渡す(DI)。
public class ClicksController(IClickService clickService) : ControllerBase
{
    /// <summary>
    /// Records one click and returns 204, because the browser needs no data back.
    /// </summary>
    // 学習メモ: app.js の fetch が Controller を直接呼ぶわけではない。
    // ASP.NET Core が URL と POST を見て、[Route] と [HttpPost] が一致するこのメソッドを選ぶ。
    // 学習メモ: [EnableRateLimiting] で、Program.cs の UseRateLimiter が数える対象をこのメソッドだけにしている。
    // 制限を超えたリクエストは、ここに来る前に 429 で返されるので、DB に届かない。
    // [RequestSizeLimit] は本文の大きさの上限。ClientId だけなら 100 バイトほどなので、大きな本文を読み込む前に 413 で断る。
    [HttpPost]
    [EnableRateLimiting(ClickRateLimit.PolicyName)]
    [RequestSizeLimit(1_024)]
    public async Task<IActionResult> Create(
        RecordClickRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] has already rejected a missing ClientId, so Value is safe here.
        // 学習メモ: RecordAsync で F12 を押すと IClickService に、Ctrl+F12 を押すと実装の ClickService に移動する。
        // 行きは Controller → Service → Repository、帰りは逆の順で呼び出し元に戻る。
        // Service の処理全体(保存と印を付けるところまで)の完了を待っているのはこの await。
        await clickService.RecordAsync(request.ClientId!.Value, cancellationToken);
        return NoContent();
    }
}
