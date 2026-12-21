using FGV.Ordenacao.Core.Sorting;
using Microsoft.Extensions.Options;

namespace FGV.Ordenacao.Core.Configuration;

/// <summary>
/// Provedor de critérios baseado no Options Pattern do .NET: lê a seção
/// <see cref="SortingOptions.SectionName"/> e a converte em critérios de domínio validados.
/// </summary>
/// <remarks>
/// Decisão de implementação — por que o Options Pattern. É a forma padrão de consumir
/// configuração no .NET e atende diretamente à instrução de "usar instalações de pacote .Net
/// padrão sempre que possível". O serviço herda, sem código adicional, a cadeia de provedores
/// do host: <c>appsettings.json</c>, arquivos por ambiente, variáveis de ambiente e
/// argumentos de linha de comando. Alternativas consideradas: ler o arquivo JSON diretamente
/// (reimplementaria o que a plataforma já oferece) e usar o antigo <c>App.config</c>
/// (sintaxe XML mais pobre para listas e sem suporte a sobreposição por ambiente).
/// </remarks>
public sealed class OptionsSortCriteriaProvider : ISortCriteriaProvider
{
    private readonly IReadOnlyList<SortCriterion> _criteria;

    /// <summary>
    /// Inicializa o provedor a partir das opções vinculadas ao arquivo de configuração.
    /// </summary>
    /// <param name="options">Opções de ordenação já vinculadas pela infraestrutura do .NET.</param>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando a seção contém um critério sem atributo ou com direção desconhecida.
    /// </exception>
    public OptionsSortCriteriaProvider(IOptions<SortingOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        SortingOptions value = options.Value ?? new SortingOptions();

        _criteria = (value.Criteria ?? new List<SortCriterionOptions>())
            .Select(ToCriterion)
            .ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<SortCriterion> GetCriteria() => _criteria;

    private static SortCriterion ToCriterion(SortCriterionOptions options)
    {
        if (options is null)
        {
            throw new OrdenacaoException(
                $"A seção '{SortingOptions.SectionName}' contém um critério de ordenação vazio.");
        }

        return new SortCriterion(options.Attribute, ParseDirection(options.Attribute, options.Direction));
    }

    /// <summary>
    /// Converte o texto da direção em <see cref="SortDirection"/>.
    /// </summary>
    /// <remarks>
    /// A conversão é feita aqui, e não delegada ao vinculador de configuração, para que uma
    /// direção inválida produza uma <see cref="OrdenacaoException"/> com mensagem acionável,
    /// em vez do erro genérico de vinculação. É também o que permite aceitar as abreviações
    /// <c>asc</c> e <c>desc</c>, comuns em arquivos de configuração.
    /// </remarks>
    private static SortDirection ParseDirection(string attribute, string? direction)
    {
        if (string.IsNullOrWhiteSpace(direction))
        {
            return SortDirection.Ascending;
        }

        return direction.Trim().ToLowerInvariant() switch
        {
            "asc" or "ascending" => SortDirection.Ascending,
            "desc" or "descending" => SortDirection.Descending,
            _ => throw new OrdenacaoException(
                $"A direção de ordenação '{direction}' configurada para o atributo " +
                $"'{attribute}' é inválida. Valores aceitos: Ascending, Asc, Descending, Desc."),
        };
    }
}
