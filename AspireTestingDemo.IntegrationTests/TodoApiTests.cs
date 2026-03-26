
using AspireTestingDemo.Api.Infrastructure.Database.Entities;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace AspireTestingDemo.IntegrationTests.Tests;

public class TodoApiTests(AspireTestFixture fixture) : IntegrationTestFixture(fixture)
{
    [Fact]
    public async ValueTask GetTodosReturnsEmptyWhenTableIsEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var result = await Fixture.ApiClient.GetFromJsonAsync<Todo[]>("/api/todos", cancellationToken);
        Assert.NotNull(result);
        Assert.Empty(result);
    }
}
