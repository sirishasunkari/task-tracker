using Microsoft.AspNetCore.Mvc;

namespace TaskTracker.Controllers;

/// <summary>Root endpoint used as a simple "is the app up?" check.</summary>
[ApiController]
public sealed class HomeController : ControllerBase
{
    /// <summary><c>GET /</c>: 200 with a plain-text message.</summary>
    [HttpGet("/")]
    public string Get() => "New Task Tracker API is running.";
}
