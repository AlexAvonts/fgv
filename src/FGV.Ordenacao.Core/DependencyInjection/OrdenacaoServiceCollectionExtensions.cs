using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.Sorting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FGV.Ordenacao.Core.DependencyInjection;

/// <summary>
/// Registro do serviço de ordenação no contêiner de injeção de dependência.
/// </summary>
/// <remarks>
/// Decisão de implementação: a composição fica numa extensão publicada pela própria
/// biblioteca, e não espalhada na aplicação que a consome. Quem usa o serviço escreve uma
/// linha e permanece alheio aos tipos concretos — se a fábrica ou o provedor de critérios
/// forem substituídos, nenhum consumidor é afetado.
/// </remarks>
public static class OrdenacaoServiceCollectionExtensions
{
    /// <summary>
    /// Registra o serviço de ordenação e suas dependências, vinculando os critérios à seção
    /// <see cref="SortingOptions.SectionName"/> da configuração informada.
    /// </summary>
    /// <param name="services">Coleção de serviços da aplicação.</param>
    /// <param name="configuration">Configuração da aplicação.</param>
    /// <returns>A própria coleção, permitindo encadeamento.</returns>
    public static IServiceCollection AddBooksOrdering(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<SortingOptions>(configuration.GetSection(SortingOptions.SectionName));

        // Singleton: as três implementações são imutáveis após a construção e, por isso,
        // seguras para uso concorrente. Resolver o serviço uma única vez também garante que
        // a validação da configuração ocorra uma vez só, na inicialização.
        services.AddSingleton<ISortCriteriaProvider, OptionsSortCriteriaProvider>();
        services.AddSingleton<IBookComparerFactory, BookComparerFactory>();
        services.AddSingleton<IBooksOrderer, BooksOrderer>();

        return services;
    }
}
