using Aspire.Hosting;
using AspireTestingDemo.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace AspireTestingDemo.IntegrationTests;

public class AspireTestFixture : IAsyncLifetime
{
    private IDistributedApplicationTestingBuilder appHost = null!;
    private DistributedApplication app = null!;
    private IServiceScope scope = null!;

    public ApiContext DbContext { get; private set; } = null!;
    public HttpClient ApiClient { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await SetupAspireHost();
        OverrideAspireConfiguration();
        await StartAspireHost();

        async ValueTask SetupAspireHost()
        {
            appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AspireTestingDemo_AppHost>(cancellationToken);
            appHost.Services.AddLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Information);
                // Override the logging filters from the app's configuration
                logging.AddFilter(appHost.Environment.ApplicationName, LogLevel.Debug);
                logging.AddFilter("Aspire.", LogLevel.Debug);
                logging.AddXUnit();
            });

            appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
            {
                // Aspire template puts this in by default, but it's pretty annoying while debugging, so I disable it.
                //clientBuilder.AddStandardResilienceHandler();

                // optional: increase default http client timeout
                // if you hit a breakpoint in one of your applications during a test, the timeout can be pretty annoying.
                clientBuilder.ConfigureHttpClient(c => c.Timeout = TimeSpan.FromDays(10));
            });
        }

        void OverrideAspireConfiguration()
        {
            // overwrite the sql server resource to use transient storage so we don't trample on our persistent storage we use during regular application debugging outside of tests
            appHost.TryCreateResourceBuilder<SqlServerServerResource>("dbServer", out var dbServerBuilder);

            if (dbServerBuilder is null)
            {
                throw new Exception("Couldn't get sql server resource builder from app host!");
            }

            // get and remove the existing container mount annotation set up by AppHost.cs
            // if we don't do this, the annotation is duplicated and the first one wins
            var mountAnnotation = dbServerBuilder.Resource.Annotations.First(x => x.GetType() == typeof(ContainerMountAnnotation));
            dbServerBuilder.Resource.Annotations.Remove(mountAnnotation);

            // set up the annotation again, with our test-specific settings
            dbServerBuilder
                .WithDataVolume("api-test-container")
                .WithLifetime(ContainerLifetime.Session);

        }

        async ValueTask StartAspireHost()
        {
            app = await appHost.BuildAsync(cancellationToken).WaitAsync(TimeSpan.FromMinutes(1), cancellationToken);
            await app.StartAsync(cancellationToken).WaitAsync(TimeSpan.FromMinutes(1), cancellationToken);

            var resourceNotificationService = app.Services.GetRequiredService<ResourceNotificationService>();

            await resourceNotificationService.WaitForResourceHealthyAsync("api", cancellationToken)
                .WaitAsync(TimeSpan.FromMinutes(1), cancellationToken);

            ApiClient = app.CreateHttpClient("api");

            var dbConnectionString = await app.GetConnectionStringAsync("db", cancellationToken);
            var options = new DbContextOptionsBuilder<ApiContext>().UseSqlServer(dbConnectionString).Options;
            DbContext = new ApiContext(options);
        }
    }

    public async ValueTask DisposeAsync()
    {
        scope?.Dispose();

        if(DbContext is not null)
        {
            await DbContext.DisposeAsync();
        }
        
        if(app is not null)
        {
            await app.DisposeAsync();
        }

        if(appHost is not null)
        {
            await appHost.DisposeAsync();
        }
    }
}
