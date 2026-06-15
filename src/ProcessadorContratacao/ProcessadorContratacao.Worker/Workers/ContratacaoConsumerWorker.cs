using ProcessadorContratacao.Application.Ports;
using ProcessadorContratacao.Application.UseCases;

namespace ProcessadorContratacao.Worker.Workers;

public class ContratacaoConsumerWorker(
    IContratacaoMensagemConsumer consumer,
    IServiceScopeFactory scopeFactory,
    ILogger<ContratacaoConsumerWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker de processamento de contratações iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var mensagem = consumer.Consumir(stoppingToken);

                if (mensagem is null)
                {
                    continue;
                }

                logger.LogInformation(
                    "Despachando para use case | ContratacaoId: {ContratacaoId} | PropostaId: {PropostaId} | DataContratacao: {DataContratacao}",
                    mensagem.Id, mensagem.PropostaId, mensagem.DataContratacao);

                using var scope = scopeFactory.CreateScope();
                var useCase = scope.ServiceProvider.GetRequiredService<ProcessarContratacaoUseCase>();
                await useCase.ExecutarAsync(mensagem);

                consumer.Confirmar();

                logger.LogInformation(
                    "Ciclo completo | ContratacaoId: {ContratacaoId} processada e offset confirmado.",
                    mensagem.Id);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Erro ao processar mensagem do Kafka. Aguardando {Segundos}s antes de tentar novamente.",
                    5);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        logger.LogInformation("Worker de processamento de contratações encerrado.");
    }
}
