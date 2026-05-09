using Wex.Cards.Migrator;
using Wex.Cards.Domain.Ioc;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddCardDomain(builder.Configuration);
builder.Services.AddSingleton<ICardSeedDataService, CardSeedDataService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
