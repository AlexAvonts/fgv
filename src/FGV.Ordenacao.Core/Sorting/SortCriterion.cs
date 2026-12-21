namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Critério único de ordenação: o atributo de <see cref="Domain.Book"/> a considerar e a
/// direção em que ele deve ser aplicado.
/// </summary>
/// <remarks>
/// Uma ordenação completa é uma sequência ordenada destes critérios: o primeiro é o
/// desempate principal, o segundo resolve os empates do primeiro, e assim por diante.
/// </remarks>
/// <param name="Attribute">
/// Nome do atributo público de <see cref="Domain.Book"/> (por exemplo <c>Title</c>).
/// A comparação do nome é feita sem distinção entre maiúsculas e minúsculas.
/// </param>
/// <param name="Direction">Direção de ordenação do atributo.</param>
public sealed record SortCriterion(string Attribute, SortDirection Direction = SortDirection.Ascending);
