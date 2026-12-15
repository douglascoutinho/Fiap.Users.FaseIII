using Azure.Storage.Queues;
using Fiap.Users.Domain.Services.Interface;
using System.Text.Json;

namespace Fiap.Users.Api.Services.AzureQueue
{
  /// <summary>
  /// Publica mensagens no Azure Storage Queue. Substitui o antigo PublishService (RabbitMQ).
  /// </summary>
  public class AzureQueueService : IQueueService
  {
    // Sem configuração, usa o emulador local (Azurite), assim como o RabbitMQ antigo caía em "localhost".
    private const string ConnectionStringPadrao = "UseDevelopmentStorage=true";

    private readonly QueueServiceClient _client;
    private readonly ILogger<AzureQueueService> _logger;

    public AzureQueueService(IConfiguration configuration, ILogger<AzureQueueService> logger)
    {
      var connectionString = configuration["AzureStorage:ConnectionString"];

      if (string.IsNullOrWhiteSpace(connectionString))
        connectionString = ConnectionStringPadrao;

      _client = new QueueServiceClient(connectionString);
      _logger = logger;
    }

    /// <summary>
    /// Envia a mensagem (serializada em JSON, texto puro)
    /// </summary>
    public async Task SendMessageAsync<T>(string targetQueue, T messageObject)
    {
      try
      {
        var queue = _client.GetQueueClient(targetQueue);

        await queue.CreateIfNotExistsAsync();

        await queue.SendMessageAsync(JsonSerializer.Serialize(messageObject));
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Falha ao enviar mensagem para a fila {Queue}.", targetQueue);
      }
    }
  }
}
