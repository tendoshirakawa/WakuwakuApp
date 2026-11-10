using System.Globalization;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

// 学習メモ: テストクラスは「テストしたいクラス名 + Tests」にする習慣がある。
// public にしないと xUnit がテストを見つけられない。
// 学習メモ: テスト1件が確かめるのは、メソッド1つではなく「この入力のときは、こう動く」という振る舞い1つ。だから1つのメソッドにテストが何件もある。
// これは1つのメソッドだけを、DB を使わずに確かめる単体テスト。ほかに、本物の DB を使う結合テスト(RepositoryTests)と、
// アプリを丸ごと起動して HTTP で呼ぶテスト(ApiContractTests、ClickRateLimitTests)がある。単体テストは速く、失敗した場所がすぐ分かるので一番多く書く。
public class AllowedTimesTests
{
    // 1. [Fact]: 入力が1つに決まっているテスト
    // 学習メモ: [Fact] を付けたメソッドが1件のテストになる。引数は取れない。
    // 名前は「何が起きるべきか」を文で書くと、失敗したときに一覧を見るだけで意味が分かる。
    [Fact]
    public void A_time_in_2026_is_accepted()
    {
        // Arrange(準備): テストに使う値を作る
        var time = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);

        // Act(実行): テストしたいメソッドを1回だけ呼ぶ
        var result = AllowedTimes.Contains(time);

        // Assert(確認): 結果が期待どおりか確かめる。違えばここでテストが失敗する
        Assert.True(result);
    }

    [Fact]
    public void A_time_before_2000_is_rejected()
    {
        var time = new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero);

        var result = AllowedTimes.Contains(time);

        Assert.False(result);
    }

    // 2. [Theory]: 同じ確認を、入力だけ変えて何回も行うテスト
    // 学習メモ: [InlineData] 1行ごとに1件のテストとして実行される。ここでは5件。
    // 属性の引数には定数しか書けないので、DateTimeOffset は直接書けない。文字列で渡してメソッド内で変換する。
    // 境界(ちょうど Min、ちょうど Max、その1秒前)を狙うのがコツ。バグは >= と > の書き間違いのような境目に出やすい。
    // 学習メモ: InlineData の値は、名前ではなく書いた順番で引数に入る。1番目の文字列が text に、2番目の true/false が expected に入る。
    // xUnit はこのメソッドを InlineData の行の数だけ呼ぶ。Times_at_the_edges("2000-01-01T00:00:00+00:00", true) を5回、値を変えて書いたのと同じ。
    // 値の数や型が引数と合わないと、テストは実行されずにエラーになる。
    [Theory]
    [InlineData("2000-01-01T00:00:00+00:00", true)]  // Min ちょうどは含む(>=)
    [InlineData("1999-12-31T23:59:59+00:00", false)] // Min の1秒前
    [InlineData("2099-12-31T23:59:59+00:00", true)]  // Max の1秒前
    [InlineData("2100-01-01T00:00:00+00:00", false)] // Max ちょうどは含まない(<)
    [InlineData("2100-01-01T08:59:59+09:00", true)]  // 日本時間。年は 2100 だが、UTC では 2099-12-31T23:59:59 なので含む
    public void Times_at_the_edges(string text, bool expected)
    {
        var time = DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

        var result = AllowedTimes.Contains(time);

        // 学習メモ: Assert.Equal(期待値, 実際の値) の順で書く。逆にすると、失敗メッセージの Expected と Actual が入れ替わって読みにくい。
        Assert.Equal(expected, result);
    }

    // 学習メモ: 範囲から大きく外れた値の確認。+8:03 のような半端な時差や、3桁の年も読み取れる。
    // ただし Contains の < を <= に書き間違えても、この2件は失敗しない。バグを見つける力は、上の境目のテストのほうが強い。
    [Theory]
    [InlineData("4567-05-09T12:34:56+8:03",false)]
    [InlineData("123-10-18T23:58:56+12:45", false)]
    public void RandomTimes(string text,bool expected)
    {
        var time = DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

        var result = AllowedTimes.Contains(time);

        Assert.Equal(expected, result);
    }
}
