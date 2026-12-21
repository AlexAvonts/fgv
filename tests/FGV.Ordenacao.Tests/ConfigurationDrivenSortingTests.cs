using System.Text;
using FGV.Ordenacao.Core;
using FGV.Ordenacao.Core.DependencyInjection;
using FGV.Ordenacao.Core.Domain;
using FGV.Ordenacao.Core.Sorting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FGV.Ordenacao.Tests;

/// <summary>
/// Verifica o requisito especial do caso de uso: alterar atributos e direções apenas pelo
/// arquivo de configuração, sem qualquer alteração de código.
/// </summary>
/// <remarks>
/// Cada teste monta o serviço do mesmo jeito que a aplicação o monta — configuração,
/// injeção de dependência e resolução de <see cref="IBooksOrderer"/> — mudando somente o
/// conteúdo do JSON. É a demonstração executável de que os três casos da tabela do documento
/// são alcançáveis por configuração.
/// </remarks>
public sealed class ConfigurationDrivenSortingTests
{
    private static IBooksOrderer CreateOrdererFromJson(string json)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json)))
            .Build();

        return new ServiceCollection()
            .AddBooksOrdering(configuration)
            .BuildServiceProvider()
            .GetRequiredService<IBooksOrderer>();
    }

    /// <summary>
    /// Caso 1 da tabela, obtido exclusivamente por configuração.
    /// </summary>
    [Fact]
    public void Configuracao_ComTituloAscendente_DeveReproduzirOCaso1()
    {
        IBooksOrderer orderer = CreateOrdererFromJson(
            """
            {
              "Sorting": {
                "Criteria": [
                  { "Attribute": "Title", "Direction": "Ascending" }
                ]
              }
            }
            """);

        Assert.Equal(
            new[] { BookCatalog.Book3, BookCatalog.Book4, BookCatalog.Book1, BookCatalog.Book2 },
            orderer.Order(BookCatalog.All));
    }

    /// <summary>
    /// Caso 2 da tabela, obtido exclusivamente por configuração.
    /// </summary>
    [Fact]
    public void Configuracao_ComAutorAscendenteETituloDescendente_DeveReproduzirOCaso2()
    {
        IBooksOrderer orderer = CreateOrdererFromJson(
            """
            {
              "Sorting": {
                "Criteria": [
                  { "Attribute": "AuthorName", "Direction": "Ascending" },
                  { "Attribute": "Title", "Direction": "Descending" }
                ]
              }
            }
            """);

        Assert.Equal(
            new[] { BookCatalog.Book1, BookCatalog.Book4, BookCatalog.Book3, BookCatalog.Book2 },
            orderer.Order(BookCatalog.All));
    }

    /// <summary>
    /// Caso 3 da tabela, obtido exclusivamente por configuração.
    /// </summary>
    [Fact]
    public void Configuracao_ComTresCriterios_DeveReproduzirOCaso3()
    {
        IBooksOrderer orderer = CreateOrdererFromJson(
            """
            {
              "Sorting": {
                "Criteria": [
                  { "Attribute": "EditionYear", "Direction": "Descending" },
                  { "Attribute": "AuthorName", "Direction": "Descending" },
                  { "Attribute": "Title", "Direction": "Ascending" }
                ]
              }
            }
            """);

        Assert.Equal(
            new[] { BookCatalog.Book4, BookCatalog.Book1, BookCatalog.Book3, BookCatalog.Book2 },
            orderer.Order(BookCatalog.All));
    }

    /// <summary>
    /// A direção omitida assume ordem ascendente, e as abreviações asc/desc são aceitas.
    /// </summary>
    [Fact]
    public void Configuracao_ComDirecaoOmitidaEAbreviada_DeveSerAceita()
    {
        IBooksOrderer orderer = CreateOrdererFromJson(
            """
            {
              "Sorting": {
                "Criteria": [
                  { "Attribute": "AuthorName" },
                  { "Attribute": "Title", "Direction": "desc" }
                ]
              }
            }
            """);

        Assert.Equal(
            new[] { BookCatalog.Book1, BookCatalog.Book4, BookCatalog.Book3, BookCatalog.Book2 },
            orderer.Order(BookCatalog.All));
    }

    /// <summary>
    /// Uma direção desconhecida é erro de configuração e falha ao resolver o serviço.
    /// </summary>
    [Fact]
    public void Configuracao_ComDirecaoInvalida_DeveLancarOrdenacaoException()
    {
        OrdenacaoException exception = Assert.Throws<OrdenacaoException>(() =>
            CreateOrdererFromJson(
                """
                {
                  "Sorting": {
                    "Criteria": [
                      { "Attribute": "Title", "Direction": "crescente" }
                    ]
                  }
                }
                """));

        Assert.Contains("crescente", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Um atributo inexistente é erro de configuração e falha ao resolver o serviço.
    /// </summary>
    [Fact]
    public void Configuracao_ComAtributoInexistente_DeveLancarOrdenacaoException()
    {
        OrdenacaoException exception = Assert.Throws<OrdenacaoException>(() =>
            CreateOrdererFromJson(
                """
                {
                  "Sorting": {
                    "Criteria": [
                      { "Attribute": "Publisher", "Direction": "Ascending" }
                    ]
                  }
                }
                """));

        Assert.Contains(nameof(Book.Title), exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Com a seção ausente, o serviço é construído e não reordena o conjunto.
    /// </summary>
    [Fact]
    public void Configuracao_SemSecaoSorting_DevePreservarAOrdemOriginal()
    {
        IBooksOrderer orderer = CreateOrdererFromJson("{}");

        Assert.Equal(BookCatalog.All, orderer.Order(BookCatalog.All));
    }
}
