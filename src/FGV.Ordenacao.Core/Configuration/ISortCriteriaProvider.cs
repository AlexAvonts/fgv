using FGV.Ordenacao.Core.Sorting;

namespace FGV.Ordenacao.Core.Configuration;

/// <summary>
/// Fornece ao serviço de ordenação a lista de critérios a aplicar.
/// </summary>
/// <remarks>
/// Esta abstração é o ponto de inversão de dependência que isola o serviço da origem da
/// configuração. <see cref="OptionsSortCriteriaProvider"/> lê de um arquivo
/// <c>appsettings.json</c>; uma implementação futura poderia ler de banco de dados, de
/// variáveis de ambiente ou de um serviço remoto de configuração, sem que
/// <see cref="BooksOrderer"/> ou a interface pública <see cref="IBooksOrderer"/> mudem.
/// </remarks>
public interface ISortCriteriaProvider
{
    /// <summary>
    /// Obtém os critérios de ordenação, na ordem de precedência.
    /// </summary>
    /// <returns>Lista de critérios; pode ser vazia, nunca <see langword="null"/>.</returns>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando a configuração lida é inválida.
    /// </exception>
    IReadOnlyList<SortCriterion> GetCriteria();
}
