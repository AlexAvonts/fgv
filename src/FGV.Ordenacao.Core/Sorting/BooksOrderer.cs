using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Implementação padrão do serviço de ordenação de livros.
/// </summary>
/// <remarks>
/// <para>
/// Decisão de implementação — a ordenação multi-critério é feita pela facilidade nativa da
/// plataforma. <see cref="Enumerable.OrderBy{TSource, TKey}(IEnumerable{TSource},
/// Func{TSource, TKey}, IComparer{TKey})"/> e <see cref="Enumerable.ThenBy{TSource,
/// TKey}(IOrderedEnumerable{TSource}, Func{TSource, TKey}, IComparer{TKey})"/>, com suas
/// variantes <c>Descending</c>, existem exatamente para ordenar por várias chaves com direção
/// independente por chave. Compor manualmente uma cadeia de <see cref="IComparer{T}"/> —
/// usando os padrões Composite e Decorator — produziria o mesmo efeito escrevendo código
/// novo, o que as instruções desaconselham: não se deve criar código quando o efeito já é
/// obtido com as instalações padrão da plataforma.
/// </para>
/// <para>
/// Decisão de implementação — construção antecipada do plano. Os critérios são lidos e os
/// atributos resolvidos no construtor, não a cada chamada. Uma configuração inválida derruba
/// a inicialização da aplicação com mensagem explícita, em vez de falhar na primeira
/// requisição em produção. O custo é que alterar o arquivo de configuração exige recriar o
/// serviço — na prática, reiniciar o processo —, comportamento compatível com o requisito,
/// que pede ausência de alteração de código e não recarga a quente.
/// </para>
/// <para>
/// A instância resultante é imutável e, portanto, segura para uso concorrente como singleton.
/// </para>
/// </remarks>
public sealed class BooksOrderer : IBooksOrderer
{
    private readonly IReadOnlyList<SortStep> _steps;

    /// <summary>
    /// Inicializa o serviço com os critérios fornecidos pelo provedor informado.
    /// </summary>
    /// <param name="criteriaProvider">Origem dos critérios de ordenação.</param>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando a configuração de ordenação é inválida — critério nulo, atributo
    /// inexistente em <see cref="Book"/> ou direção fora de <see cref="SortDirection"/>.
    /// </exception>
    public BooksOrderer(ISortCriteriaProvider criteriaProvider)
    {
        ArgumentNullException.ThrowIfNull(criteriaProvider);

        _steps = BuildPlan(criteriaProvider.GetCriteria());
    }

    /// <inheritdoc />
    public IReadOnlyList<Book> Order(IEnumerable<Book>? books)
    {
        if (books is null)
        {
            throw new OrdenacaoException(
                "O conjunto de livros a ordenar não pode ser nulo (pré-condição do caso de uso).");
        }

        // Sem critérios configurados a ordenação é neutra: o conjunto é devolvido na ordem
        // original, sempre como uma nova lista, de modo que a entrada nunca é alterada.
        if (_steps.Count == 0)
        {
            return books.ToList();
        }

        IOrderedEnumerable<Book> ordered = _steps[0].Direction == SortDirection.Ascending
            ? books.OrderBy(_steps[0].Accessor, BookValueComparer.Instance)
            : books.OrderByDescending(_steps[0].Accessor, BookValueComparer.Instance);

        // Cada critério seguinte vira um ThenBy: ele só é consultado para os livros que os
        // critérios anteriores não conseguiram distinguir.
        for (int index = 1; index < _steps.Count; index++)
        {
            SortStep step = _steps[index];

            ordered = step.Direction == SortDirection.Ascending
                ? ordered.ThenBy(step.Accessor, BookValueComparer.Instance)
                : ordered.ThenByDescending(step.Accessor, BookValueComparer.Instance);
        }

        // OrderBy/ThenBy são estáveis: livros que nenhum critério distingue permanecem na
        // ordem em que foram recebidos.
        return ordered.ToList();
    }

    /// <summary>
    /// Resolve, de uma só vez, o atributo de cada critério, validando a configuração.
    /// </summary>
    private static IReadOnlyList<SortStep> BuildPlan(IReadOnlyList<SortCriterion> criteria)
    {
        if (criteria is null)
        {
            throw new OrdenacaoException("A lista de critérios de ordenação não pode ser nula.");
        }

        var steps = new List<SortStep>(criteria.Count);

        foreach (SortCriterion criterion in criteria)
        {
            if (criterion is null)
            {
                throw new OrdenacaoException("A lista de critérios de ordenação contém um item nulo.");
            }

            // A direção é validada com o mesmo rigor aplicado à direção vinda do arquivo de
            // configuração. C# permite converter qualquer inteiro para um tipo enumerado, de
            // modo que o uso programático da API poderia trazer um valor fora do intervalo:
            // sem esta guarda ele cairia no ramo descendente, por ser apenas "diferente de
            // Ascending", ordenando de forma inesperada em vez de acusar o erro.
            if (!Enum.IsDefined(criterion.Direction))
            {
                throw new OrdenacaoException(
                    $"A direção de ordenação configurada para o atributo '{criterion.Attribute}' " +
                    $"é inválida. Valores aceitos: {string.Join(", ", Enum.GetNames<SortDirection>())}.");
            }

            steps.Add(new SortStep(
                BookAttributeAccessor.Resolve(criterion.Attribute),
                criterion.Direction));
        }

        return steps;
    }

    /// <summary>
    /// Um critério já resolvido: a função que lê o atributo e a direção a aplicar.
    /// </summary>
    private sealed record SortStep(Func<Book?, object?> Accessor, SortDirection Direction);
}
