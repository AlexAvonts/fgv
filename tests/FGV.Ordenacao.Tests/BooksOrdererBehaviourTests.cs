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
        new BooksOrderer(new InMemorySortCriteriaProvider(criteria));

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
    /// Títulos acentuados devem seguir a ordem linguística, e não a ordem de ponto de código.
    /// </summary>
    /// <remarks>
    /// Este teste protege a decisão de projeto 5.3 contra uma regressão silenciosa: habilitar
    /// <c>InvariantGlobalization</c> no build removeria o ICU do pacote e faria
    /// <see cref="StringComparison.InvariantCulture"/> degradar para comparação ordinal.
    /// Nesse cenário "Árvore" seria ordenado depois de "Zebra", porque o caractere 'Á' tem
    /// ponto de código maior que 'Z'. A solução continuaria compilando e todos os demais
    /// testes continuariam passando — só este falha.
    /// </remarks>
    [Fact]
    public void Order_ComTitulosAcentuados_DeveUsarOrdemLinguistica()
    {
        var arvore = new Book("Árvore", "Autor", 2020);
        var aviao = new Book("Avião", "Autor", 2020);
        var zebra = new Book("Zebra", "Autor", 2020);

        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(new[] { zebra, arvore, aviao });

        Assert.Equal(new[] { arvore, aviao, zebra }, result);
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
    /// Um elemento nulo dentro do conjunto não é erro: a decisão de projeto 5.9 determina que
    /// ele seja agrupado com os atributos sem valor, e não que derrube a ordenação. O conjunto
    /// nulo é que é proibido — este teste separa os dois casos.
    /// </summary>
    [Fact]
    public void Order_ComElementoNuloNoConjunto_DeveAgruparAntesDosDemais()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Ascending));

        IReadOnlyList<Book> result = orderer.Order(
            new[] { BookCatalog.Book1, null!, BookCatalog.Book3 });

        Assert.Equal(3, result.Count);
        Assert.Null(result[0]);
        Assert.Same(BookCatalog.Book3, result[1]);
        Assert.Same(BookCatalog.Book1, result[2]);
    }

    /// <summary>
    /// O agrupamento do elemento nulo acompanha a direção do critério, exatamente como
    /// acontece com um atributo sem valor: ascendente o coloca antes, descendente depois.
    /// </summary>
    [Fact]
    public void Order_ComElementoNuloEDirecaoDescendente_DeveAgruparDepoisDosDemais()
    {
        IBooksOrderer orderer = CreateOrderer(
            new SortCriterion(nameof(Book.Title), SortDirection.Descending));

        IReadOnlyList<Book> result = orderer.Order(
            new[] { BookCatalog.Book1, null!, BookCatalog.Book3 });

        Assert.Equal(3, result.Count);
        Assert.Same(BookCatalog.Book1, result[0]);
        Assert.Same(BookCatalog.Book3, result[1]);
        Assert.Null(result[2]);
    }

    /// <summary>
    /// Uma direção fora do intervalo do enumerado — possível no uso programático, porque C#
    /// permite a conversão explícita de qualquer inteiro — é erro de configuração e falha na
    /// construção, em vez de ser interpretada silenciosamente como descendente.
    /// </summary>
    [Fact]
    public void Construtor_ComDirecaoForaDoEnumerado_DeveLancarOrdenacaoException()
    {
        OrdenacaoException exception = Assert.Throws<OrdenacaoException>(
            () => CreateOrderer(new SortCriterion(nameof(Book.Title), (SortDirection)99)));

        Assert.Contains(nameof(Book.Title), exception.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(SortDirection.Descending), exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// O provedor em memória copia o array recebido: alterá-lo depois da construção não muda
    /// os critérios já fornecidos, que é o que mantém a classe imutável e segura como
    /// singleton.
    /// </summary>
    [Fact]
    public void ProvedorEmMemoria_ComArrayAlteradoDepois_NaoDeveRefletirAAlteracao()
    {
        var criteria = new[] { new SortCriterion(nameof(Book.Title), SortDirection.Ascending) };
        var provider = new InMemorySortCriteriaProvider(criteria);

        criteria[0] = new SortCriterion(nameof(Book.AuthorName), SortDirection.Descending);

        SortCriterion fornecido = Assert.Single(provider.GetCriteria());
        Assert.Equal(nameof(Book.Title), fornecido.Attribute);
        Assert.Equal(SortDirection.Ascending, fornecido.Direction);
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
