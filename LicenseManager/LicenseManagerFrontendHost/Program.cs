var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Angular SPA fallback for deep links and browser refreshes.
app.MapFallbackToFile("index.html");

app.Run();
