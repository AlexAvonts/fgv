using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Constrói o comparador que materializa uma lista de critérios de ordenação.
/// </summary>
/// <remarks>
/// Padrão Factory. Isola a montagem da cadeia de comparadores do serviço que a utiliza:
/// <see cref="BooksOrderer"/> depende apenas de um <see cref="IComparer{T}"/> pronto e não
/// conhece reflexão, decoradores nem composição.
/// </remarks>
public interface IBookComparerFactory
{
    /// <summary>
    /// Cria o comparador correspondente aos critérios informados.
    /// </summary>
    /// <param name="criteria">
    /// Critérios na ordem de precedência. Uma lista vazia produz um comparador neutro, que
    /// preserva a ordem original do conjunto.
    /// </param>
    /// <returns>Comparador pronto para uso.</returns>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando a lista é <see langword="null"/>, contém um critério nulo ou referencia
    /// um atributo inexistente em <see cref="Book"/>.
    /// </exception>
    IComparer<Book> Create(IReadOnlyList<SortCriterion> criteria);
}
