using AspireTestingDemo.Api.Infrastructure.Database.Entities;
using AspireTestingDemo.Infrastructure.Database;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AspireTestingDemo.Api.Apis;

public static class TodosApi
{
    public static RouteGroupBuilder MapTodoApi(this RouteGroupBuilder builder)
    {
        var group = builder.MapGroup("todos");
        
        group.MapGet("", GetTodos)
            .WithName(nameof(GetTodos))
            .WithSummary("Get todos")
            .WithDescription("Get all todos");

        group.MapGet("{id}", GetTodo)
            .WithName(nameof(GetTodo))
            .WithSummary("Get todo")
            .WithDescription("Get a todo by ID");

        group.MapPost("", CreateTodo)
            .WithName(nameof(CreateTodo))
            .WithSummary("Create todo")
            .WithDescription("Create a new todo");

        group.MapPost("{id}/complete", CompleteTodo)
            .WithName(nameof(CompleteTodo))
            .WithSummary("Complete todo")
            .WithDescription("Mark a todo as completed");
        
        return builder;
    }

    private static async Task<Ok<Todo[]>> GetTodos([FromServices] ApiContext apiContext)
    {
        var todos = await apiContext.Todos.ToArrayAsync();

        return TypedResults.Ok(todos);
    }

    private static async Task<Results<Ok<Todo>, NotFound>> GetTodo([FromServices] ApiContext apiContext, [FromRoute] int id)
    {
        var todo = await apiContext.Todos.FirstOrDefaultAsync(x => x.Id == id);
        
        if(todo is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(todo);
    }


    public record CreateTodoRequest([MaxLength(1024)] string Description);
    private static async Task<Results<Ok<int>, BadRequest>> CreateTodo([FromServices] ApiContext apiContext, [FromBody] CreateTodoRequest createTodo)
    {
        var todo = new Todo
        {
            Description = createTodo.Description,
            Completed = false
        };

        apiContext.Todos.Add(todo);

        await apiContext.SaveChangesAsync();

        return TypedResults.Ok(todo.Id);
    }

    private static async Task<Results<Ok, NotFound>> CompleteTodo([FromServices] ApiContext apiContext, [FromRoute] int id)
    {
        var todo = await apiContext.Todos.FirstOrDefaultAsync(x => x.Id == id);

        if(todo is null) 
        {
            return TypedResults.NotFound(); 
        }

        todo.Completed = true;

        await apiContext.SaveChangesAsync();

        return TypedResults.Ok();
    }

}
