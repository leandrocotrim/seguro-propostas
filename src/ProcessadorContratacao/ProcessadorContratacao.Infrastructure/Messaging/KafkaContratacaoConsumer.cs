using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProcessadorContratacao.Application.DTOs;
using ProcessadorContratacao.Application.Ports;
using System.Text.Json;

namespace ProcessadorContratacao.Infrastructure.Messaging;

// Adapter do port IContratacaoMensagemConsumer — implementa o transporte via Kafka
public class KafkaContratacaoConsumer : IContratacaoMensagemConsumer
{
    private readonly IConsumer<Ignore, string> _consumer;
    private readonly ILogger<KafkaContratacaoConsumer> _logger;
    private ConsumeResult<Ignore, string>? _ultimoResultado;

    public KafkaContratacaoConsumer(IConfiguration configuration, ILogger<KafkaContratacaoConsumer> logger)
    {
        _logger = logger;

        var topico = configuration["Kafka:Topico"] ?? throw new InvalidOperationException("Kafka:Topico não configurado.");
        var groupId = configuration["Kafka:GroupId"] ?? throw new InvalidOperationException("Kafka:GroupId não configurado.");

        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        _consumer = new ConsumerBuilder<Ignore, string>(config).Build();
        _consumer.Subscribe(topico);

        _logger.LogInformation(
            "Consumer Kafka inscrito | Tópico: {Topico} | GroupId: {GroupId} | Servers: {Servers}",
            topico, groupId, configuration["Kafka:BootstrapServers"]);
    }

    public ContratacaoMensagemDto? Consumir(CancellationToken cancellationToken)
    {
        _ultimoResultado = _consumer.Consume(cancellationToken);

        if (_ultimoResultado?.Message?.Value is null)
        {
            return null;
        }

        _logger.LogInformation(
            "Mensagem recebida | Tópico: {Topico} | Partição: {Particao} | Offset: {Offset} | Valor: {Valor}",
            _ultimoResultado.Topic,
            _ultimoResultado.Partition.Value,
            _ultimoResultado.Offset.Value,
            _ultimoResultado.Message.Value);

        return JsonSerializer.Deserialize<ContratacaoMensagemDto>(_ultimoResultado.Message.Value);
    }

    public void Confirmar()
    {
        if (_ultimoResultado is null)
        {
            return;
        }

        _consumer.Commit(_ultimoResultado);

        _logger.LogInformation(
            "Offset confirmado (commit manual) | Partição: {Particao} | Offset: {Offset}",
            _ultimoResultado.Partition.Value,
            _ultimoResultado.Offset.Value);
    }

    public void Dispose()
    {
        _consumer.Close();
        _consumer.Dispose();
        GC.SuppressFinalize(this);
    }
}
