using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Serviço de ordenação de livros. Corresponde à interface <c>BooksOrderer</c> do diagrama
/// UML fornecido com a avaliação.
/// </summary>
/// <remarks>
/// <para>
/// Decisão de implementação — desacoplamento: a interface não expõe critérios, comparadores,
/// nem qualquer tipo oriundo de configuração ou de biblioteca externa. Trocar a origem dos
/// critérios (JSON, XML, banco de dados) ou a estratégia de comparação não altera este
/// contrato, conforme exigido pela seção "Desacoplamento" das instruções.
/// </para>
/// <para>
/// A operação permanece com um único parâmetro, como no UML. A configuração dos atributos e
/// direções é fornecida à implementação no momento da sua construção.
/// </para>
/// </remarks>
public interface IBooksOrderer
{
    /// <summary>
    /// Ordena o conjunto de livros recebido de acordo com os critérios configurados.
    /// </summary>
    /// <param name="books">
    /// Conjunto de livros a ordenar. Um conjunto vazio é válido e produz um resultado vazio.
    /// </param>
    /// <returns>
    /// Uma nova sequência contendo os mesmos livros em ordem. O conjunto recebido nunca é
    /// alterado.
    /// </returns>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando <paramref name="books"/> é <see langword="null"/>, violando a
    /// pré-condição do caso de uso.
    /// </exception>
    IReadOnlyList<Book> Order(IEnumerable<Book>? books);
}
