namespace FGV.Ordenacao.Core.Sorting.Comparers;

/// <summary>
/// Decorador que inverte o resultado de outro comparador, transformando uma ordenação
/// ascendente em descendente.
/// </summary>
/// <remarks>
/// Padrão Decorator: a direção deixa de ser um detalhe interno de cada comparador e passa a
/// ser uma composição. Qualquer <see cref="IComparer{T}"/> — inclusive um futuro comparador
/// que não seja baseado em atributo — ganha suporte a ordem descendente sem alteração.
/// </remarks>
/// <typeparam name="T">Tipo comparado.</typeparam>
internal sealed class ReverseComparer<T> : IComparer<T>
{
    private readonly IComparer<T> _inner;

    /// <summary>
    /// Inicializa o decorador sobre o comparador informado.
    /// </summary>
    /// <param name="inner">Comparador cuja ordem será invertida.</param>
    public ReverseComparer(IComparer<T> inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <inheritdoc />
    public int Compare(T? x, T? y)
    {
        // A inversão troca os operandos em vez de negar o resultado: o contrato de IComparer
        // permite devolver qualquer inteiro, e negar int.MinValue provocaria estouro,
        // devolvendo um valor negativo e invertendo a ordem de forma incorreta.
        return _inner.Compare(y, x);
    }
}
