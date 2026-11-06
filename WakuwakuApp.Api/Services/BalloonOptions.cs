using System.ComponentModel.DataAnnotations;

namespace WakuwakuApp.Api.Services;

/// <summary>
/// The "Balloon" section of appsettings.json.
/// </summary>
// 学習メモ: オプションパターン。設定ファイルの値をクラスとして受け取る。コードを変えずに回数を変えられるが、反映には再起動が必要。
// 破裂回数は合計から毎回計算するので、回数を変えると過去の分の破裂回数も変わる。
public class BalloonOptions
{
    public const string SectionName = "Balloon";

    // The balloon pops each time the total reaches a multiple of this number.
    [Range(1, 1_000_000)]
    public int ClicksPerBurst { get; set; } = 100;
}
