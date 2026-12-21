namespace FGV.Ordenacao.Core.Configuration;

/// <summary>
/// Seção <c>Sorting</c> do arquivo de configuração, no formato esperado pelo
/// Options Pattern do .NET.
/// </summary>
/// <remarks>
/// Decisão de implementação: este é um objeto de transporte da configuração bruta, separado
/// do tipo de domínio <see cref="Sorting.SortCriterion"/>. A separação permite que o arquivo
/// aceite texto livre na direção (e produza uma mensagem de erro clara quando ele estiver
/// errado) sem contaminar o modelo de domínio, que trabalha com um enumerado já validado.
/// </remarks>
public sealed class SortingOptions
{
    /// <summary>
    /// Nome da seção correspondente no arquivo de configuração.
    /// </summary>
    public const string SectionName = "Sorting";

    /// <summary>
    /// Critérios de ordenação, do mais significativo para o menos significativo.
    /// </summary>
    public IList<SortCriterionOptions> Criteria { get; set; } = new List<SortCriterionOptions>();
}

/// <summary>
/// Critério de ordenação tal como declarado no arquivo de configuração.
/// </summary>
public sealed class SortCriterionOptions
{
    /// <summary>
    /// Nome do atributo de <see cref="Domain.Book"/> — por exemplo <c>Title</c>,
    /// <c>AuthorName</c> ou <c>EditionYear</c>.
    /// </summary>
    public string Attribute { get; set; } = string.Empty;

    /// <summary>
    /// Direção da ordenação. Aceita <c>Ascending</c>/<c>Asc</c> e
    /// <c>Descending</c>/<c>Desc</c>, sem distinção de maiúsculas e minúsculas. Quando
    /// omitida, assume-se ordem ascendente.
    /// </summary>
    public string? Direction { get; set; }
}
