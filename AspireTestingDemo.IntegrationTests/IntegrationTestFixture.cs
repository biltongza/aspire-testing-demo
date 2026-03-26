using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AspireTestingDemo.IntegrationTests;

[CollectionDefinition(DisableParallelization = true)] // disable parallelization so tests don't interfere with each other
public class IntegrationTestFixture : IClassFixture<AspireTestFixture>, IAsyncLifetime
{
    public AspireTestFixture Fixture { get; }
    public IntegrationTestFixture(AspireTestFixture fixture)
    {
        Fixture = fixture;
    }

    public async ValueTask InitializeAsync()
    {
        await CleanupDb();
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }

    private async ValueTask CleanupDb()
    {
        var context = Fixture.DbContext;

        var tableNames = context.Model.GetEntityTypes()
            .Select(t => t.GetTableName())
            .Distinct()
            .ToList();

        foreach (var tableName in tableNames)
        {
            var cmd = $"ALTER TABLE [{tableName}] NOCHECK CONSTRAINT ALL;";
            context.Database.ExecuteSqlRaw(cmd);
        }

        foreach (var tableName in tableNames)
        {
            var cmd = $"DELETE [{tableName}];";
            context.Database.ExecuteSqlRaw(cmd);
        }

        foreach (var tableName in tableNames)
        {
            var cmd = $"ALTER TABLE [{tableName}] CHECK CONSTRAINT ALL;";
            context.Database.ExecuteSqlRaw(cmd);
        }

        await context.SaveChangesAsync();
    }
}
