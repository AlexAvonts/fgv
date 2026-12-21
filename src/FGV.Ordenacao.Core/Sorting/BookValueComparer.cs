namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Comparador dos valores lidos dos atributos de um livro.
/// </summary>
/// <remarks>
/// <para>
/// É o único ponto da solução em que a comparação precisou ser escrita à mão, porque o
/// comportamento desejado não existe pronto na plataforma:
/// <see cref="Comparer{T}.Default"/> compara texto pela <b>cultura corrente</b>, o que faria o
/// resultado do serviço depender da configuração regional da máquina que o executa.
/// </para>
/// <para>
/// Ainda assim, nenhuma classe nova foi declarada: a instância é produzida por
/// <see cref="Comparer{T}.Create(Comparison{T})"/>, a fábrica da própria BCL para comparadores
/// construídos a partir de uma função.
/// </para>
/// <para>
/// Decisão de implementação — comparação de texto. Valores <see cref="string"/> usam
/// <see cref="StringComparison.InvariantCulture"/>. A cultura corrente seria não determinística
/// entre máquinas; a comparação ordinal seria determinística, mas ordena por ponto de código,
/// colocando maiúsculas antes de minúsculas e tratando acentos de forma contraintuitiva num
/// acervo em português. A cultura invariante reúne determinismo e ordem linguística.
/// </para>
/// </remarks>
internal static class BookValueComparer
{
    /// <summary>
    /// Instância compartilhada. É imutável e, portanto, segura para uso concorrente.
    /// </summary>
    public static IComparer<object?> Instance { get; } = Comparer<object?>.Create(CompareValues);

    private static int CompareValues(object? left, object? right)
    {
        if (left is null && right is null)
        {
            return 0;
        }

        // Atributos sem valor são agrupados antes dos preenchidos, como faz Comparer<T>.Default.
        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        if (left is string leftText && right is string rightText)
        {
            return string.Compare(leftText, rightText, StringComparison.InvariantCulture);
        }

        // Demais tipos (int, DateTime, …) são comparados pelo IComparable que já implementam.
        // O valor nunca é convertido para texto antes de comparar: isso produziria ordem
        // lexicográfica e classificaria, por exemplo, o ano 999 como maior que 1000.
        return Comparer<object>.Default.Compare(left, right);
    }
}
