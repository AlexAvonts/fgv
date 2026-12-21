using System.Collections.Concurrent;
using System.Reflection;
using FGV.Ordenacao.Core.Domain;

namespace FGV.Ordenacao.Core.Sorting;

/// <summary>
/// Traduz o nome textual de um atributo, vindo do arquivo de configuração, na função que lê
/// esse atributo de um <see cref="Book"/>.
/// </summary>
/// <remarks>
/// <para>
/// Decisão de implementação — por que reflexão. O requisito especial exige configurar
/// atributos "sem alterações no código". Três alternativas foram consideradas:
/// </para>
/// <list type="number">
/// <item>
/// <description>
/// Dicionário fixo de funções de acesso indexado por nome: é a opção mais simples e com
/// verificação em tempo de compilação, mas qualquer atributo novo em <see cref="Book"/>
/// exigiria registrar manualmente mais uma entrada — ou seja, alterar código para habilitar
/// uma configuração.
/// </description>
/// </item>
/// <item>
/// <description>
/// Reflexão com cache do <see cref="PropertyInfo"/> (opção adotada): qualquer propriedade
/// pública de <see cref="Book"/> torna-se configurável no mesmo instante em que é declarada.
/// Abre-se mão da verificação em tempo de compilação, compensada pela validação na
/// inicialização do serviço, que falha imediatamente diante de um atributo inexistente.
/// </description>
/// </item>
/// <item>
/// <description>
/// Árvores de expressão compiladas: mesma generalidade da opção 2 com desempenho próximo ao
/// do acesso direto, porém com complexidade substancialmente maior. As instruções da
/// avaliação são explícitas ao afirmar que desempenho isolado não justifica abandonar a
/// solução simples, e que a implementação compreensível por programadores júnior é
/// preferível. Descartada por esse motivo.
/// </description>
/// </item>
/// </list>
/// <para>
/// O cache é um <see cref="ConcurrentDictionary{TKey,TValue}"/> porque o serviço é registrado
/// como singleton e pode ser construído concorrentemente.
/// </para>
/// </remarks>
internal static class BookAttributeAccessor
{
    private static readonly ConcurrentDictionary<string, Func<Book?, object?>> AccessorCache =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Nomes dos atributos de <see cref="Book"/> que podem ser usados na configuração.
    /// </summary>
    public static IReadOnlyList<string> AvailableAttributes { get; } =
        typeof(Book)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Obtém a função de leitura do atributo indicado.
    /// </summary>
    /// <param name="attributeName">Nome do atributo, sem distinção de maiúsculas e minúsculas.</param>
    /// <returns>
    /// Função que extrai o valor do atributo de um livro, devolvendo <see langword="null"/>
    /// quando o próprio livro é nulo.
    /// </returns>
    /// <exception cref="OrdenacaoException">
    /// Lançada quando o nome é vazio ou não corresponde a nenhum atributo de <see cref="Book"/>.
    /// </exception>
    public static Func<Book?, object?> Resolve(string attributeName)
    {
        if (string.IsNullOrWhiteSpace(attributeName))
        {
            throw new OrdenacaoException(
                "A configuração contém um critério de ordenação sem o nome do atributo. " +
                $"Atributos disponíveis: {string.Join(", ", AvailableAttributes)}.");
        }

        return AccessorCache.GetOrAdd(attributeName.Trim(), CreateAccessor);
    }

    private static Func<Book?, object?> CreateAccessor(string attributeName)
    {
        PropertyInfo? property = typeof(Book).GetProperty(
            attributeName,
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

        if (property is null || property.GetIndexParameters().Length > 0)
        {
            throw new OrdenacaoException(
                $"O atributo de ordenação '{attributeName}' não existe em {nameof(Book)}. " +
                $"Atributos disponíveis: {string.Join(", ", AvailableAttributes)}.");
        }

        // O conjunto recebido pode conter elementos nulos: a anotação de nulidade do .NET é
        // uma garantia de compilação, não de execução, e o caso de uso proíbe apenas o
        // conjunto nulo. Sem esta guarda, PropertyInfo.GetValue(null) lançaria
        // TargetException sobre uma propriedade de instância — um detalhe de implementação
        // escapando pela interface pública do serviço, que documenta apenas
        // OrdenacaoException. Devolvendo null, o livro nulo é tratado pela mesma regra dos
        // atributos sem valor em BookValueComparer (decisão de projeto 5.9).
        return book => book is null ? null : property.GetValue(book);
    }
}
