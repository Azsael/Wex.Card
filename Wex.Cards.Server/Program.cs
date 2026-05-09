using Wex.Cards.Currencies.Ioc;
using Wex.Cards.Domain.Ioc;
using Wex.Cards.Transactions.Ioc;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddCardDomain(builder.Configuration);
builder.Services.AddCardCurrencies(builder.Configuration);
builder.Services.AddCardTransactions();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.MapDefaultEndpoints();

app.UseFileServer();

app.Run();
