using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.App;

/// <summary>
/// Conjunto de livros da tabela do documento "Caso de Teste – Serviço de Ordenação", usado
/// pela aplicação de demonstração como entrada do serviço.
/// </summary>
internal static class BookCatalog
{
    /// <summary>
    /// Os quatro livros do caso de teste, na ordem em que aparecem no documento.
    /// </summary>
    public static IReadOnlyList<Book> All { get; } =
    [
        new Book("Java How to Program", "Deitel & Deitel", 2007),
        new Book("Patterns of Enterprise Application Architecture", "Martin Fowler", 2002),
        new Book("Head First Design Patterns", "Elisabeth Freeman", 2004),
        new Book("Internet & World Wide Web: How to Program", "Deitel & Deitel", 2007),
    ];
}
