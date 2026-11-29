var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () =>
{
    var message = "New Task Tracker API is running.";
    return message;
});

app.Run();
