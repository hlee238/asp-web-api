using WebApiDemo.Services;
using WebApiDemo.Models;
using UserManagementApi.Middlewares;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<UserRepository>();

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });


var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        var error = new ApiError("An unexpected error occurred", exception?.Message);
        await context.Response.WriteAsJsonAsync(error);
    });
});

app.UseMiddleware<RequestResponseLoggingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

app.MapGet("/", () => "Hello, World!");

app.MapGet("/users", (UserRepository repo) =>
{
    return repo.GetAll();
});

app.MapGet("/users/{id}", (int id, UserRepository repo) =>
{
    var user = repo.GetById(id);
    return user is not null ? Results.Ok(user) : Results.NotFound(new ApiError($"User with ID {id} not found"));
});

app.MapPost("/users", (User user, UserRepository repo) =>
{
    var createdUser = repo.Add(user);
    return Results.Created($"/users/{createdUser.Id}", createdUser);
});

app.MapPut("/users/{id}", (int id, User updatedUser, UserRepository repo) =>
{
    var success = repo.Update(id, updatedUser);
    return success ? Results.NoContent() : Results.NotFound(new ApiError($"User with ID {id} not found"));
});

app.MapDelete("/users/{id}", (int id, UserRepository repo) =>
{
    var success = repo.Delete(id);
    return success ? Results.NoContent() : Results.NotFound(new ApiError($"User with ID {id} not found"));
});


app.Run();
