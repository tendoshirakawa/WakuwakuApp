using System.ComponentModel.DataAnnotations;
using System.Reflection;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

public class UpdateViewerCountRequestTests
{
    // 学習メモ: record の () に書いた属性はコンストラクタの引数に付くので、Validator.TryValidateObject では実行されない。
    // ASP.NET Core と同じ属性を、リフレクション(型の情報を実行時に読む仕組み)で取り出して確かめている。
    private static readonly RangeAttribute Range = typeof(UpdateViewerCountRequest)
        .GetConstructors()[0]
        .GetParameters()[0]
        .GetCustomAttribute<RangeAttribute>()!;

    [Theory]
    [InlineData(1)]
    [InlineData(1_000_000)]
    public void Values_at_the_limits_are_accepted(int viewerCount) => Assert.True(Range.IsValid(viewerCount));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1_000_001)]
    public void Values_outside_the_limits_are_rejected(int viewerCount) => Assert.False(Range.IsValid(viewerCount));
}
