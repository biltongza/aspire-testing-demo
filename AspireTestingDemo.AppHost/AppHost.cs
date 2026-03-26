var builder = DistributedApplication.CreateBuilder(args);

var dbServer = builder.AddAzureSqlServer("dbserver")                // configure the database server
    .RunAsContainer(config =>                                       // tell aspire we want to run the DB locally as a docker container
        config
        .WithDataVolume()                                           // give the container a data volume
        .WithLifetime(ContainerLifetime.Persistent));               // indicate that we want the server to continue running after our application exits (this helps startup time after the initial cold start)

var db = dbServer
    .AddDatabase("db");                                             // add a database to our server

var api = builder.AddProject<Projects.AspireTestingDemo_Api>("api") // add our API to the orchestration
    .WithHttpHealthCheck("/health")                                 // add the default health check
    .WithReference(db)                                              // indicate that our API depends on our DB
    .WaitFor(db);

await builder.Build().RunAsync();
