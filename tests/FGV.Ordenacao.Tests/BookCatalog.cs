using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Tests;

/// <summary>
/// Conjunto de livros definido no documento "Caso de Teste – Serviço de Ordenação".
/// </summary>
/// <remarks>
/// Os quatro livros são reproduzidos exatamente como na tabela do documento, inclusive a
/// repetição do autor "Deitel &amp; Deitel" e do ano 2007 entre os livros 1 e 4 — é esse
/// empate que exige que a cadeia de comparadores avance para o critério seguinte.
/// </remarks>
internal static class BookCatalog
{
    /// <summary>Livro 1 da tabela do caso de teste.</summary>
    public static readonly Book Book1 = new("Java How to Program", "Deitel & Deitel", 2007);

    /// <summary>Livro 2 da tabela do caso de teste.</summary>
    public static readonly Book Book2 = new("Patterns of Enterprise Application Architecture", "Martin Fowler", 2002);

    /// <summary>Livro 3 da tabela do caso de teste.</summary>
    public static readonly Book Book3 = new("Head First Design Patterns", "Elisabeth Freeman", 2004);

    /// <summary>Livro 4 da tabela do caso de teste.</summary>
    public static readonly Book Book4 = new("Internet & World Wide Web: How to Program", "Deitel & Deitel", 2007);

    /// <summary>
    /// Conjunto de entrada, na ordem em que aparece no documento (1, 2, 3, 4).
    /// </summary>
    public static IReadOnlyList<Book> All => new[] { Book1, Book2, Book3, Book4 };
}
