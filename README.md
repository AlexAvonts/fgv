# Serviço de Ordenação de Livros — Avaliação Técnica FGV

Serviço que ordena um conjunto de livros por **um ou mais atributos**, cada um com sua própria
direção, definidos **em arquivo de configuração e sem alteração de código**.

Plataforma: **.NET 10 (LTS)** · Linguagem: **C#**

O desenho da solução, os padrões aplicados e a justificativa de cada decisão de implementação,
com as alternativas consideradas, estão em **[docs/PROJETO.md](docs/PROJETO.md)**.

---

## Pré-requisito

[.NET SDK 10.0](https://dotnet.microsoft.com/download) ou superior. Nenhuma dependência de IDE.

```powershell
dotnet --version
```

Deve retornar `10.x`.

## Início rápido

```powershell
cd C:\Projetos\FGV\FGV.Ordenacao
dotnet test
dotnet run --project src\FGV.Ordenacao.App
```

Esperado: **23 testes passando** e a aplicação imprimindo o conjunto ordenado.

> Os comandos abaixo estão em PowerShell. Em Linux ou macOS, troque apenas as barras
> invertidas por barras normais.

---

## 1. Suíte de testes

```powershell
dotnet test
```

```
Passed!  -  Failed: 0, Passed: 23, Skipped: 0, Total: 23
```

Para ver o nome de cada teste executado:

```powershell
dotnet test --logger "console;verbosity=normal"
```

### Correspondência com o documento de caso de teste

| Caso do documento | Saída esperada | Teste |
|---|---|---|
| Título ascendente | Livros 3, 4, 1, 2 | `Order_PorTituloAscendente_DeveRetornarLivros3412` |
| Autor asc. / Título desc. | Livros 1, 4, 3, 2 | `Order_PorAutorAscendenteETituloDescendente_DeveRetornarLivros1432` |
| Edição desc. / Autor desc. / Título asc. | Livros 4, 1, 3, 2 | `Order_PorEdicaoEAutorDescendentesETituloAscendente_DeveRetornarLivros4132` |
| Nulo | `OrdenacaoException` | `Order_ComConjuntoNulo_DeveLancarOrdenacaoException` |
| Conjunto vazio | Conjunto vazio | `Order_ComConjuntoVazio_DeveRetornarConjuntoVazio` |

Os três casos de ordenação são executados **duas vezes**: em `BooksOrdererTests`, com critérios
definidos em código, e em `ConfigurationDrivenSortingTests`, com os critérios vindos de JSON
pela mesma via que a aplicação usa. A segunda suíte é a verificação do requisito especial do
caso de uso.

Os testes restantes cobrem comparação numérica do ano, ordem linguística de títulos acentuados,
imutabilidade da entrada, estabilidade da ordenação, configuração vazia, atributo inexistente,
direção inválida, direção fora do enumerado, elemento nulo dentro do conjunto (nas duas
direções), imutabilidade do provedor em memória e atributo em caixa diferente.

---

## 2. Aplicação de demonstração

```powershell
dotnet run --project src\FGV.Ordenacao.App
```

Com a configuração que acompanha o repositório (`Title` ascendente, `AuthorName` ascendente),
a saída reproduz o **fluxo básico do caso de uso** — Livros **3, 4, 1, 2**:

```
=== Serviço de Ordenação de Livros — FGV ===

Critérios lidos de appsettings.json (seção 'Sorting'):
  1. Title (Ascending)
  2. AuthorName (Ascending)

Conjunto recebido:
  Java How to Program                                | Deitel & Deitel      | 2007
  Patterns of Enterprise Application Architecture    | Martin Fowler        | 2002
  Head First Design Patterns                         | Elisabeth Freeman    | 2004
  Internet & World Wide Web: How to Program          | Deitel & Deitel      | 2007

Conjunto ordenado:
  Head First Design Patterns                         | Elisabeth Freeman    | 2004
  Internet & World Wide Web: How to Program          | Deitel & Deitel      | 2007
  Java How to Program                                | Deitel & Deitel      | 2007
  Patterns of Enterprise Application Architecture    | Martin Fowler        | 2002

Conjunto vazio: 0 livro(s) retornado(s).
Conjunto nulo: OrdenacaoException — O conjunto de livros a ordenar não pode ser nulo (pré-condição do caso de uso).
```

As duas últimas linhas correspondem às duas últimas linhas da tabela do caso de teste.

---

## 3. Alterar a ordenação sem recompilar

Este é o **requisito especial** do caso de uso. Para demonstrá-lo de forma inequívoca, compile
uma vez e edite o arquivo de configuração que fica ao lado do executável:

```powershell
dotnet build -c Release
$app = "src\FGV.Ordenacao.App\bin\Release\net10.0"
```

### Qual arquivo editar

| Arquivo | Efeito |
|---|---|
| `$app\appsettings.json` | É o arquivo **ao lado do `.exe`**. Editar aqui e rodar o executável **não recompila nada** — é esta a demonstração do requisito |
| `src\FGV.Ordenacao.App\appsettings.json` | É o **código-fonte** versionado. Editar aqui também funciona, mas exige `dotnet build` ou `dotnet run` para que a cópia chegue ao executável |

### Caso 2 — Autor ascendente, Título descendente

```powershell
notepad "$app\appsettings.json"
```

```json
{
  "Sorting": {
    "Criteria": [
      { "Attribute": "AuthorName", "Direction": "Ascending"  },
      { "Attribute": "Title",      "Direction": "Descending" }
    ]
  }
}
```

```powershell
& "$app\FGV.Ordenacao.App.exe"
```

Esperado: **Livros 1, 4, 3, 2** — `Java How to Program`, `Internet & World Wide Web`,
`Head First Design Patterns`, `Patterns of Enterprise Application Architecture`.

### Caso 3 — Edição descendente, Autor descendente, Título ascendente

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

```powershell
& "$app\FGV.Ordenacao.App.exe"
```

Esperado: **Livros 4, 1, 3, 2**. Este é o caso mais exigente: os livros 1 e 4 empatam em
edição e em autor, e só o terceiro critério decide a ordem entre eles.

### Sintaxe aceita na configuração

| Campo | Valores |
|---|---|
| `Attribute` | Qualquer propriedade pública de `Book`: `Title`, `AuthorName`, `EditionYear`. Não distingue maiúsculas de minúsculas; espaços em volta são ignorados |
| `Direction` | `Ascending`, `Asc`, `Descending`, `Desc`, em qualquer caixa. Se omitido, assume-se ascendente |

A ordem dos itens em `Criteria` é a ordem de precedência: o primeiro desempata, o segundo
resolve os empates do primeiro, e assim por diante. Uma lista vazia, ou a ausência da seção
`Sorting`, preserva a ordem original do conjunto.

---

## 4. Tratamento de erro

A aplicação nunca deixa escapar um rastreamento de pilha por erro de operação.

### Atributo inexistente

```json
{ "Sorting": { "Criteria": [ { "Attribute": "Editora", "Direction": "Ascending" } ] } }
```

```powershell
& "$app\FGV.Ordenacao.App.exe"
$LASTEXITCODE
```

```
Erro de configuração: O atributo de ordenação 'Editora' não existe em Book.
Atributos disponíveis: AuthorName, EditionYear, Title.
Revise a seção 'Sorting' do arquivo appsettings.json.
```

`$LASTEXITCODE` = **1**

### Direção inválida

```json
{ "Sorting": { "Criteria": [ { "Attribute": "Title", "Direction": "crescente" } ] } }
```

Mensagem equivalente, listando os valores aceitos. `$LASTEXITCODE` = **1**

### JSON malformado

Remova uma chave de fechamento do arquivo e execute:

```
Arquivo de configuração ilegível: Expected depth to be zero at the end of the JSON
payload. There is an open JSON object or array that should be closed. LineNumber: 0 |
BytePositionInLine: 44.
Verifique se appsettings.json é um JSON válido.
```

`$LASTEXITCODE` = **2**

### Códigos de saída

| Código | Significado |
|---|---|
| `0` | Execução bem-sucedida |
| `1` | Arquivo lido, conteúdo inválido (atributo inexistente, direção desconhecida) |
| `2` | Arquivo ilegível (JSON sintaticamente inválido) |

A distinção entre 1 e 2 é deliberada: a correção exigida do operador é diferente em cada caso.

### Restaurar a configuração original

```powershell
Copy-Item src\FGV.Ordenacao.App\appsettings.json "$app\appsettings.json" -Force
```

---

## 5. Gerar um pacote distribuível

**Dependente do runtime** (exige .NET 10 instalado na máquina de destino):

```powershell
dotnet publish src\FGV.Ordenacao.App -c Release -o publish\fd
& "publish\fd\FGV.Ordenacao.App.exe"
```

**Autocontido** (roda sem .NET instalado — cerca de 78 MB):

```powershell
dotnet publish src\FGV.Ordenacao.App -c Release -r win-x64 --self-contained true -o publish\sc
& "publish\sc\FGV.Ordenacao.App.exe"
```

Em ambos os casos o `appsettings.json` acompanha o executável e continua sendo o ponto de
configuração. Todas as dependências externas são pacotes oficiais da Microsoft
(`Microsoft.Extensions.*`), restaurados pelo NuGet e incluídos na publicação.

---

## 6. Problemas comuns

**"Editei o `appsettings.json` do código-fonte, rodei `dotnet run` e nada mudou."**
O projeto usa `CopyToOutputDirectory=PreserveNewest`. Se você já tinha editado a cópia dentro
de `bin`, ela ficou mais recente que a do código-fonte e **não é sobrescrita** pelo build.
Restaure com o comando do fim da seção 4.

**"O executável não encontra o `appsettings.json`."**
Não deveria acontecer: a raiz de conteúdo é fixada no diretório do executável, e não no
diretório de trabalho do processo, justamente para que a aplicação possa ser iniciada de
qualquer caminho. Se o arquivo realmente não existir, a aplicação roda e informa que nenhum
critério foi configurado.

**Caracteres acentuados aparecem corrompidos.**
A aplicação declara UTF-8 na saída do console. Se ainda assim houver corrupção, o terminal
está forçando outra página de código; `chcp 65001` antes de executar resolve.

---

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
    └── uml-class-diagram.png    diagrama de classes UML
```

## Contrato público

```csharp
public interface IBooksOrderer
{
    IReadOnlyList<Book> Order(IEnumerable<Book>? books);
}

public sealed record Book(string Title, string AuthorName, int EditionYear);
```

Conjunto nulo lança `OrdenacaoException`; conjunto vazio devolve conjunto vazio.

---

## Resultado esperado de uma validação completa

| Verificação | Esperado |
|---|---|
| `dotnet build -c Release` | 0 erros, 0 warnings |
| `dotnet test` (Debug e Release) | 23/23 |
| Caso 1 / 2 / 3 via configuração | 3,4,1,2 · 1,4,3,2 · 4,1,3,2 |
| Conjunto vazio | 0 livros, sem erro |
| Conjunto nulo | `OrdenacaoException` |
| Erros de configuração | Mensagem acionável, exit 1 ou 2, sem rastreamento de pilha |
| Publicação (ambos os modos) | Executa e produz a mesma saída |
