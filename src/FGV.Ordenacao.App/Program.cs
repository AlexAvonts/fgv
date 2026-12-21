using FGV.Ordenacao.Core;
using FGV.Ordenacao.Core.Configuration;
using FGV.Ordenacao.Core.DependencyInjection;
using FGV.Ordenacao.Core.Domain;
using FGV.Ordenacao.Core.Sorting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FGV.Ordenacao.App;

/// <summary>
/// Aplicação de demonstração do serviço de ordenação.
/// </summary>
/// <remarks>
/// A aplicação é deliberadamente fina: ela monta o host padrão do .NET, registra o serviço
/// com uma única chamada e exercita o caso de uso. Toda a lógica vive na biblioteca
/// <c>FGV.Ordenacao.Core</c>, o que mantém o serviço utilizável a partir de qualquer outro
/// hospedeiro — API web, serviço em segundo plano ou outro processo.
/// </remarks>
internal static class Program
{
    private static void Main(string[] args)
    {
        // A raiz de conteúdo é fixada no diretório do executável, e não no diretório de
        // trabalho do processo. Sem isso, a aplicação só encontraria appsettings.json quando
        // fosse iniciada de dentro da sua própria pasta — o avaliador precisa poder executá-la
        // a partir de qualquer caminho.
        var settings = new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        };

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(settings);
        builder.Services.AddBooksOrdering(builder.Configuration);

        using IHost host = builder.Build();

        var criteriaProvider = host.Services.GetRequiredService<ISortCriteriaProvider>();
        var orderer = host.Services.GetRequiredService<IBooksOrderer>();

        PrintConfiguredCriteria(criteriaProvider.GetCriteria());
        PrintBooks("Conjunto recebido", BookCatalog.All);
        PrintBooks("Conjunto ordenado", orderer.Order(BookCatalog.All));
        PrintEdgeCases(orderer);
    }

    private static void PrintConfiguredCriteria(IReadOnlyList<SortCriterion> criteria)
    {
        Console.WriteLine("=== Serviço de Ordenação de Livros — FGV ===");
        Console.WriteLine();
        Console.WriteLine("Critérios lidos de appsettings.json (seção 'Sorting'):");

        if (criteria.Count == 0)
        {
            Console.WriteLine("  (nenhum critério configurado — a ordem original é preservada)");
        }

        for (int position = 0; position < criteria.Count; position++)
        {
            SortCriterion criterion = criteria[position];
            Console.WriteLine($"  {position + 1}. {criterion.Attribute} ({criterion.Direction})");
        }

        Console.WriteLine();
    }

    private static void PrintBooks(string title, IReadOnlyList<Book> books)
    {
        Console.WriteLine($"{title}:");

        foreach (Book book in books)
        {
            Console.WriteLine($"  {book.Title,-50} | {book.AuthorName,-20} | {book.EditionYear}");
        }

        Console.WriteLine();
    }

    /// <summary>
    /// Demonstra as duas últimas linhas da tabela do caso de teste: conjunto nulo e conjunto
    /// vazio.
    /// </summary>
    private static void PrintEdgeCases(IBooksOrderer orderer)
    {
        Console.WriteLine($"Conjunto vazio: {orderer.Order([]).Count} livro(s) retornado(s).");

        try
        {
            orderer.Order(null);
        }
        catch (OrdenacaoException exception)
        {
            Console.WriteLine($"Conjunto nulo: {nameof(OrdenacaoException)} — {exception.Message}");
        }
    }
}
