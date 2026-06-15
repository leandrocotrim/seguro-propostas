using ContratacaoService.Application.UseCases;
using ContratacaoService.Domain.Ports;
using ContratacaoService.Infrastructure.HttpClients;
using ContratacaoService.Infrastructure.Messaging;
using ContratacaoService.Infrastructure.Persistence;
using ContratacaoService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ContratacaoDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient<IPropostaServiceClient, PropostaServiceHttpClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["PropostaService:BaseUrl"]!);
});

builder.Services.AddScoped<IContratacaoRepository, ContratacaoRepository>();
builder.Services.AddSingleton<IEventoContratacaoPublisher, KafkaEventoContratacaoPublisher>();
builder.Services.AddScoped<ContratarPropostaUseCase>();
builder.Services.AddScoped<ObterContratacaoPorPropostaUseCase>();

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ContratacaoDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
