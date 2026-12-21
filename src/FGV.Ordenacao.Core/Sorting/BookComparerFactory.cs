using FGV.Ordenacao.Core.Domain;
using FGV.Ordenacao.Core.Sorting.Comparers;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Implementação padrão de <see cref="IBookComparerFactory"/>: converte cada critério em um
/// comparador de atributo, aplica o decorador de inversão quando a direção é descendente e
/// encadeia o resultado em um <see cref="CompositeComparer"/>.
/// </summary>
public sealed class BookComparerFactory : IBookComparerFactory
{
    /// <inheritdoc />
    public IComparer<Book> Create(IReadOnlyList<SortCriterion> criteria)
    {
        if (criteria is null)
        {
            throw new OrdenacaoException("A lista de critérios de ordenação não pode ser nula.");
        }

        var comparers = new List<IComparer<Book>>(criteria.Count);

        foreach (SortCriterion criterion in criteria)
        {
            if (criterion is null)
            {
                throw new OrdenacaoException("A lista de critérios de ordenação contém um item nulo.");
            }

            IComparer<Book> comparer = new BookAttributeComparer(
                BookAttributeAccessor.Resolve(criterion.Attribute));

            if (criterion.Direction == SortDirection.Descending)
            {
                comparer = new ReverseComparer<Book>(comparer);
            }

            comparers.Add(comparer);
        }

        // Lista vazia é tratada como ordenação neutra e não como erro. O caso de uso define
        // apenas o conjunto nulo como condição de falha; uma configuração sem critérios é uma
        // instrução válida de "não reordenar", e a ordenação estável do serviço devolve o
        // conjunto na ordem original.
        return new CompositeComparer(comparers);
    }
}
