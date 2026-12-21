# Serviço de Ordenação de Livros — Avaliação Técnica FGV

Serviço que ordena um conjunto de livros por **um ou mais atributos**, cada um com sua própria
direção, definidos **em arquivo de configuração e sem alteração de código**.

Plataforma: **.NET 10 (LTS)** · Linguagem: **C#**

---

## Como executar

Pré-requisito: [.NET SDK 10.0](https://dotnet.microsoft.com/download) ou superior.
Nenhuma dependência de IDE.

```bash
dotnet test                                   # executa a suíte de testes
dotnet run --project src/FGV.Ordenacao.App    # executa a demonstração
```

A demonstração imprime os critérios lidos da configuração, o conjunto recebido, o conjunto
ordenado e os dois casos de borda da tabela de teste (conjunto vazio e conjunto nulo).

> Guia completo de validação, com todos os cenários e saídas esperadas:
> **[docs/COMO-TESTAR.md](docs/COMO-TESTAR.md)**

## Como alterar a ordenação

Edite `src/FGV.Ordenacao.App/appsettings.json`. **Não recompile.**

```json
{
  "Sorting": {
    "Criteria": [
      { "Attribute": "EditionYear", "Direction": "Descending" },
      { "Attribute": "AuthorName",  "Direction": "Descending" },
      { "Attribute": "Title",       "Direction": "Ascending"  }
    ]
  }
}
```

`Attribute` aceita qualquer propriedade pública de `Book` (`Title`, `AuthorName`,
`EditionYear`), sem distinção de maiúsculas e minúsculas. `Direction` aceita
`Ascending`/`Asc` e `Descending`/`Desc`; omitida, assume-se ascendente. A ordem dos itens é a
ordem de precedência.

## Estrutura

```
FGV.Ordenacao/
├── src/
│   ├── FGV.Ordenacao.Core/      biblioteca: domínio, serviço e configuração
│   └── FGV.Ordenacao.App/       aplicação de console + appsettings.json
├── tests/
│   └── FGV.Ordenacao.Tests/     suíte xUnit (tabela do caso de teste)
└── docs/
    ├── PROJETO.md               documento de projeto e decisões
    ├── COMO-TESTAR.md           guia de execução e validação
    ├── uml-class-diagram.png    diagrama de classes UML
    └── enunciado/               material original da avaliação
```

## Documento de projeto

O desenho da solução, os padrões aplicados e **a justificativa de cada decisão de
implementação**, com as alternativas consideradas, estão em
**[docs/PROJETO.md](docs/PROJETO.md)**.

## Contrato público

```csharp
public interface IBooksOrderer
{
    IReadOnlyList<Book> Order(IEnumerable<Book>? books);
}

public sealed record Book(string Title, string AuthorName, int EditionYear);
```

Conjunto nulo lança `OrdenacaoException`; conjunto vazio devolve conjunto vazio.
