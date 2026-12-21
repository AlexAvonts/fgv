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
da solução. Caixas em bege são tipos da biblioteca padrão do .NET, não código deste projeto:

| Faixa | Responsabilidade |
|---|---|
| **Contrato público** | O que o cliente do serviço (CSO) enxerga: `IBooksOrderer`, `Book`, `OrdenacaoException` |
| **Serviço e abstrações** | A implementação do caso de uso e as abstrações das quais ela depende |
| **Mecânica e configuração** | A leitura de atributos por nome, a regra de comparação de valores e a tradução do arquivo de configuração em critérios validados |
| **Composição e uso programático** | O registro das implementações no contêiner de injeção de dependência e o provedor alternativo, usado quando os critérios vêm de código em vez de arquivo |

---

## 3. Visão geral da arquitetura

O fluxo é direto:

1. `BooksOrderer` recebe, na construção, um `ISortCriteriaProvider`.
2. O provedor devolve a lista de `SortCriterion` lida do arquivo de configuração.
3. Ainda no construtor, cada critério vira um *passo* — o nome do atributo é resolvido numa
   função de leitura e guardado junto da direção. É aqui que a configuração é validada.
4. `Order` traduz os passos numa cadeia `OrderBy` → `ThenBy` do LINQ e devolve uma nova lista.

```
appsettings.json
      │
      ▼
SortingOptions ──► OptionsSortCriteriaProvider ──► SortCriterion[]
                                                        │
                        BookAttributeAccessor (reflexão)│
                                   └────────────────────┤
                                                        ▼
                                             SortStep[]  (plano validado)
                                                        │
                                                        ▼
                     BooksOrderer.Order:  OrderBy / OrderByDescending
                                            └─► ThenBy / ThenByDescending  (× N-1)
                                                        │
                                            BookValueComparer.Instance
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

As instruções pedem padrões "sempre que apropriado" e, logo em seguida, que não se invente
solução própria quando já existe uma conhecida e comprovada. As duas frases puxam na mesma
direção: **o padrão só entra onde a plataforma não resolve.**

| Padrão | Onde | Por quê |
|---|---|---|
| **Dependency Inversion** | `ISortCriteriaProvider` | O serviço depende da abstração da origem dos critérios, nunca de JSON, arquivo ou caminho. É o que sustenta o requisito de desacoplamento |
| **Options Pattern** | `SortingOptions` + `OptionsSortCriteriaProvider` | Forma padrão do .NET de consumir configuração tipada |
| **Strategy** | `BookValueComparer` | A regra de comparação de valores é o único ponto de variação que a BCL não cobre. A abstração usada é `IComparer<T>`, da própria BCL, e a instância é criada por `Comparer<T>.Create` — nenhuma classe nova |

### Os padrões que foram deliberadamente NÃO usados

Uma primeira versão desta solução montava a ordenação multi-critério compondo
`IComparer<Book>`: um comparador por atributo (Strategy), um decorador de inversão para a
direção descendente (Decorator) e um encadeador para a precedência entre critérios
(Composite).

**Esse desenho foi descartado.** Ele é correto e os padrões são legítimos, mas reimplementa
exatamente o que `OrderBy` / `OrderByDescending` / `ThenBy` / `ThenByDescending` já fazem —
e as instruções são explícitas:

> Projetos não devem envolver a criação de novo código se o efeito pode ser conseguido
> adequadamente, utilizando as instalações nos pacotes .Net Framework padrão.

Aplicar Composite e Decorator para obter um efeito que o framework entrega pronto é padrão
pelo padrão. A versão atual eliminou três classes (`BookAttributeComparer`,
`ReverseComparer<T>`, `CompositeComparer`) e a fábrica que as montava, sem perder nenhum
requisito. Ver a decisão 5.4.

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
convertidos num plano de ordenação no construtor de `BooksOrderer`. Um atributo inexistente ou uma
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

**Essa decisão tem uma dependência de build que precisa ser respeitada.** A cultura invariante
só é linguística enquanto o ICU estiver disponível no pacote. Habilitar
`InvariantGlobalization` — opção comum para reduzir o tamanho de publicações autocontidas —
faria `StringComparison.InvariantCulture` degradar silenciosamente para comparação ordinal,
anulando esta decisão sem quebrar a compilação. Por isso a opção está explicitamente
**desabilitada** em `Directory.Build.props`, com comentário indicando o motivo, e protegida
pelo teste `Order_ComTitulosAcentuados_DeveUsarOrdemLinguistica`.

### 5.4 Como aplicar vários critérios: LINQ ou comparadores compostos

Esta é a decisão com maior impacto sobre a quantidade de código escrito.

| Alternativa | A favor | Contra |
|---|---|---|
| Compor `IComparer<Book>` com Strategy + Decorator + Composite | Produz um comparador reutilizável fora do LINQ (`Array.Sort`, `SortedSet<T>`); padrões nomeáveis | **Reimplementa o que `ThenBy` já faz.** Três classes e uma fábrica de código novo |
| **`OrderBy` / `OrderByDescending` + `ThenBy` / `ThenByDescending`** *(adotada)* | É a facilidade nativa da plataforma para exatamente este problema: N chaves, direção independente por chave, ordenação estável. Zero código de infraestrutura | O artefato intermediário é uma expressão LINQ, não um `IComparer<Book>` isolado |

**Escolha: a cadeia LINQ.** A primeira alternativa chegou a ser implementada e foi removida.
Ela é defensável como exercício de padrões, mas colide frontalmente com duas instruções da
avaliação:

> Projetos não devem envolver a criação de novo código se o efeito pode ser conseguido
> adequadamente, utilizando as instalações nos pacotes .Net Framework padrão.

> Não invente seu próprio projeto, quando já existe solução conhecida e comprovada.

`IOrderedEnumerable<T>` **é** a solução conhecida e comprovada para ordenação multi-chave.
Encapsular o mesmo comportamento em classes próprias seria aplicar padrão pelo padrão.

O argumento a favor dos comparadores — reutilizá-los fora do LINQ — não tem respaldo em
nenhum requisito. É especulação sobre uso futuro, e o enunciado é claro ao preferir a
implementação simples. Se essa necessidade aparecer, converter o plano de ordenação em um
`IComparer<Book>` é uma mudança interna a `BooksOrderer`, invisível para a interface pública.

O que sobreviveu de código próprio foi apenas o que a plataforma não oferece: a resolução do
atributo por nome (5.1) e a regra de comparação de valores (5.3). Esta última sequer declara
uma classe — usa `Comparer<T>.Create`, a fábrica da BCL.

### 5.5 Estabilidade da ordenação

**Escolha: a cadeia `OrderBy`/`ThenBy`, que é estável.** `List<T>.Sort` consome menos memória, mas usa
introsort e é instável: livros que nenhum critério distingue sairiam em ordem imprevisível e o
resultado variaria entre execuções. O caso 3 da tabela de teste contém justamente um empate
(livros 1 e 4 têm o mesmo autor e o mesmo ano), o que torna a estabilidade uma propriedade
observável, não um detalhe acadêmico.

### 5.6 Mutação da entrada

**Escolha: o serviço nunca altera o conjunto recebido.** O caso de uso diz que o serviço
"retorna o conjunto ordenado", não que reordena o conjunto de entrada. `Order` devolve sempre
uma nova lista. Combinado com a imutabilidade de `Book`, isso torna o serviço livre de efeitos
colaterais e seguro para uso concorrente como singleton. Há teste verificando que a coleção
de entrada permanece intacta.

### 5.7 Tipos da assinatura pública

**Escolha: `IReadOnlyList<Book> Order(IEnumerable<Book>? books)`.**

- `IEnumerable<Book>` na entrada é o tipo mais permissivo: aceita array, `List<T>`, resultado
  de consulta LINQ ou qualquer outra sequência. A sequência é enumerada uma única vez.
- O parâmetro é declarado anulável de propósito. O caso de teste exige tratar `null`; declarar
  o tipo como não anulável e ainda assim testar `null` seria incoerente com o sistema de tipos.
- `IReadOnlyList<Book>` na saída comunica que o resultado está ordenado e indexável, e que o
  chamador não deve modificá-lo.

### 5.8 Nomenclatura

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

### 5.9 Casos não especificados

| Situação | Comportamento adotado | Raciocínio |
|---|---|---|
| Conjunto `null` | Lança `OrdenacaoException` | Exigido pelo caso de teste |
| Conjunto vazio | Devolve conjunto vazio | Exigido pelo caso de teste; não é erro |
| Nenhum critério configurado | Devolve na ordem original | Uma configuração sem critérios é a instrução válida "não reordenar". Só o conjunto nulo foi definido como falha |
| Elemento `null` dentro do conjunto | Tratado como atributo sem valor: agrupado antes dos livros preenchidos na direção ascendente e depois deles na descendente | O caso de uso proíbe o conjunto nulo, não elementos nulos. Descartá-los perderia dados; lançar exceção extrapolaria o especificado. Submetê-lo à mesma regra do atributo sem valor evita uma terceira regra de ordenação |
| Atributo com valor `null` | Ordena antes dos valores preenchidos — e depois deles quando a direção é descendente, porque a inversão é aplicada pelo próprio `OrderByDescending` | Coerente com o comportamento padrão de `Comparer<T>.Default` |
| Atributo inexistente na configuração | `OrdenacaoException` na inicialização, com a lista de atributos válidos | Ver 5.2 |
| Direção inválida na configuração | `OrdenacaoException` na inicialização | A conversão é feita manualmente, e não pelo vinculador de configuração, justamente para produzir essa mensagem |
| Direção fora de `SortDirection` no uso programático | `OrdenacaoException` na inicialização | C# permite converter qualquer inteiro para um tipo enumerado. Sem validação, o valor cairia no ramo descendente por ser apenas "diferente de `Ascending`": a mesma entrada inválida seria recusada vinda do arquivo e aceita vinda da API |
| `appsettings.json` ausente | A aplicação roda e informa que não há critérios | O arquivo é opcional por padrão no host do .NET, e os critérios podem vir de variáveis de ambiente. A aplicação imprime explicitamente que nenhum critério foi configurado, de modo que a situação não passa despercebida |

### 5.10 Como sinalizar erro: exceção própria ou da plataforma

O mesmo princípio da decisão 5.4 — não criar código que a plataforma já oferece — foi aplicado
aqui e produziu a resposta oposta, porque a especificação se pronuncia.

**O tipo é um requisito nomeado.** O documento de caso de teste determina, para o conjunto
nulo, que o serviço "deve lançar uma `OrdenacaoException`". Não existe tipo com esse nome na
BCL, e as instruções exigem que o serviço passe no caso de teste fornecido. A criação do tipo
não é, portanto, uma escolha de projeto: é o cumprimento literal de um requisito.

| Alternativa | A favor | Contra |
|---|---|---|
| `ArgumentNullException` para o conjunto nulo | Tipo canônico do .NET para argumento nulo | **Reprova no caso de teste fornecido.** E não cobre as falhas de configuração, que não são argumentos |
| `InvalidOperationException` para a configuração | Tipo da BCL, sem código novo | Obrigaria o hospedeiro a capturar dois tipos distintos para a mesma causa — "o serviço não pôde atender" |
| **`OrdenacaoException` para ambos** *(adotada)* | Cumpre o requisito nomeado e unifica, num único `catch`, as duas formas de falha do serviço | Um tipo novo |

Mesmo sem a imposição do enunciado, a escolha se sustentaria: a orientação da Microsoft é
criar exceção própria quando o chamador precisa tratá-la de forma distinta das existentes, e
aqui ele precisa. O serviço falha por duas causas — pré-condição violada pelo cliente e
configuração inválida pelo operador — que, em tipos da BCL, cairiam em exceções diferentes.

**As exceções da plataforma continuam sendo usadas onde cabem.** A linha divisória é quem
cometeu o erro:

| Situação | Quem errou | Exceção lançada |
|---|---|---|
| `new BooksOrderer(null)` | O programador que compôs o serviço — é um defeito, não uma condição de operação | `ArgumentNullException` |
| `AddBooksOrdering(null, …)` | Idem | `ArgumentNullException` |
| `Order(null)` | O cliente do serviço, violando a pré-condição do caso de uso | `OrdenacaoException` |
| Atributo inexistente ou direção inválida na configuração | O operador, no `appsettings.json` | `OrdenacaoException` |
| `appsettings.json` sintaticamente inválido | O operador — mas a falha nasce dentro do provedor de configuração do .NET | `InvalidDataException` (da BCL, apenas capturada) |

A última linha é a prova de que nenhum tipo novo foi criado por hábito: para arquivo ilegível
a plataforma já lança uma exceção adequada, e a aplicação apenas a captura e traduz em
mensagem e código de saída. Ver 5.11.

### 5.11 Códigos de saída da aplicação

A aplicação de demonstração nunca deixa escapar um rastreamento de pilha por erro de
operação. Ela distingue três desfechos, porque a causa e a correção são diferentes em cada um:

| Código | Situação | Tratamento |
|---|---|---|
| `0` | Execução bem-sucedida | — |
| `1` | Configuração lida, mas com conteúdo inválido — atributo inexistente, direção desconhecida | `OrdenacaoException` capturada; mensagem em `stderr` indicando o que corrigir |
| `2` | Arquivo de configuração ilegível — JSON sintaticamente inválido | `InvalidDataException` capturada. Essa falha ocorre dentro do provedor de configuração do .NET, antes de qualquer código deste projeto rodar, e por isso não chega como `OrdenacaoException` |

### 5.12 Formato do arquivo de configuração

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

O arquivo que comanda a ordenação é o `appsettings.json` **que acompanha o executável** —
`src/FGV.Ordenacao.App/bin/<configuração>/net10.0/appsettings.json` durante o
desenvolvimento, ou o arquivo ao lado do binário publicado. Editá-lo e reexecutar o programa
**não exige recompilação alguma**: é essa a demonstração do requisito especial.

O arquivo em `src/FGV.Ordenacao.App/appsettings.json` é o original versionado, copiado para a
pasta de saída pelo build. Alterá-lo também funciona, mas por ser código-fonte exige um
`dotnet build` ou `dotnet run` para que a cópia chegue ao executável.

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

A suíte cobre ainda: comparação numérica do ano de edição, ordem linguística de títulos
acentuados, imutabilidade da entrada, estabilidade diante de empate total, configuração
vazia, atributo inexistente, direção inválida e nome de atributo em caixa diferente.

O teste `Order_ComTitulosAcentuados_DeveUsarOrdemLinguistica` merece destaque: ele é a guarda
da decisão 5.3. Habilitar `InvariantGlobalization` no build removeria o ICU do pacote e faria
`StringComparison.InvariantCulture` degradar para comparação ordinal — a solução continuaria
compilando e todos os demais testes continuariam passando, mas "Árvore" passaria a ser
ordenado depois de "Zebra". Só este teste falha nesse cenário.

---

## 8. Como executar

Pré-requisito: **.NET SDK 10.0** ou superior. Nenhuma dependência de IDE.

```bash
dotnet test                                   # suíte completa
dotnet run --project src/FGV.Ordenacao.App    # demonstração
```

Todas as dependências externas são pacotes oficiais da Microsoft (`Microsoft.Extensions.*`),
restaurados pelo NuGet e incluídos na publicação.

O guia completo — demonstração da troca de ordenação sem recompilar, cenários de erro com os
respectivos códigos de saída e geração do pacote distribuível — está no
[README](../README.md), para não haver duas fontes de verdade sobre execução.

---

## 9. Limitações conhecidas e evolução

| Limitação | Caminho de evolução |
|---|---|
| Alterar a configuração exige reiniciar o processo | Trocar `IOptions<T>` por `IOptionsMonitor<T>` em `OptionsSortCriteriaProvider` |
| O serviço é específico de `Book` | Generalizar para `IOrderer<T>`; apenas `BookAttributeAccessor` e `BookValueComparer` são tipados, e a cadeia LINQ já é genérica |
| Ordenação em memória | Para volumes que não cabem em memória, o mesmo contrato comportaria uma implementação que delegue a ordenação ao banco de dados |
| Reflexão a cada leitura de atributo | Se um perfil de execução demonstrar que isso é gargalo real, trocar o delegado de reflexão por expressão compilada — alteração interna a uma classe, sem impacto no contrato |

---

## 10. Aderência às instruções

| Exigência | Como foi atendida |
|---|---|
| Clareza e facilidade de manutenção | Classes pequenas, de responsabilidade única, sem heranças profundas nem metaprogramação além da leitura de propriedade |
| Documentação | Comentários XML em todos os elementos públicos; comentários explicativos apenas onde o código não se explica, e sempre registrando a decisão tomada |
| Correção | A suíte reproduz todos os casos do documento de teste |
| Uso de elementos padrões | `OrderBy`/`ThenBy` para a ordenação multi-critério, `Comparer<T>.Create` e `Comparer<T>.Default` para a comparação, Options Pattern e injeção de dependência da plataforma, `ArgumentNullException` e `InvalidDataException` onde cabem. Nenhuma facilidade da BCL foi reimplementada — ver 5.4 e 5.10 |
| Uso de frameworks | Apenas pacotes oficiais `Microsoft.Extensions.*`, restaurados via NuGet |
| Desacoplamento | A interface pública não menciona configuração, critérios nem tipos de biblioteca externa |
| Estado da arte | Padrões consagrados onde agregam, e deliberadamente ausentes onde a plataforma já resolve — justificados na seção 4 |
| Plataforma | .NET 10, versão de produção (LTS), sem dependência residual de IDE |
