using Confluent.Kafka;
using ContratacaoService.Domain.Events;
using ContratacaoService.Domain.Ports;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace ContratacaoService.Infrastructure.Messaging;

public class KafkaEventoContratacaoPublisher : IEventoContratacaoPublisher, IDisposable
{
    private readonly IProducer<Null, string> _producer;
    private readonly string _topico;

    public KafkaEventoContratacaoPublisher(IConfiguration configuration)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
        };
        _producer = new ProducerBuilder<Null, string>(config).Build();
        _topico = configuration["Kafka:Topico"]!;
    }

    public async Task PublicarAsync(ContratacaoEfetivadaEvento evento)
    {
        var json = JsonSerializer.Serialize(evento);
        await _producer.ProduceAsync(_topico, new Message<Null, string> { Value = json });
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
