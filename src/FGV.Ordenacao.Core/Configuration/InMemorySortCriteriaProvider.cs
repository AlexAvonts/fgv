using FGV.Ordenacao.Core.Sorting;

namespace FGV.Ordenacao.Core.Configuration;

/// <summary>
/// Provedor de critérios declarados diretamente em código.
/// </summary>
/// <remarks>
/// Existe para dois usos: testar o serviço sem depender de arquivos em disco e permitir que
/// um consumidor componha o serviço programaticamente, quando a configuração vier de outra
/// fonte. A existência desta segunda implementação é também a prova de que
/// <see cref="IBooksOrderer"/> está de fato desacoplado da origem da configuração.
/// </remarks>
public sealed class InMemorySortCriteriaProvider : ISortCriteriaProvider
{
    private readonly IReadOnlyList<SortCriterion> _criteria;

    /// <summary>
    /// Inicializa o provedor com os critérios informados, na ordem de precedência.
    /// </summary>
    /// <param name="criteria">Critérios de ordenação.</param>
    public InMemorySortCriteriaProvider(params SortCriterion[] criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        _criteria = criteria;
    }

    /// <inheritdoc />
    public IReadOnlyList<SortCriterion> GetCriteria() => _criteria;
}
