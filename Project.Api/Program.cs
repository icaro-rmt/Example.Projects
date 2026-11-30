using Project.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddExampleApi(builder.Configuration);

var app = builder.Build();
app.UseExampleApi();
app.Run();
