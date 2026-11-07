using System.ComponentModel.DataAnnotations;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

public class RecordClickRequestTests
{
    private static bool IsValid(Guid? clientId) =>
        !new RecordClickRequest(clientId).Validate(new ValidationContext(new object())).Any();

    [Fact]
    public void A_random_client_id_is_accepted() => Assert.True(IsValid(Guid.NewGuid()));

    [Fact]
    public void An_all_zero_client_id_is_rejected() => Assert.False(IsValid(Guid.Empty));
}
