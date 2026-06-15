using Microsoft.EntityFrameworkCore;
using ProcessadorContratacao.Application.Ports;
using ProcessadorContratacao.Application.UseCases;
using ProcessadorContratacao.Domain.Ports;
using ProcessadorContratacao.Infrastructure.Fakes;
using ProcessadorContratacao.Infrastructure.Messaging;
using ProcessadorContratacao.Infrastructure.Persistence;
using ProcessadorContratacao.Infrastructure.Persistence.Repositories;
using ProcessadorContratacao.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<ProcessadorDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Ports de saída (driven) — adapters de infraestrutura
builder.Services.AddScoped<IRegistroContratacaoRepository, RegistroContratacaoRepository>();
builder.Services.AddScoped<IApoliceService, ApoliceServiceFake>();
builder.Services.AddScoped<INotificacaoSeguradoService, NotificacaoSeguradoServiceFake>();

// Use case
builder.Services.AddScoped<ProcessarContratacaoUseCase>();

// Port de entrada (driving) — adapter Kafka como Singleton (conexão persistente)
builder.Services.AddSingleton<IContratacaoMensagemConsumer, KafkaContratacaoConsumer>();

builder.Services.AddHostedService<ContratacaoConsumerWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProcessadorDbContext>();
    db.Database.Migrate();
}

host.Run();
