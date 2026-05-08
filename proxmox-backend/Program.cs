using ProxmoxProvisioner.API.Extensions;
using ProxmoxProvisioner.API.Models;
using Sindika.AspNet.Connection.Postgresql;
using Sindika.AspNet.Storage.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddConfiguredControllers(builder.Configuration);
builder.Services.AddConfiguredSwagger();
builder.Services.AddPostgresql(builder.Configuration);
builder.Services.AddStorages(builder.Configuration);
builder.Services.Configure<ProxmoxSettings>(builder.Configuration.GetSection("Proxmox"));
builder.Services.Configure<PostgresManagementSettings>(builder.Configuration.GetSection("PostgresManagement"));
builder.Services.Configure<ReverseProxySettings>(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.Configure<WireGuardSettings>(builder.Configuration.GetSection("WireGuard"));
builder.Services.AddInfrastructure();
builder.Services.AddRepositories();
builder.Services.AddApplicationServices();
builder.Services.AddConfiguredAuthentication(builder.Configuration);
builder.Services.AddConfiguredRateLimiter();
builder.Services.AddConfiguredCors(builder.Configuration);

var app = builder.Build();
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();
await app.UseConfiguredDevelopmentToolsAsync();
app.UseConfiguredReverseProxy();
app.UseConfiguredSecurityHeaders();
app.UseConfiguredPipeline();

app.Run();
