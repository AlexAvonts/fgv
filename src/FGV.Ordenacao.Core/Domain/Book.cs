namespace FGV.Ordenacao.Core.Domain;

/// <summary>
/// Representa um livro submetido ao serviço de ordenação.
/// </summary>
/// <remarks>
/// <para>
/// Decisão de implementação: o tipo é um <c>record</c> selado e imutável. O caso de uso
/// estabelece que o serviço devolve o conjunto ordenado, e não que ele altera os livros
/// recebidos; a imutabilidade torna essa garantia estrutural em vez de apenas documental
/// e dispensa qualquer sincronização em cenários concorrentes.
/// </para>
/// <para>
/// Os atributos reproduzem o diagrama UML fornecido (<c>title</c>, <c>authorName</c>,
/// <c>editionYear</c>), convertidos para PascalCase conforme a convenção de nomenclatura
/// do .NET. Os nomes públicos destas propriedades são o vocabulário aceito pelo arquivo
/// de configuração do serviço.
/// </para>
/// </remarks>
/// <param name="Title">Título do livro.</param>
/// <param name="AuthorName">Nome do autor do livro.</param>
/// <param name="EditionYear">Ano da edição do livro.</param>
public sealed record Book(string Title, string AuthorName, int EditionYear);
