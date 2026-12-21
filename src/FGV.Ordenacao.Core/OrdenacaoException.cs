namespace FGV.Ordenacao.Core;

/// <summary>
/// Erro de ordenação: sinaliza que o serviço não pôde atender à solicitação, seja por
/// entrada inválida (conjunto nulo) ou por configuração de ordenação inconsistente.
/// </summary>
/// <remarks>
/// Decisão de implementação: o nome permanece em português porque o caso de teste fornecido
/// exige literalmente o lançamento de uma <c>OrdenacaoException</c>. É a única concessão ao
/// português na API pública — o restante segue o diagrama UML, redigido em inglês.
/// A classe é selada: não há cenário previsto de especialização, e selar comunica isso.
/// </remarks>
public sealed class OrdenacaoException : Exception
{
    /// <summary>
    /// Inicializa uma nova instância sem mensagem específica.
    /// </summary>
    public OrdenacaoException()
    {
    }

    /// <summary>
    /// Inicializa uma nova instância com a mensagem informada.
    /// </summary>
    /// <param name="message">Descrição do erro.</param>
    public OrdenacaoException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Inicializa uma nova instância com a mensagem informada e a exceção que a originou.
    /// </summary>
    /// <param name="message">Descrição do erro.</param>
    /// <param name="innerException">Exceção que originou este erro.</param>
    public OrdenacaoException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
