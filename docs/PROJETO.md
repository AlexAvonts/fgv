# Serviço de Ordenação de Livros — Documento de Projeto

**Avaliação Técnica FGV — TIC**
Plataforma: .NET 10 (LTS, versão de produção) · Linguagem: C# · Dezembro de 2026

---

## 1. Objetivo

Projetar e implementar o Serviço de Ordenação descrito no caso de uso, com uma restrição
determinante: **os atributos de ordenação e suas direções devem ser configuráveis por arquivo,
sem qualquer alteração de código**.

O algoritmo de ordenação em si é trivial e resolvido por recursos padrão da plataforma. O
problema real do exercício é de projeto: como tornar a ordenação parametrizável em tempo de
execução sem que essa flexibilidade vaze para a interface pública do serviço.

---

## 2. Diagrama de classes

![Diagrama de classes](uml-class-diagram.png)

O diagrama está organizado em quatro faixas horizontais, que correspondem às camadas lógicas
da solução:

| Faixa | Responsabilidade |
|---|---|
| **Contrato público** | O que o cliente do serviço (CSO) enxerga: `IBooksOrderer`, `Book`, `OrdenacaoException` |
| **Serviço e abstrações** | A implementação do caso de uso e as abstrações das quais ela depende |
| **Configuração** | Tradução do arquivo de configuração em critérios de domínio validados |
| **Estratégia de comparação** | A mecânica de comparação, montada por composição |

---

## 3. Visão geral da arquitetura

O fluxo de uma requisição é direto:

1. `BooksOrderer` recebe, na construção, um `ISortCriteriaProvider` e um `IBookComparerFactory`.
2. O provedor devolve a lista de `SortCriterion` lida do arquivo de configuração.
3. A fábrica converte essa lista em um único `IComparer<Book>`, montado por composição.
4. `Order` aplica esse comparador ao conjunto recebido e devolve uma nova lista ordenada.

```
appsettings.json
      │
      ▼
SortingOptions ──► OptionsSortCriteriaProvider ──► SortCriterion[]
                                                        │
                                                        ▼
                                           BookComparerFactory
                                                        │
                       ┌────────────────────────────────┴───────────────┐
                       ▼                                                ▼
             BookAttributeComparer                            ReverseComparer<Book>
                       └──────────────► CompositeComparer ◄─────────────┘
                                               │
                                               ▼
                                         BooksOrderer.Order
```

### Projetos da solução

| Projeto | Papel |
|---|---|
| `src/FGV.Ordenacao.Core` | Biblioteca com o domínio, o serviço e a infraestrutura de configuração. Não depende de nenhum hospedeiro |
| `src/FGV.Ordenacao.App` | Aplicação de console que demonstra o caso de uso ponta a ponta |
| `tests/FGV.Ordenacao.Tests` | Suíte xUnit que reproduz a tabela do documento de caso de teste |

A separação entre biblioteca e aplicação é deliberada: o serviço precisa ser consumível por
qualquer hospedeiro — console, API web, serviço em segundo plano — sem alteração.

---

## 4. Padrões de projeto aplicados

Nenhum deles foi inventado para este exercício; todos são soluções conhecidas para o problema
que resolvem, conforme pedido pela seção "Estado da Arte" das instruções.

| Padrão | Onde | Por quê |
|---|---|---|
| **Strategy** | `IComparer<Book>` e `BookAttributeComparer` | A regra de comparação é o ponto de variação do sistema. A abstração usada é a da própria BCL, e não uma interface nova |
| **Composite** | `CompositeComparer` | Permite tratar N critérios encadeados como um único comparador. É o que realiza o requisito de "um ou mais atributos" |
| **Decorator** | `ReverseComparer<T>` | A direção descendente passa a ser uma composição, e não um `if` dentro de cada comparador |
| **Factory** | `IBookComparerFactory` / `BookComparerFactory` | Isola a montagem da cadeia do serviço que a consome |
| **Dependency Inversion** | `ISortCriteriaProvider` | O serviço depende da abstração da origem dos critérios, nunca de JSON, arquivo ou caminho |
| **Options Pattern** | `SortingOptions` | Forma padrão do .NET de consumir configuração tipada |

### Por que a BCL em vez de abstrações próprias

As instruções pedem explicitamente o uso de recursos padrão da plataforma. A solução não
declara uma interface própria de comparação: usa `IComparer<Book>`, que já existe, já é
compreendida por qualquer desenvolvedor .NET e já é aceita por `Enumerable.OrderBy`. Da mesma
forma, a ordenação não foi implementada — é a da BCL.

---

## 5. Decisões de projeto

A especificação deixa várias questões em aberto. Abaixo, cada decisão tomada, as alternativas
consideradas e a justificativa.

### 5.1 Como mapear o nome textual do atributo para o valor do objeto

Esta é a decisão central do exercício.

| Alternativa | A favor | Contra |
|---|---|---|
| Dicionário fixo de funções de acesso | Simples, verificado em tempo de compilação, mais rápido | Cada atributo novo em `Book` exige alterar código para habilitar sua configuração |
| **Reflexão com cache de `PropertyInfo`** *(adotada)* | Qualquer propriedade pública torna-se configurável no mesmo instante em que é declarada | Sem verificação em tempo de compilação |
| Árvores de expressão compiladas | Genérica e rápida | Complexidade desproporcional ao problema |

**Escolha: reflexão com cache.** O requisito é configurar "sem alterações no código"; a primeira
alternativa atende à letra do requisito apenas enquanto o modelo não mudar. A terceira foi
descartada pelo próprio enunciado, que afirma que "desempenho sozinho não é uma justificação"
para abandonar a solução simples e que a implementação compreensível por programadores júnior
é preferida.

O custo da reflexão é pago **uma única vez por atributo**, na construção do serviço: o
`PropertyInfo` é resolvido e guardado em cache, e as comparações subsequentes usam o delegado
já pronto. A perda de verificação em tempo de compilação é compensada pela validação na
inicialização descrita em 5.2.

### 5.2 Quando validar a configuração

**Escolha: na construção do serviço (fail-fast).** Os critérios são lidos, validados e
convertidos em um comparador no construtor de `BooksOrderer`. Um atributo inexistente ou uma
direção desconhecida derrubam a inicialização da aplicação com mensagem acionável — que
inclui a lista de atributos válidos —, em vez de falhar na primeira requisição em produção.

Consequência aceita: alterar o arquivo exige recriar o serviço, na prática reiniciar o
processo. O requisito pede ausência de alteração de código, não recarga a quente. Se recarga a
quente passasse a ser necessária, o ponto de extensão já existe: trocar `IOptions<T>` por
`IOptionsMonitor<T>` em `OptionsSortCriteriaProvider`, sem tocar na interface pública.

### 5.3 Comparação de texto: cultura corrente, invariante ou ordinal

**Escolha: `StringComparison.InvariantCulture`.**

- A **cultura corrente** faria o resultado do serviço depender da configuração regional da
  máquina que o executa — inaceitável para um serviço compartilhado, e uma fonte clássica de
  defeitos que só aparecem em produção.
- A comparação **ordinal** é determinística, mas ordena por ponto de código: colocaria todas
  as maiúsculas antes das minúsculas e trataria caracteres acentuados de forma contraintuitiva
  num acervo em português.
- A **cultura invariante** reúne as duas propriedades desejadas: determinismo entre máquinas e
  ordenação linguisticamente correta.

Valores não textuais são comparados pelo `IComparable` que já implementam. O valor **nunca** é
convertido para texto antes de comparar: isso produziria ordem lexicográfica e classificaria,
por exemplo, o ano 999 como maior que 1000. Há teste cobrindo exatamente esse caso.

### 5.4 Estabilidade da ordenação

**Escolha: `Enumerable.OrderBy`, que é estável.** `List<T>.Sort` consome menos memória, mas usa
introsort e é instável: livros que nenhum critério distingue sairiam em ordem imprevisível e o
resultado variaria entre execuções. O caso 3 da tabela de teste contém justamente um empate
(livros 1 e 4 têm o mesmo autor e o mesmo ano), o que torna a estabilidade uma propriedade
observável, não um detalhe acadêmico.

### 5.5 Mutação da entrada

**Escolha: o serviço nunca altera o conjunto recebido.** O caso de uso diz que o serviço
"retorna o conjunto ordenado", não que reordena o conjunto de entrada. `Order` devolve sempre
uma nova lista. Combinado com a imutabilidade de `Book`, isso torna o serviço livre de efeitos
colaterais e seguro para uso concorrente como singleton. Há teste verificando que a coleção
de entrada permanece intacta.

### 5.6 Tipos da assinatura pública

**Escolha: `IReadOnlyList<Book> Order(IEnumerable<Book>? books)`.**

- `IEnumerable<Book>` na entrada é o tipo mais permissivo: aceita array, `List<T>`, resultado
  de consulta LINQ ou qualquer outra sequência. A sequência é enumerada uma única vez.
- O parâmetro é declarado anulável de propósito. O caso de teste exige tratar `null`; declarar
  o tipo como não anulável e ainda assim testar `null` seria incoerente com o sistema de tipos.
- `IReadOnlyList<Book>` na saída comunica que o resultado está ordenado e indexável, e que o
  chamador não deve modificá-lo.

### 5.7 Nomenclatura

**Escolha: seguir o diagrama UML fornecido, ajustado às convenções do .NET.**

O material da avaliação é inconsistente: o diagrama UML usa inglês (`BooksOrderer`, `Book`,
`title`) e o documento de caso de teste cita `OrdenacaoLivros` e `OrdenacaoException`. O
diagrama é o contrato formal, portanto prevalece. As adaptações foram:

| No UML | Na solução | Motivo |
|---|---|---|
| `br.fgv` | `FGV.Ordenacao.*` | Convenção de namespaces do .NET é PascalCase |
| `order(books)` | `Order(books)` | Convenção de nomenclatura do .NET para métodos |
| `title`, `authorName` | `Title`, `AuthorName` | Propriedades públicas em PascalCase |
| — | `OrdenacaoException` | **Mantido em português**: o caso de teste o exige literalmente |

A interface ganhou o prefixo `I` (`IBooksOrderer`), também por convenção da plataforma. O nome
`BooksOrderer` foi preservado para a classe concreta.

### 5.8 Casos não especificados

| Situação | Comportamento adotado | Raciocínio |
|---|---|---|
| Conjunto `null` | Lança `OrdenacaoException` | Exigido pelo caso de teste |
| Conjunto vazio | Devolve conjunto vazio | Exigido pelo caso de teste; não é erro |
| Nenhum critério configurado | Devolve na ordem original | Uma configuração sem critérios é a instrução válida "não reordenar". Só o conjunto nulo foi definido como falha |
| Elemento `null` dentro do conjunto | Agrupado no início do resultado | O caso de uso proíbe o conjunto nulo, não elementos nulos. Descartá-los perderia dados; lançar exceção extrapolaria o especificado |
| Atributo com valor `null` | Ordena antes dos valores preenchidos | Coerente com o comportamento padrão de `Comparer<T>.Default` |
| Atributo inexistente na configuração | `OrdenacaoException` na inicialização, com a lista de atributos válidos | Ver 5.2 |
| Direção inválida na configuração | `OrdenacaoException` na inicialização | A conversão é feita manualmente, e não pelo vinculador de configuração, justamente para produzir essa mensagem |
| `appsettings.json` ausente | A aplicação roda e informa que não há critérios | O arquivo é opcional por padrão no host do .NET, e os critérios podem vir de variáveis de ambiente. A aplicação imprime explicitamente que nenhum critério foi configurado, de modo que a situação não passa despercebida |

### 5.10 Códigos de saída da aplicação

A aplicação de demonstração nunca deixa escapar um rastreamento de pilha por erro de
operação. Ela distingue três desfechos, porque a causa e a correção são diferentes em cada um:

| Código | Situação | Tratamento |
|---|---|---|
| `0` | Execução bem-sucedida | — |
| `1` | Configuração lida, mas com conteúdo inválido — atributo inexistente, direção desconhecida | `OrdenacaoException` capturada; mensagem em `stderr` indicando o que corrigir |
| `2` | Arquivo de configuração ilegível — JSON sintaticamente inválido | `InvalidDataException` capturada. Essa falha ocorre dentro do provedor de configuração do .NET, antes de qualquer código deste projeto rodar, e por isso não chega como `OrdenacaoException` |

### 5.9 Formato do arquivo de configuração

**Escolha: `appsettings.json` consumido pelo Options Pattern.**

Alternativas consideradas: ler o arquivo JSON diretamente (reimplementaria o que a plataforma
já oferece, contrariando a seção "Uso de Elementos Padrões") e usar o antigo `App.config`
(sintaxe XML mais pobre para listas e sem sobreposição por ambiente).

Com o Options Pattern, o serviço herda sem código adicional toda a cadeia de provedores do
host: `appsettings.json`, arquivos por ambiente, variáveis de ambiente e argumentos de linha
de comando. Um operador pode, por exemplo, sobrepor um critério por variável de ambiente sem
editar arquivo algum.

A direção é lida como texto e convertida manualmente, aceitando `Ascending`/`Asc` e
`Descending`/`Desc`, sem distinção de maiúsculas e minúsculas, e produzindo uma mensagem de
erro clara quando o valor é desconhecido.

---

## 6. Como configurar a ordenação

Edite `src/FGV.Ordenacao.App/appsettings.json` — ou o `appsettings.json` ao lado do executável
publicado. **Nenhuma recompilação é necessária.**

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

- `Attribute`: qualquer propriedade pública de `Book` — `Title`, `AuthorName`, `EditionYear`.
  Não distingue maiúsculas de minúsculas.
- `Direction`: `Ascending`, `Asc`, `Descending` ou `Desc`. Se omitida, assume-se ascendente.
- A ordem dos itens é a ordem de precedência: o primeiro desempata, o segundo resolve os
  empates do primeiro, e assim por diante.

---

## 7. Testes

A suíte reproduz integralmente a tabela do documento "Caso de Teste – Serviço de Ordenação".

| Caso do documento | Saída esperada | Teste |
|---|---|---|
| Título ascendente | Livros 3, 4, 1, 2 | `Order_PorTituloAscendente_DeveRetornarLivros3412` |
| Autor asc. / Título desc. | Livros 1, 4, 3, 2 | `Order_PorAutorAscendenteETituloDescendente_DeveRetornarLivros1432` |
| Edição desc. / Autor desc. / Título asc. | Livros 4, 1, 3, 2 | `Order_PorEdicaoEAutorDescendentesETituloAscendente_DeveRetornarLivros4132` |
| Nulo | `OrdenacaoException` | `Order_ComConjuntoNulo_DeveLancarOrdenacaoException` |
| Conjunto vazio | Conjunto vazio | `Order_ComConjuntoVazio_DeveRetornarConjuntoVazio` |

Os mesmos três casos de ordenação são executados uma segunda vez em
`ConfigurationDrivenSortingTests`, montando o serviço a partir de **JSON**, pela mesma via que
a aplicação usa. Essa duplicação é intencional: é a prova executável de que os resultados são
alcançáveis **apenas por configuração**, que é o requisito especial do caso de uso.

A suíte cobre ainda: comparação numérica do ano de edição, imutabilidade da entrada,
estabilidade diante de empate total, configuração vazia, atributo inexistente, direção
inválida e nome de atributo em caixa diferente.

---

## 8. Como executar

Pré-requisito: **.NET SDK 10.0** ou superior. Nenhuma dependência de IDE.

```bash
# da raiz da solução
dotnet test          # executa a suíte completa
dotnet run --project src/FGV.Ordenacao.App
```

Para gerar um pacote autocontido, que roda sem .NET instalado na máquina do avaliador:

```bash
dotnet publish src/FGV.Ordenacao.App -c Release -r win-x64 --self-contained true -o publish
```

Todas as dependências externas são pacotes oficiais da Microsoft (`Microsoft.Extensions.*`),
restaurados pelo NuGet e incluídos na publicação.

---

## 9. Limitações conhecidas e evolução

| Limitação | Caminho de evolução |
|---|---|
| Alterar a configuração exige reiniciar o processo | Trocar `IOptions<T>` por `IOptionsMonitor<T>` em `OptionsSortCriteriaProvider` |
| O serviço é específico de `Book` | Generalizar para `IOrderer<T>`; a estrutura de comparadores já é agnóstica, apenas `BookAttributeAccessor` é tipado |
| Ordenação em memória | Para volumes que não cabem em memória, o mesmo contrato comportaria uma implementação que delegue a ordenação ao banco de dados |
| Reflexão a cada leitura de atributo | Se um perfil de execução demonstrar que isso é gargalo real, trocar o delegado de reflexão por expressão compilada — alteração interna a uma classe, sem impacto no contrato |

---

## 10. Aderência às instruções

| Exigência | Como foi atendida |
|---|---|
| Clareza e facilidade de manutenção | Classes pequenas, de responsabilidade única, sem heranças profundas nem metaprogramação além da leitura de propriedade |
| Documentação | Comentários XML em todos os elementos públicos; comentários explicativos apenas onde o código não se explica, e sempre registrando a decisão tomada |
| Correção | A suíte reproduz todos os casos do documento de teste |
| Uso de elementos padrões | `IComparer<T>`, `Enumerable.OrderBy`, `Comparer<T>.Default`, Options Pattern, injeção de dependência — nada reimplementado |
| Uso de frameworks | Apenas pacotes oficiais `Microsoft.Extensions.*`, restaurados via NuGet |
| Desacoplamento | A interface pública não menciona configuração, comparadores nem tipos de biblioteca externa |
| Estado da arte | Padrões consagrados, nomeados e justificados na seção 4 |
| Plataforma | .NET 10, versão de produção (LTS), sem dependência residual de IDE |
