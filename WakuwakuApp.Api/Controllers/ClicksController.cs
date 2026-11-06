using Microsoft.AspNetCore.Mvc;
using WakuwakuApp.Api.Contracts;
using WakuwakuApp.Api.Services;

namespace WakuwakuApp.Api.Controllers;

/// <summary>
/// The HTTP endpoint for clicks. Business rules belong in the service.
/// [ApiController] returns 400 automatically when the request is invalid.
/// </summary>
[ApiController]
[Route("api/sessions/{sessionId:int}/clicks")]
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
    [HttpPost]
    public async Task<IActionResult> Create(
        int sessionId,
        RecordClickRequest request,
        CancellationToken cancellationToken)
    {
        // [Required] has already rejected a missing ClientId, so Value is safe here.
        // 学習メモ: RecordAsync で F12 を押すと IClickService に、Ctrl+F12 を押すと実装の ClickService に移動する。
        // 行きは Controller → Service → Repository、帰りは逆の順で呼び出し元に戻る。
        // Service は Task をそのまま返すので、保存の完了を待っているのはこの await。
        await clickService.RecordAsync(sessionId, request.ClientId!.Value, cancellationToken);
        return NoContent();
    }
}
