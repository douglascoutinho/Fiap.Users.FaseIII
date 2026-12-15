using Fiap.Users.Api.Services.AzureQueue;
using Fiap.Users.Domain.Repositories;
using Fiap.Users.Domain.Services.Interface;
using Fiap.Users.Infra.NoSql;
using Fiap.Users.Infra.Repositories;

namespace Fiap.Users.Api.Services.IoC
{
	/// <summary>
	/// Classe de configuração de IoC
	/// </summary>
	public static class Configuration
	{
		/// <summary>
		/// Registrar as dependencias dentro do motor de IoC
		/// </summary>
		/// <param name="services"></param>
		/// <param name="configuration"></param>
		/// <returns></returns>
		public static IServiceCollection RegisterDependencies(this IServiceCollection services, IConfiguration configuration)
		{
      //Interfaces
      services.AddScoped<IGenerateToken, GenerateToken>();

      services.AddScoped<IQueueService, AzureQueueService>();

      // Repositórios
      services.AddScoped<IUsuarioRepository, UsuarioRepository>();

      // NoSQL (MongoDB): eventos/auditoria de usuários
      var mongoPadrao = new MongoSettings();
      var mongoSettings = new MongoSettings
      {
        ConnectionString = ValorOuPadrao(configuration["MongoDb:ConnectionString"], mongoPadrao.ConnectionString),
        Database = ValorOuPadrao(configuration["MongoDb:Database"], mongoPadrao.Database),
        EventosCollection = ValorOuPadrao(configuration["MongoDb:EventosCollection"], mongoPadrao.EventosCollection)
      };

      services.AddSingleton(mongoSettings);
      services.AddSingleton<MongoContext>();
      services.AddScoped<IEventoUsuarioRepository, EventoUsuarioRepository>();

      // Domain Services			
      services.AddScoped<Domain.Services.UsuarioService>();
      services.AddScoped<Domain.Services.AuthService>();
      services.AddScoped<Domain.Services.EventoUsuarioService>();

      return services;
		}

		private static string ValorOuPadrao(string? valor, string padrao) =>
			string.IsNullOrWhiteSpace(valor) ? padrao : valor.Trim();
	}
}
