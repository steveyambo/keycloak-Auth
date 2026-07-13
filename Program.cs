using GameStore.Api.Endpoints;
using GameStore.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

builder.AddGameStoreDb();

builder.Services.AddAuthentication()
                .AddJwtBearer(options =>
                {
                    // for production make sure to use an https location
                    options.Authority = "http://localhost:8080/realms/gamestore";
                    options.Audience = "gamestore-api";
                    options.RequireHttpsMetadata = false;

                });

builder.Services.AddAuthorizationBuilder();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGamesEndpoints();
app.MapGenresEnpoints();

app.MigrateDb();

await app.RunAsync();
