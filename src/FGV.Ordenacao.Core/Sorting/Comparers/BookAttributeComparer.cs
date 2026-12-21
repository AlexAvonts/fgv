using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting.Comparers;

/// <summary>
/// Compara dois livros por um único atributo, sempre em ordem ascendente.
/// </summary>
/// <remarks>
/// <para>
/// Papel no projeto: é a estratégia elementar de comparação (padrão Strategy, materializado
/// pela abstração <see cref="IComparer{T}"/> da própria BCL). A inversão para ordem
/// descendente é responsabilidade de <see cref="ReverseComparer{T}"/>, e a combinação de
/// vários atributos é responsabilidade de <see cref="CompositeComparer"/>. Manter essas três
/// preocupações em tipos distintos é o que permite montar qualquer ordenação configurada por
/// composição, sem condicionais espalhadas pelo código.
/// </para>
/// <para>
/// Decisão de implementação — comparação de texto. Valores <see cref="string"/> são
/// comparados com <see cref="StringComparison.InvariantCulture"/>, e não com a cultura
/// corrente nem de forma ordinal. A cultura corrente tornaria o resultado dependente da
/// configuração regional da máquina que executa o serviço, inaceitável para um serviço
/// compartilhado. A comparação ordinal seria determinística, mas ordena por ponto de código:
/// colocaria todas as maiúsculas antes das minúsculas e trataria caracteres acentuados de
/// forma contraintuitiva para um acervo em português. A cultura invariante reúne as duas
/// propriedades desejadas: determinismo entre máquinas e ordenação linguisticamente correta.
/// </para>
/// </remarks>
internal sealed class BookAttributeComparer : IComparer<Book>
{
    private readonly Func<Book, object?> _accessor;

    /// <summary>
    /// Inicializa o comparador para o atributo lido pela função informada.
    /// </summary>
    /// <param name="accessor">Função que extrai o valor do atributo de um livro.</param>
    public BookAttributeComparer(Func<Book, object?> accessor)
    {
        ArgumentNullException.ThrowIfNull(accessor);
        _accessor = accessor;
    }

    /// <inheritdoc />
    public int Compare(Book? x, Book? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        // Livros nulos dentro do conjunto são tolerados e agrupados no início do resultado.
        // O caso de uso proíbe o conjunto nulo, não elementos nulos: descartá-los
        // silenciosamente perderia dados e lançar exceção extrapolaria o que foi especificado.
        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        return CompareValues(_accessor(x), _accessor(y));
    }

    private static int CompareValues(object? left, object? right)
    {
        if (left is null && right is null)
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        // O texto recebe tratamento explícito; os demais tipos (int, DateTime, etc.) são
        // comparados pelo IComparable que já implementam, via Comparer<object>.Default.
        // O valor nunca é convertido para texto antes de comparar: isso produziria ordem
        // lexicográfica e, por exemplo, classificaria o ano 999 como maior que 1000.
        if (left is string leftText && right is string rightText)
        {
            return string.Compare(leftText, rightText, StringComparison.InvariantCulture);
        }

        return Comparer<object>.Default.Compare(left, right);
    }
}
