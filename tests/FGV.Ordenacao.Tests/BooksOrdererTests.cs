using FGV.Ordenacao.Core;
using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.Domain;
using FGV.Ordenacao.Core.Sorting;

namespace FGV.Ordenacao.Tests;

/// <summary>
/// Reproduz, um a um, os casos da tabela do documento "Caso de Teste – Serviço de Ordenação".
/// </summary>
public sealed class BooksOrdererTests
{
    private static IBooksOrderer CreateOrderer(params SortCriterion[] criteria) =>
        new BooksOrderer(new InMemorySortCriteriaProvider(criteria), new BookComparerFactory());

    /// <summary>
    /// Caso 1 do documento: título ascendente deve produzir os livros 3, 4, 1, 2.
    /// </summary>
    [Fact]
    public void Order_PorTituloAscendente_DeveRetornarLivros3412()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(BookCatalog.All);

        Assert.Equal(
            new[] { BookCatalog.Book3, BookCatalog.Book4, BookCatalog.Book1, BookCatalog.Book2 },
            result);
    }

    /// <summary>
    /// Caso 2 do documento: autor ascendente e título descendente devem produzir os
    /// livros 1, 4, 3, 2.
    /// </summary>
    [Fact]
    public void Order_PorAutorAscendenteETituloDescendente_DeveRetornarLivros1432()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.AuthorName), SortDirection.Ascending),
            new SortCriterion(nameof(Book.Title), SortDirection.Descending));

        IReadOnlyList<Book> result = orderer.Order(BookCatalog.All);

        Assert.Equal(
            new[] { BookCatalog.Book1, BookCatalog.Book4, BookCatalog.Book3, BookCatalog.Book2 },
            result);
    }

    /// <summary>
    /// Caso 3 do documento: edição descendente, autor descendente e título ascendente devem
    /// produzir os livros 4, 1, 3, 2.
    /// </summary>
    /// <remarks>
    /// Este caso é o mais exigente da tabela: os livros 1 e 4 empatam em edição (2007) e em
    /// autor, de modo que a ordem entre eles só é decidida pelo terceiro critério.
    /// </remarks>
    [Fact]
    public void Order_PorEdicaoEAutorDescendentesETituloAscendente_DeveRetornarLivros4132()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.EditionYear), SortDirection.Descending),
            new SortCriterion(nameof(Book.AuthorName), SortDirection.Descending),
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(BookCatalog.All);

        Assert.Equal(
            new[] { BookCatalog.Book4, BookCatalog.Book1, BookCatalog.Book3, BookCatalog.Book2 },
            result);
    }

    /// <summary>
    /// Caso 4 do documento: conjunto nulo deve lançar <see cref="OrdenacaoException"/>.
    /// </summary>
    [Fact]
    public void Order_ComConjuntoNulo_DeveLancarOrdenacaoException()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        Assert.Throws<OrdenacaoException>(() => orderer.Order(null));
    }

    /// <summary>
    /// Caso 5 do documento: conjunto vazio deve produzir conjunto vazio, sem erro.
    /// </summary>
    [Fact]
    public void Order_ComConjuntoVazio_DeveRetornarConjuntoVazio()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(Array.Empty<Book>());

        Assert.Empty(result);
    }
}
