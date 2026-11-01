# B108 — Plano: preferências só na criação + checkboxes alinhados à KB (com retração)

Data: 2026-08-31 (v1). Revisão: 2026-10-31 (v2).
Estado: **fechado em 2026-11-01**, depois do smoke na IDE
([2026-11-01-B108-SMOKE-IDE.md](2026-11-01-B108-SMOKE-IDE.md)); v2 aprovada em 2026-10-31,
implementada na mesma sessão do smoke (seções 7 e 7.1). A v1 (2026-08-31) ficou
estacionada de 2026-09-05 a 2026-10-31 e está preservada no anexo, **superada pela v2**.
Correlato de backlog: `Docs/Foundation/06-BACKLOG_v0.1.md` (`B108`).
Checkpoint: `Docs/STATUS_ATUAL_E_PROXIMO_PASSO.md`.

Não misturar com `B082` (sinal de vida no Wizard/Remover), `B121` nem `B136`.

---

## 0. Por que existe a v2

Entre 2026-09-05 e 2026-10-31 entraram no código a sprint `S-B111` (API Object gravado por
último, seam de persistência, diário durável `GxOpenApiBuilder_OperationJournal`, remoção por
fila), o `B110` (barreiras T1/T2 e contrato reconstruído), o `B123` (posse histórica do Folder)
e o `B131`. A reconciliação de 2026-10-31, feita por leitura do código, achou:

- **Seed:** `PrototypeWizardDialog.ApplyWizardPreferences` ainda aplica as preferências de
  geração fora do `if (!_snapshot.ExistingApiContract.HasExistingApi)` que já protege serviços,
  segurança, paginação e mensagens 422. O defeito da seção 1 continua presente.
- **Diário:** `ApiPlanOperationJournalValidator.ValidateInventory` só aceita a ação `Delete` em
  envelope `operationKind=Remove`; Apply e Sync aceitam `Create`, `Update` e `Preserve`. A
  remoção seletiva de objetos dentro do Apply, prevista na v1 (seção 3.3 do anexo), **não cabe**
  no schema vigente.
- **Estado de geração:** `ApiPlanGenerationState` expõe SDTs, Procedures, API Object e
  metadata, mas não «List aplicado» nem «BC aplicado».
- **Inventário da Procedure do Delete (dedução por leitura, não medida na IDE):** desmarcar o
  serviço Delete numa API que já o tem regrava o API Object sem a rota e a metadata com
  `objects.procedures` derivado só dos serviços marcados (`ApiPlanNames` →
  `ApiPlanMetadataFileWriter`). O writer de BC não toca na `proc<Nome>_API_Delete`, que fica na
  KB com o código completo (`BC.Delete()`) e **fora do inventário**; como
  `ApiPlanGeneratedApiRemovalInventory` usa `objects.procedures` quando a lista não está vazia,
  o `Remover API gerada` não a levaria mais. O furo existe hoje, independentemente do `B108`. O
  cenário 9 da seção 6 o comprova ou refuta.

As seis decisões abaixo foram tomadas com o mantenedor em 2026-10-31, uma por vez.

---

## 1. Motivo

Diagnóstico 2026-08-31 na Transaction `NotaFiscal` / `apiNotaFiscal`: após Apply com «Completar
REST via Business Component» **desmarcado**, a reabertura do Wizard **religou** o checkbox porque
a preferência da KB (`GxOpenApiBuilder_Settings`, B068) estava marcada.

Desmarcar BC no Apply significa hoje apenas «não rode o writer nesta passagem»; o Source REST/BC
**permanece**, e a trava B054 (`ThrowIfB054WouldDowngradeRestContract`) recusa rebaixar o
Service Source REST. Ler a API para decidir o checkbox de BC não fecha o ciclo enquanto
desmarcar não retirar o REST/BC.

---

## 2. Decisões de produto (v2, aprovadas em 2026-10-31)

### 2.1 Preferências da KB (inalterada desde a v1)

- Defaults do File `GxOpenApiBuilder_Settings` aplicam-se **somente na criação**
  (`!ExistingApiContract.HasExistingApi`).
- No **reencontro/update**, o Wizard **não** seeda etapas de geração a partir desse File.

### 2.2 Espelho da KB nos checkboxes (decisões 1 e 4)

No reencontro, cada caixa de etapa espelha a KB:

| Caixa | Fonte do espelho no reencontro | Estado possível |
|---|---|---|
| SDTs, Procedures, API Object, Metadata | `ApiPlanGenerationStateReader` (existência e posse) | existente → **marcada e travada**, com texto que aponta para `Remover API gerada`; ausente → livre, sem diálogo |
| Completar REST via BC | Procedures Get, Create e Update próprias (`ReadBusinessComponentProcedureState`, desde 2026-11-01; antes, o Source do API Object por `IsB055ApiObject`) | alguma fora do esqueleto → aplicado: marcada e desmarcável com confirmação (a mistura entra aqui desde 2026-11-01); todas no esqueleto → desmarcada |
| Completar listagem (List) | Source, por `MatchesB070` | aplicado → marcada e desmarcável com confirmação; esqueleto → desmarcada; divergente → **travada** |

- **Divergente** é o estado incoerente que a extensão não sabe completar nem rebaixar com
  segurança: no BC, mistura de esqueleto e REST entre Get, Create e Update; no List, Procedure
  fora do esqueleto num API Object que não está no contrato do List. A caixa mostra «divergente
  da geração; nada será rebaixado», e o Apply segue as recusas atuais.
- **Decisão 4 ajustada em 2026-11-01**, depois do defeito da seção 7.1: o rebaixamento nunca
  acontece sem confirmação, e só é travado no estado incoerente. Edição à mão no Source de uma
  Procedure aplicada **não** é protegida — nem pelo rebaixamento confirmado, nem pelo Apply
  comum, que já regravava essas Procedures confiando na posse. A redação original («nunca
  rebaixa código que a extensão não reconhece») exigiria reconhecer cada versão antiga do
  gerador, que é justamente o que falhou na `apiProduto`.
- **Mistura no BC deixa de travar (decisão do mantenedor, 2026-11-01, opção (a)).** Um abort
  cooperativo pode cair entre duas Procedures rebaixadas; travado, o misto ficava sem saída pelo
  Wizard. Agora conta como aplicado: um Apply comum reaplica o REST, e desmarcar com confirmação
  completa o rebaixamento. No BC, o estado divergente deixa de existir; no List, continua.
  Complemento: a trava B054 não dispara com Get, Create e Update em esqueleto, porque um API REST
  sobre esqueletos já está com o trio quebrado e gravar o B054 restaura a coerência
  (`ApiPlanApiObjectWriter`, preflight e `SavePreparedApiObject`). É afrouxamento de regra
  normativa, restrito a esse estado e conferido contra o código.
- O contrato de configuração (serviços, paths, segurança, paginação, required, filtros,
  hierarquia) continua vindo da API/metadata.
- Com contrato reconstruído (`B110`), o espelho continua vindo do Source; a confirmação T2
  governa as seções do contrato, não o estado das etapas, e não muda.

### 2.3 Apply alinha a KB à escolha (decisões 1, 2 e 3)

O `B108` **não remove objetos inteiros**. Apagar objeto é papel do `Remover API gerada`, que já
tem intenção, fila, orçamento, posse histórica do Folder (`B123`) e recuperação. Toda escrita da
retração é `Save` com ação `Update`, e o diário não muda de schema.

| Caixa | Ligada no Apply | Desligada no Apply (se na abertura estava aplicada) |
|---|---|---|
| Completar listagem (List) | aplicar / manter List real (B070) | **rebaixar** a Procedure e a rota do List ao esqueleto `B050` |
| Completar REST via BC | aplicar / manter REST/BC | **rebaixar** Get/Create/Update ao esqueleto; API Object volta ao Source `B054` |
| Delete | acoplado a BC (já na API ou marcado na sessão) | o **endpoint** some do API Object; a `proc<Nome>_API_Delete` é **rebaixada ao esqueleto `B100`** e continua em `objects.procedures` enquanto existir com posse da API |

- «Delete some com BC» significa que **o endpoint some**, não a Procedure. A Procedure
  rebaixada não executa `BC.Delete()`, é levada pelo `Remover API gerada` quando a API inteira
  for removida e é reaproveitada pelo reencontro se o Delete for marcado de novo.
- A mesma regra vale para desmarcar só o serviço Delete numa API com BC, e fecha o furo de
  inventário descrito na seção 0.
- Preservar sempre: SDTs compartilhados `GxOpenAPI`, propriedade Business Component da
  Transaction, Folder.

### 2.4 Confirmação ao desmarcar (inalterada desde a v1)

Ao **desmarcar** uma caixa que na abertura refletia «aplicado»:

1. MessageBox descrevendo o rebaixamento que o Apply fará.
2. Sim / Não; **default Não**.
3. Não → a caixa volta a marcada.
4. Sim → permanece desmarcada; o Apply executa a retração.

Desmarcar etapa que ainda não está aplicada na KB → sem diálogo. Os textos podem passar de
«completar ao concluir» para «usar / não usar», desde que a semântica fique clara.

### 2.5 Cascata ao desmarcar (decisão 1)

Restrita às etapas que a v2 rebaixa:

- BC ↓ → Delete (endpoint some; Procedure rebaixada).
- List ↓ → só a própria etapa.
- Marcar Delete com BC desligado → religa BC (comportamento já existente).

As cascatas da v1 que partiam de SDTs, Procedures, API Object ou Metadata deixam de existir,
porque essas caixas ficam travadas quando o objeto existe.

---

## 3. Ordem de implementação

1. **Seed** — `ApplyWizardPreferences` aplica as preferências de geração **somente** sob
   `!HasExistingApi`; `_applyBusinessComponentWhenReady` não nasce da preferência no reencontro;
   Delete existente ainda pode exigir BC via `RequestApplyBusinessComponentForDelete`.
2. **Espelho** — popular as caixas pela tabela da seção 2.2, com estado travado para objeto
   existente e para Source divergente.
3. **Intenção de retração (decisão 3)** — o `ApiPlan` ganha uma intenção explícita por etapa
   (BC, List, Delete), definida **somente** pelo «Sim» do diálogo da seção 2.4. Com a intenção,
   os writers fazem o caminho consciente de rebaixamento. Sem ela, a trava
   `ThrowIfB054WouldDowngradeRestContract` e as recusas «B070 bloqueado» / `B050` continuam
   exatamente como estão, com as mesmas mensagens.
4. **Ordem de escrita (decisão 5)** — Procedures rebaixadas → API Object `B054` (por último,
   como na F1 da `S-B111`) → metadata. Motivo: se a operação parar antes do API Object, ele
   continua REST, a caixa BC reabre marcada pelo espelho e repetir a retração conserta pelo
   próprio Wizard. Com o API Object primeiro, a caixa reabriria desmarcada sobre Procedures
   REST, sem diálogo nem intenção, e o writer recusaria como divergente. Dedução por leitura; o
   cenário 8 da seção 6 a comprova.
   **Revisto em 2026-11-01**, depois de o espelho do BC passar a ler as Procedures (seção 7.1):
   parado antes do API Object, a caixa BC reabre **desmarcada**, porque as Procedures já estão em
   esqueleto, e o API Object ainda é REST. Um Apply comum, sem diálogo, completa a retração: o
   writer do List decide os parâmetros do API pelas Procedures, não pelo próprio API. A ordem
   continua a mesma; muda só o caminho de volta, que deixa de exigir repetir a confirmação.
5. **Preflight** — antes do primeiro `Save`, conferir o trio API/Procedure/SDT: o `parm(...)` de
   cada esqueleto contra a chamada que o `B054` vai gerar e as variáveis do API Object.
   Divergência recusa o Apply sem escrita, como as barreiras vigentes (`ApiPlanWritePreflight`,
   T1/T2 do `B110`).
6. **Relatório** — `ApiPlanApplicationFinalReport` lista o que foi rebaixado.
7. **Testes mecânicos** — seed só na criação; espelho e estado travado; intenção ausente mantém
   as travas; textos da cascata nos três idiomas; build Release canônico e satélite; checker de
   comandos (menu inalterado).

---

## 4. Pontos de código (partida, conferidos em 2026-10-31)

- `Src/Extension/PrototypeWizardDialog.cs` — `ApplyWizardPreferences`, `ApplyPreference`,
  `_applyBusinessComponentWhenReady`, `ApplyBusinessComponentControlState`, acoplamento
  Delete/BC.
- `Src/Extension/Diagnostics/PrototypeWizardBusinessComponentNavigationPolicy.cs` —
  `ResolveApplyBusinessComponentAfterGenerationRefresh`.
- `Src/Extension/Diagnostics/ApiPlanGenerationStateReader.cs` — existência das etapas de objeto.
- `Src/Extension/Diagnostics/ApiPlanBusinessComponentWriter.cs` — `IsB055ApiObject`, esqueleto
  `B100` do Delete, `CreateB054ServiceGroupSource`.
- `Src/Extension/Diagnostics/ApiPlanListProcedureWriter.cs` — `MatchesB070` e recusas
  «B070 bloqueado».
- `Src/Extension/Diagnostics/ApiPlanServiceSourceContract.cs` —
  `ThrowIfB054WouldDowngradeRestContract` (mantida para o caminho sem intenção).
- `Src/Extension/Diagnostics/ApiPlanApiObjectWriter.cs` — chamadas da trava B054 no preflight e
  em `SavePreparedApiObject`.
- `Src/Domain/ApiPlan.cs` e `Src/Extension/Diagnostics/ApiPlanMetadataFileWriter.cs` —
  `ProcedureNames` → `objects.procedures` (Procedure do Delete rebaixada continua listada).
- `Src/Extension/Diagnostics/ApiPlanGeneratedApiRemovalInventory.cs` — leitura de
  `objects.procedures` pelo Remover.
- Preferências: `PrototypeWizardPreferences*.cs` / diálogo B068 (schema inalterado).

---

## 5. Fora de escopo deste B108

- Remoção de objetos inteiros pelo Wizard (fica com `Remover API gerada`).
- Mudança de schema do diário `GxOpenApiBuilder_OperationJournal` ou do File
  `GxOpenApiBuilder_Settings`.
- `B082`, Sync (`B085`) e Remover (`B086`) como produtos separados.
- Publicação de release (corte sob autorização humana à parte).

---

## 6. Critério de pronto e smoke (decisão 6)

O smoke começa por **trocar a DLL**, sem `genexus /install` (menu e manifesto não mudam), e por
**regerar cada API pelo Wizard**: a `apiNotaFiscal` do diagnóstico de 2026-08-31 precede commits
que mudaram o emissor e não serve de base. U15, nove cenários:

1. **Criação** numa Transaction sem API: as caixas seguem os defaults da KB.
2. **Defeito original:** preferência BC ligada na KB e API gerada sem BC → a reabertura mostra BC
   **desmarcado**.
3. **Retração de BC** numa API com BC e Delete: diálogo com default Não; Não restaura; Sim →
   Get/Create/Update/Delete em esqueleto, API Object `B054` sem a rota do Delete,
   `proc…_API_Delete` em `objects.procedures`; fecha com Specify/Build do API Object. Repetido
   numa Transaction com subníveis.
4. **Retração do List:** Procedure e rota voltam ao esqueleto.
5. **Remarcar BC e Delete** após a retração: o reencontro reaproveita os esqueletos, sem colisão.
6. **`Remover API gerada`** após a retração: a Procedure do Delete rebaixada sai junto.
7. **Source editado à mão:** a caixa fica travada como divergente e o Apply não rebaixa nada.
8. **Interrupção no meio da retração**, antes do `Save` do API Object: a reabertura mostra BC
   marcado e repetir a retração conserta.
9. **Furo atual:** desmarcar só o serviço Delete numa API com BC → a Procedure do Delete vira
   esqueleto e continua na metadata.

Linha U13: coberta pela compilação do satélite no pré-push (`dotnet.buildSatellite`), sem smoke
na IDE U13; o `B108` não usa API nova do SDK.

Pronto quando os nove cenários passarem, o documento de evidência de campo estiver em
`Docs/Implementation/` (régua `B124`) e backlog, checkpoint e `CHANGELOG.md` estiverem
alinhados, com varredura das frases que digam que desmarcar BC só «pula a etapa».

---

## 7. Implementação offline (2026-11-01)

Implementada sem validação na IDE. Onde cada parte da seção 3 ficou:

| Passo | Onde | Observação |
|---|---|---|
| 1. Seed | `PrototypeWizardDialog.ApplyWizardPreferences` | preferências de geração sob `!HasExistingApi`; no reencontro, as quatro caixas de objeto começam marcadas e List/BC vêm do espelho |
| 2. Espelho | `ApiPlanRetractionWriter.ReadAppliedStages`, lido uma vez na abertura (`ReadAppliedStagesAtOpen`) | estados `Absent`, `Skeleton`, `Applied`, `Divergent`; o objeto existente (`Reencontrar e validar`) fica marcado e travado em `ApplyGenerationControlState`; List/BC divergentes ficam travados |
| 3. Intenção | `ApiPlanRetraction` (Domain), em `PrototypeWizardFlowSelection.Retraction` e `ApiPlan.Retraction` | só `CreateRetraction` do Wizard a constrói, a partir dos «Sim» dos três diálogos (BC, List, Delete), todos com Não como padrão |
| 4. Ordem | `Package.cs`, Apply do Wizard: `TryRetractProcedures` antes do estágio do API Object; `TryRetractApiObject` no lugar do B054 quando nenhum consumidor grava o API | o List com BC rebaixado larga os parâmetros REST (`!plan.Retraction.BusinessComponent`); o B054 do rebaixamento limpa variáveis e Events do API Object |
| 5. Preflight | `ApiPlanRetractionWriter.Preflight`, dentro do preflight agregado, antes do diário | posse do API e das Procedures; `ValidateTrio` exige que cada serviço rebaixado seja chamado sem argumentos pelo Source final; `ValidateForF1` só desvia a trava B054 com `Retraction.Any` |
| 6. Relatório | `report.AddUpdated` com etapa `Rebaixamento` e uma linha em «Informações» por objeto rebaixado | |
| 7. Testes | gate novo `tests.wizardRetraction`; inventário F2 (`tests.persistenceSeamCoverage`) com os dois `Save` novos, pelo executor único | |

Também entrou a decisão 2 fora do Wizard: `ApiPlanMetadataFileWriter` grava em
`objects.procedures` a `proc<Nome>_API_Delete` própria que ainda existe sem o serviço Delete
(`ApiPlanRetractionWriter.MetadataProcedureNames`). Vale também para o Sync, que regrava a
metadata.

Limitações conhecidas, a confirmar ou medir no smoke:

- **Custo de abertura.** No reencontro, o Wizard monta o índice da KB uma vez a mais, para ler o
  espelho. Em KB grande isso é uma varredura completa a mais; o cenário 2 mede.
- **Apply sempre completo no reencontro.** Com as caixas de objeto travadas, não dá mais para
  aplicar só uma etapa de objeto numa API existente. Uma API com Source REST divergente fica com
  o BC travado e o Apply cai na trava B054, como antes — só que agora sem a saída de desmarcar o
  API Object.
- **Delete desmarcado antes do `B108`.** A Procedure do Delete deixada por uma versão anterior
  volta à metadata no próximo Apply ou Sync, mas não é rebaixada: o rebaixamento só acontece com
  a intenção confirmada nesta execução.

### 7.1 Defeito achado no preparo do smoke (2026-11-01) e correção

Ao reaplicar o Wizard na `Produto` (`wsEducacaoSpTeste`), sem desmarcar nada, com a DLL do
commit `9654beb`, o espelho abriu o BC **desmarcado** numa API com BC aplicado. O writer do List
gravou o API Object sem os parâmetros REST, enquanto `procProduto_API_Get` continuava com
`parm(in:&ProdutoId, out:&GetResponse, out:&ErrorResponse, out:&RestStatusCode);` — trio quebrado,
lido pelo MCP depois do Apply. Nada foi apagado.

Causa: o espelho reconhecia o BC pelas variáveis do API Object
(`IsB070ApiObjectWithBusinessComponentParameters` aceita só as da geração atual), e a
`apiProduto` vinha do envelope antigo `ListResponse`. A `apiEscola`, no mesmo formato, escapou
porque o Delete marcado religa o BC. O writer do List decide os parâmetros pelo mesmo
reconhecedor; a falha existia antes do `B108`, mas só aparecia com o BC desmarcado à mão.

Correção: (1) o espelho lê o BC pelas Procedures Get, Create e Update próprias
(`ReadBusinessComponentProcedureState`: todas fora do esqueleto = aplicado; todas no esqueleto =
esqueleto; mistura = divergente); (2) trava no preflight agregado,
`ThrowIfApiWouldLoseBusinessComponentParameters`: com o API Object a gravar, sem BC marcado e sem
rebaixamento confirmado, o Apply é recusado antes do primeiro `Save` se alguma dessas Procedures
ainda tiver Source REST. A `apiProduto` ficou quebrada de propósito, para testar a correção:
reabrir o Wizard tem de mostrar o BC marcado, e o Apply tem de restaurar o trio.

---

## Anexo — Histórico: v1 de 2026-08-31 (superada pela v2)

Texto da v1 preservado como registro. **Não é vigente**: as seções 2.2, 2.3, 2.5, 3, 4 e 6
abaixo foram substituídas pela v2 em 2026-10-31. Cabeçalho original: «Estado: estacionado desde
2026-09-05 (plano aprovado em 2026-08-31).»

### 1. Motivo

Diagnóstico 2026-08-31 na Transaction `NotaFiscal` / `apiNotaFiscal`: após Apply com “Completar REST via Business Component” **desmarcado**, a reabertura do Wizard **religou** o checkbox porque a preferência da KB (`GxOpenApiBuilder_Settings`, B068) estava marcada.

Hoje:

- Serviços, Security, paginação e mensagens 422 **já** respeitam API/metadata no reencontro (`HasExistingApi` + `LoadSnapshot` / `ResolveExistingServiceSelection`).
- Checkboxes de geração (SDTs, Procedures, API Object, List, BC, metadata) ainda recebem seed do File da KB (`ApplyPreference`, `_applyBusinessComponentWhenReady` → `ResolveApplyBusinessComponentAfterGenerationRefresh`).
- Desmarcar BC no Apply significa apenas “não rode o writer nesta passagem”; o Source REST/BC **permanece**. O B054 ainda **bloqueia** rebaixar Service Source REST (`ThrowIfB054WouldDowngradeRestContract`).

Consequência: ler a API para decidir o checkbox de BC **não fecha** o ciclo enquanto desmarcar não retirar o REST/BC.



### 2. Decisão de produto (aprovada 2026-08-31)

#### 2.1 Preferências da KB

- Defaults do File `GxOpenApiBuilder_Settings` aplicam-se **somente na criação** (`!ExistingApiContract.HasExistingApi`).
- No **reencontro/update**, o Wizard **não** seeda etapas de geração a partir desse File.

#### 2.2 Espelho da KB nos checkboxes

No reencontro, cada checkbox de etapa espelha o que **existe / está aplicado** na KB (leitura já disponível via `ApiPlanGenerationStateReader` e contrato existente). Contrato de configuração (serviços, paths, segurança, paginação, required, filtros, hierarquia) continua vindo da API/metadata.

#### 2.3 Apply alinha a KB à escolha

| Checkbox | Ligado no Apply | Desligado no Apply (se na abertura refletia existência/aplicação) |
|---|---|---|
| SDTs | criar / reencontrar | **apagar** SDTs próprios da API |
| Procedures | criar / reencontrar | **apagar** Procedures da API |
| API Object | criar / reencontrar | **apagar** o API Object |
| Metadata | gravar / reencontrar | **apagar** o File de metadata |
| Completar listagem (List) | aplicar / manter List real (B070) | **rebaixar** List → skeleton |
| Completar REST via BC | aplicar / manter REST/BC | **rebaixar** Get/Create/Update → skeleton; **Delete some** (serviço + Procedure + rota) |
| Delete | (acoplado a BC; já na API ou marcado na sessão) | some com BC; não existe sem BC |

Preservar sempre: SDTs compartilhados `GxOpenAPI`, propriedade Business Component da Transaction, Folder **sem** posse histórica. **Remissão — 2026-09-20 (`B123`):** não usar `wasCreated=false` como sinônimo de «nunca apagar» — Folder próprio reencontrado tem `wasCreated=false` e `ownedByThisApi=true`.

#### 2.4 Confirmação ao desmarcar

Ao **desmarcar** um checkbox que na abertura refletia “existe / aplicado”:

1. MessageBox descrevendo rebaixamento e/ou remoção que o Apply fará.
2. Sim / Não; **default Não**.
3. Não → checkbox volta a marcado.
4. Sim → permanece desmarcado; Apply executa a retração.

Desmarcar etapa que ainda não existe na KB (criação ou nunca aplicada) → sem diálogo de remoção.

Textos do marcador de BC (e afins) podem ser ajustados para refletir “usar / não usar” em vez de só “completar ao concluir”, desde que a semântica acima fique clara.

#### 2.5 Cascata ao desmarcar

Espelho das dependências de geração (aviso único ou agregado, sempre default Não):

- SDTs ↓ → Procedures, API Object, List, BC, Metadata, Delete
- Procedures ↓ → API Object, List, BC, Metadata, Delete
- API Object ↓ → List, BC, Metadata, Delete
- BC ↓ → Delete
- List ou Metadata sozinhos → só a própria etapa

Marcar Delete com BC desligado → religa BC (comportamento já existente).



### 3. Ordem de implementação sugerida

1. **Seed**
   - `ApplyWizardPreferences`: preferências de geração **somente** sob `!HasExistingApi`.
   - No reencontro: popular checkboxes a partir do estado da KB (não do File).
   - `_applyBusinessComponentWhenReady` não nasce da preferência da KB no reencontro; Delete existente ainda pode exigir BC via `RequestApplyBusinessComponentForDelete`.

2. **UI de confirmação**
   - Handlers ao desmarcar + catálogo pt/es/en.
   - Cascata com um diálogo claro do conjunto afetado.

3. **Apply — retração**
   - Caminho explícito de rebaixamento BC/List (writers ou rotina dedicada).
   - Remoção seletiva reutilizando preflight/posse do `ApiPlanGeneratedApiRemover` (API → Procedures → SDTs próprios → metadata; Folder só se posse histórica (`ownedByThisApi`) com o mesmo GUID e vazio, como no Remover vigente desde o `B123` — não mais só `wasCreated`).
   - Quando a intenção for retração explícita, a trava `ThrowIfB054WouldDowngradeRestContract` **não** pode bloquear o rebaixamento autorizado (substituir por caminho consciente, não remover a proteção contra rebaixamento acidental via B054 “normal”).

4. **Preflight**
   - Antes do primeiro `Save()` / `Delete()` de retração: validar posse, ambiguidades e ordem; trio API/Procedure/SDT quando o contrato mudar.

5. **Relatório**
   - B081 lista removidos e rebaixados.

6. **Testes**
   - Mecânicos: seed só na criação; política BC sem pending da KB no reencontro; asserts de cascata/textos se couber off-line.
   - Build Release + checker de comandos (menu inalterado, salvo texto).
   - Smoke U15 (`NotaFiscal` / `apiNotaFiscal`): preferência BC ligada na KB não religa sozinha após Apply com BC desmarcado **e** retração aplicada; desmarcar BC pede confirmação e remove Delete/REST; desmarcar metadata apaga File; criação numa Transaction sem API ainda usa defaults da KB.

7. **Documentação no fechamento**
   - Backlog B108 → concluído; checkpoint; CHANGELOG; evidência de smoke neste arquivo ou satélite; varredura de frases que digam que desmarcar BC só “pula a etapa”.



### 4. Pontos de código atuais (partida)

- `Src/Extension/PrototypeWizardDialog.cs` — `ApplyWizardPreferences`, `ApplyPreference`, `_applyBusinessComponentWhenReady`, `ApplyBusinessComponentControlState`, acoplamento Delete/BC.
- `Src/Extension/Diagnostics/PrototypeWizardBusinessComponentNavigationPolicy.cs` — `ResolveApplyBusinessComponentAfterGenerationRefresh`.
- `Src/Extension/Diagnostics/ApiPlanGenerationStateReader.cs` — estado para seed no reencontro.
- `Src/Extension/Diagnostics/ApiPlanServiceSourceContract.cs` — `ThrowIfB054WouldDowngradeRestContract` (proteger acidental; liberar retração explícita).
- `Src/Extension/Diagnostics/ApiPlanGeneratedApiRemover.cs` — remoção seletiva / preflight de posse.
- `Src/Extension/Package.cs` — orquestração do Apply após `ShowDialog`.
- Preferências: `PrototypeWizardPreferences*.cs` / diálogo B068 (schema inalterado; só quando se aplica).



### 5. Fora de escopo deste B108

- `B082` (progresso / sinal de vida).
- Comandos Sync (`B085`) e Remover (`B086`) como produtos separados (a retração no Wizard pode reutilizar lógica interna do Remover).
- Mudança de schema do File `GxOpenApiBuilder_Settings`.
- Publicação de release (corte sob autorização humana à parte).



### 6. Critério de pronto

- Preferências da KB não alteram checkboxes de geração no reencontro.
- Reencontro espelha KB; Apply com desmarcação confirmada rebaixa ou remove de fato.
- Delete não permanece sem BC.
- Confirmação ao desmarcar com default Não.
- Criação continua usando defaults da KB.
- Evidência U15 + docs/backlog/checkpoint/CHANGELOG alinhados; pré-push da frente quando for a vez de publicar o commit.
