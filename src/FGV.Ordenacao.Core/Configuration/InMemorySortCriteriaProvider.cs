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
    /// <remarks>
    /// O array recebido é copiado em vez de referenciado. Quem chama continua dono do seu
    /// próprio array e pode alterá-lo depois; sem a cópia, essa alteração mudaria o que
    /// <see cref="GetCriteria"/> devolve e esta classe deixaria de ser imutável — a
    /// propriedade que a torna segura para uso concorrente como singleton.
    /// </remarks>
    public InMemorySortCriteriaProvider(params SortCriterion[] criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        _criteria = criteria.ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<SortCriterion> GetCriteria() => _criteria;
}
