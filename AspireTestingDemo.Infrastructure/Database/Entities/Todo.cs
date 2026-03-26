namespace AspireTestingDemo.Api.Infrastructure.Database.Entities;

public class Todo
{
    public bool Completed { get; set; }
    public int Id { get; set; }
    public required string Description { get; set; }
}
