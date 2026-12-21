using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting.Comparers;

/// <summary>
/// Encadeia vários comparadores e os trata como um único comparador: o primeiro que
/// distinguir os dois livros decide a ordem.
/// </summary>
/// <remarks>
/// Padrão Composite. É o que realiza o requisito de ordenar por "um ou mais atributos": a
/// lista de critérios configurada vira uma lista de comparadores, e esta classe reduz essa
/// lista a um único <see cref="IComparer{T}"/>, que o serviço consome sem saber quantos
/// critérios existem.
/// </remarks>
internal sealed class CompositeComparer : IComparer<Book>
{
    private readonly IReadOnlyList<IComparer<Book>> _comparers;

    /// <summary>
    /// Inicializa a cadeia na ordem de precedência informada.
    /// </summary>
    /// <param name="comparers">
    /// Comparadores, do critério mais significativo para o menos significativo.
    /// </param>
    public CompositeComparer(IReadOnlyList<IComparer<Book>> comparers)
    {
        ArgumentNullException.ThrowIfNull(comparers);
        _comparers = comparers;
    }

    /// <inheritdoc />
    public int Compare(Book? x, Book? y)
    {
        foreach (IComparer<Book> comparer in _comparers)
        {
            int result = comparer.Compare(x, y);
            if (result != 0)
            {
                return result;
            }
        }

        // Nenhum critério distinguiu os livros. Devolver zero preserva a ordem original entre
        // eles, porque a ordenação usada pelo serviço é estável.
        return 0;
    }
}
