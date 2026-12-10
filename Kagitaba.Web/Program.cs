using Kagitaba.Application.Services;
using Kagitaba.Domain.Interfaces;
using Kagitaba.Infrastructure.Persistence;
using Kagitaba.Infrastructure.Security;
using Kagitaba.Web;
using Kagitaba.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddMudServices();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<VaultSessionState>();

var supabaseUrl = builder.Configuration["Supabase:Url"] ?? throw new InvalidOperationException("Supabase:Url fehlt.");
var supabaseAnonKey = builder.Configuration["Supabase:AnonKey"] ?? throw new InvalidOperationException("Supabase:AnonKey fehlt.");

// Clean Architecture DI-Registrierung (WebCrypto-Turbo im Browser aktiv)
builder.Services.AddScoped<ICryptoService, WebCryptoService>();
builder.Services.AddSingleton<IPasswordGenerator, CryptoPasswordGenerator>();
builder.Services.AddScoped(sp => new SupabaseVaultRepository(sp.GetRequiredService<HttpClient>(), supabaseUrl, supabaseAnonKey));
builder.Services.AddScoped<IVaultRepository>(sp => sp.GetRequiredService<SupabaseVaultRepository>());
builder.Services.AddScoped(sp => new SupabaseAuthService(
    sp.GetRequiredService<HttpClient>(),
    supabaseUrl,
    supabaseAnonKey,
    sp.GetRequiredService<ICryptoService>(),
    sp.GetRequiredService<SupabaseVaultRepository>()));
builder.Services.AddScoped<VaultService>();

await builder.Build().RunAsync();