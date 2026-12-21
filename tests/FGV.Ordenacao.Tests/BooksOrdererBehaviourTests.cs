using FGV.Ordenacao.Core;
using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.Domain;
using FGV.Ordenacao.Core.Sorting;

namespace FGV.Ordenacao.Tests;

/// <summary>
/// Cobre o comportamento que a tabela do caso de teste não exercita, mas que decorre das
/// decisões de projeto documentadas.
/// </summary>
public sealed class BooksOrdererBehaviourTests
{
    private static IBooksOrderer CreateOrderer(params SortCriterion[] criteria) =>
        new BooksOrderer(new InMemorySortCriteriaProvider(criteria), new BookComparerFactory());

    /// <summary>
    /// O ano de edição é numérico e precisa ser comparado como número: ordenado como texto,
    /// o ano 999 apareceria depois de 1000.
    /// </summary>
    [Fact]
    public void Order_PorEdicao_DeveCompararNumericamenteENaoComoTexto()
    {
        var antigo = new Book("Livro antigo", "Autor", 999);
        var moderno = new Book("Livro moderno", "Autor", 1000);

        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.EditionYear), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(new[] { moderno, antigo });

        Assert.Equal(new[] { antigo, moderno }, result);
    }

    /// <summary>
    /// O serviço devolve uma nova sequência e nunca reordena o conjunto recebido.
    /// </summary>
    [Fact]
    public void Order_NaoDeveAlterarOConjuntoRecebido()
    {
        var entrada = new List<Book>
        {
            BookCatalog.Book1,
            BookCatalog.Book2,
            BookCatalog.Book3,
            BookCatalog.Book4,
        };

        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        orderer.Order(entrada);

        Assert.Equal(
            new[] { BookCatalog.Book1, BookCatalog.Book2, BookCatalog.Book3, BookCatalog.Book4 },
            entrada);
    }

    /// <summary>
    /// Sem critérios configurados, a ordenação é neutra: por ser estável, preserva a ordem
    /// original do conjunto.
    /// </summary>
    [Fact]
    public void Order_SemCriteriosConfigurados_DevePreservarAOrdemOriginal()
    {
        IBooksOrderer orderer = CreateOrderer();

        IReadOnlyList<Book> result = orderer.Order(BookCatalog.All);

        Assert.Equal(BookCatalog.All, result);
    }

    /// <summary>
    /// Empates não resolvidos por nenhum critério mantêm a ordem de entrada, comprovando que
    /// a ordenação utilizada é estável.
    /// </summary>
    [Fact]
    public void Order_ComEmpateTotal_DeveSerEstavel()
    {
        var primeiro = new Book("Mesmo título", "Mesmo autor", 2020);
        var segundo = new Book("Mesmo título", "Mesmo autor", 2020);

        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(new[] { primeiro, segundo });

        Assert.Same(primeiro, result[0]);
        Assert.Same(segundo, result[1]);
    }

    /// <summary>
    /// Um atributo inexistente é um erro de configuração e deve falhar na construção do
    /// serviço, não na primeira requisição.
    /// </summary>
    [Fact]
    public void Construtor_ComAtributoInexistente_DeveLancarOrdenacaoException()
    {
        OrdenacaoException exception = Assert.Throws<OrdenacaoException>(
            () => CreateOrderer(new SortCriterion("Editora", SortDirection.Ascending)));

        Assert.Contains("Editora", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// O nome do atributo na configuração não distingue maiúsculas de minúsculas.
    /// </summary>
    [Fact]
    public void Order_ComAtributoEmCaixaDiferente_DeveFuncionar()
    {
        IBooksOrderer orderer = CreateOrderer(new SortCriterion("title", SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(BookCatalog.All);

        Assert.Equal(
            new[] { BookCatalog.Book3, BookCatalog.Book4, BookCatalog.Book1, BookCatalog.Book2 },
            result);
    }
}
