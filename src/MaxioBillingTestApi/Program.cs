using MaxioBillingTestApi;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Services;
using Microsoft.eShopWeb.Infrastructure.Logging;
using Microsoft.eShopWeb.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Satisfies IMeteredComponentValidator's (singleton) constructor dependency and
// ISubscriptionService's IPublisher dependency, both pulled in transitively by
// AddMaxioSubscriptionServices below - neither is exercised by MaxioBillingController
// (which only depends on IBillingClient directly), but both must resolve for the
// container to build successfully.
builder.Services.AddSingleton(typeof(IAppLogger<>), typeof(LoggerAdapter<>));
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SubscriptionService).Assembly));

// The repo's own Maxio DI wiring, called exactly as defined - this is what resolves
// MaxioBillingClient's outbound BaseAddress from Maxio:BaseUrl (the mock server) and
// sets up its Basic-auth header.
builder.Services.AddMaxioSubscriptionServices(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<MaxioExceptionHandlingMiddleware>();
app.MapControllers();

app.Run();
