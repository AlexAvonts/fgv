using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Implementação padrão do serviço de ordenação de livros.
/// </summary>
/// <remarks>
/// <para>
/// Decisão de implementação — construção antecipada do comparador. Os critérios são lidos e
/// validados no construtor, não a cada chamada. Uma configuração inválida derruba a
/// inicialização da aplicação com mensagem explícita, em vez de falhar na primeira
/// requisição em produção. O custo é que alterar o arquivo de configuração exige recriar o
/// serviço (na prática, reiniciar o processo), comportamento compatível com o requisito, que
/// pede ausência de alteração de código e não recarga a quente.
/// </para>
/// <para>
/// A instância resultante é imutável e, portanto, segura para uso concorrente como singleton.
/// </para>
/// </remarks>
public sealed class BooksOrderer : IBooksOrderer
{
    private readonly IComparer<Book> _comparer;

    /// <summary>
    /// Inicializa o serviço com os critérios fornecidos pelo provedor informado.
    /// </summary>
    /// <param name="criteriaProvider">Origem dos critérios de ordenação.</param>
    /// <param name="comparerFactory">Fábrica responsável por montar o comparador.</param>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando a configuração de ordenação é inválida.
    /// </exception>
    public BooksOrderer(ISortCriteriaProvider criteriaProvider, IBookComparerFactory comparerFactory)
    {
        ArgumentNullException.ThrowIfNull(criteriaProvider);
        ArgumentNullException.ThrowIfNull(comparerFactory);

        _comparer = comparerFactory.Create(criteriaProvider.GetCriteria());
    }

    /// <inheritdoc />
    public IReadOnlyList<Book> Order(IEnumerable<Book>? books)
    {
        if (books is null)
        {
            throw new OrdenacaoException(
                "O conjunto de livros a ordenar não pode ser nulo (pré-condição do caso de uso).");
        }

        // OrderBy é a ordenação da BCL e é estável: livros que nenhum critério distingue
        // permanecem na ordem em que foram recebidos. List<T>.Sort seria mais econômico em
        // memória, mas é instável e tornaria o resultado imprevisível diante de empates.
        // O conjunto recebido é apenas lido; o resultado é sempre uma nova lista.
        return books.OrderBy(book => book, _comparer).ToList();
    }
}
