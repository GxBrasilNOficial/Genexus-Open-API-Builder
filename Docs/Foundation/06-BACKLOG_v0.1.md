# 06-BACKLOG_v0.1

## Backlog Inicial Priorizado do MVP

**Projeto:** Genexus Open API Builder
**Versão:** v1.1
**Base Primária:** 04-REQUISITOS_MVP_Genexus_Open_API_Builder.md v1.1
**Dependência direta:** 05-ARQUITETURA_FUNCIONAL_MVP.md v1.1
**Objetivo:** converter requisitos e arquitetura em entregas incrementais rastreáveis.
**Idioma:** Português BR
**Público principal:** Agentes de IA + mantenedores humanos
**Data:** Abril/2026
**Última revisão:** Julho/2026

---

# 1. Objetivo do Documento

Este documento existe para:

- transformar F04 + F05 em plano executável
- priorizar entregas reais
- seguir pipeline oficial
- reduzir risco inicial
- orientar execução assistida por IA

Este documento **não substitui requisitos**, **não congela roadmap**, **não define datas fixas**.

---

# 2. Taxonomia

| Código | Tipo | Significado |
|---|---|---|
| DP-F04 | Decisão oficial | Requisito aprovado no documento 04 |
| AF-F05 | Arquitetura Funcional | Implementação aprovada no documento 05 |
| BG-F06 | Backlog | Item planejado neste documento |
| HP-F06 | Hipótese | Depende validação prática |

---

# 3. Fontes e Rastreabilidade

## [F04]

04-REQUISITOS_MVP_Genexus_Open_API_Builder.md

## [F05]

05-ARQUITETURA_FUNCIONAL_MVP.md

---

# 4. Estratégia Oficial

Prioridade máxima:

1. validar viabilidade técnica oficial
2. gerar primeira API funcional
3. operar dentro da IDE
4. repetir sem erro
5. evitar exposição indevida
6. preparar evolução futura

[BG-F06]

---

# 5. Fases Oficiais (alinhadas ao F05)

| Fase | Base | Meta |
|---|---|---|
| 0 | Setup | Estrutura mínima e reproduzível |
| -1 | F05 | Pacote inicial de viabilidade do SDK |
| 1 | F04 8.1 | Seleção Transaction |
| 2 | F04 8.6 | Wizard mínimo com decisões obrigatórias |
| 3 | F04 8.5 | Criar contratos próprios da API |
| 4 | F04 8.2/F05 | Procedures e API Object |
| 5 | F04 8.3 | Organização e metadata |
| 6 | F04 8.2 | Serviços REST List/Get/Create/Update |
| 7 | F04 8.7 | Operação IDE |
| 8 | Segurança | Campos sensíveis, auditoria e Security Level |

[BG-F06]

---

# 6. Backlog Priorizado

As subseções abaixo preservam a numeração histórica dos pacotes. A ordem operacional vigente está na seção 9: primeiro a Fase 0, depois o pacote inicial da Fase -1.

## FASE -1 — Pacote Inicial de Viabilidade do SDK

Esta fase executa o primeiro pacote do spike técnico. Ela não concentra sozinha os dez gates transversais do MVP, que serão comprovados progressivamente até o fim da Sprint 7.

| ID | Item | Prioridade |
|---|---|---|
| B000 | Confirmar extensão carrega na IDE | Alta |
| B001 | Detectar KB ativa | Alta |
| B002 | Listar Transactions reais via API oficial disponível | Alta |
| B003 | Criar objeto simples de teste suportado pelo SDK | Alta |
| B004 | Validar criação, alteração, releitura e exclusão de API Object oficial | Altíssima |
| B005 | Validar criação, alteração, releitura e exclusão de Procedure, SDT, Folder e File | Altíssima |
| B006 | Validar persistência e releitura de metadata em File após reabrir KB | Altíssima |

### Gate

Se B004 falhar sem alternativa oficial viável:

> revisar ou encerrar a tese atual do produto.

---

## FASE 0 — Setup

| ID | Item | Prioridade |
|---|---|---|
| B010 | Localizar SDK e criar solution/projeto extensibility com build reproduzível | Alta |
| B011 | Estruturar pastas internas | Alta |
| B012 | Confirmar e aplicar as convenções de nomes já congeladas na documentação | Alta |

---

## FASE 1 — Seleção Transaction

| ID | Item | Prioridade |
|---|---|---|
| B020 | Detectar KB ativa | Alta |
| B021 | Listar Transactions elegíveis | Alta |
| B022 | Ler módulo da Transaction | Alta |
| B023 | Detectar objetos existentes | Média |
| B024 | Verificar se a Transaction pode operar como Business Component | Alta |
| B025 | Ler chave simples ou composta completa | Alta |

---

## FASE 2 — Wizard

| ID | Item | Prioridade |
|---|---|---|
| B030 | Passo 1 selecionar Transaction | Alta |
| B031 | Passo 2 selecionar serviços, campos e filtros essenciais | Alta |
| B032 | Passo 3 revisar segurança, paginação, ordenação, Services base path e RestPath | Alta |
| B033 | Validar campos obrigatórios | Alta |
| B034 | Cancelamento seguro | Média |
| B035 | Bloquear geração sem BC ou oferecer habilitação explícita | Alta |
| B036 | Exibir campos tecnicamente inadequados desabilitados com motivo | Alta |
| B037 | Configurar `Obrigatório no payload` para Create e Update | Alta |

---

## SPRINT 3 — Metadata + ApiPlan

| ID | Item | Prioridade |
|---|---|---|
| B038 | Montar `ApiPlan` inicial em memória, ainda não pronto para engine | Alta |

---

## FASE 3 — Criar SDTs

| ID | Item | Prioridade |
|---|---|---|
| B040 | Gerar `sdt<Nome>_API_CreateRequest` | Alta |
| B041 | Gerar `sdt<Nome>_API_UpdateRequest` | Alta |
| B042 | Gerar `sdt<Nome>_API_Response` | Alta |
| B043 | Gerar `sdt<Nome>_API_ListFilters` | Alta |
| B044 | Gerar `sdt<Nome>_API_ListResponse` com envelope | Alta |
| B045 | Gerar/reencontrar SDTs compartilhados em `GxOpenAPI` | Alta |
| B046 | Validar `sdt_API_ErrorResponse` e `sdt_API_Pagination` conforme documento 27 | Alta |
| B047 | Validar no YAML gerado rotas, métodos, SDTs, segurança, nomes `_API_` e gerador de cliente OpenAPI | Alta |

---

## FASE 4 — Procedures e API Object

| ID | Item | Prioridade |
|---|---|---|
| B050 | Gerar `proc<Nome>_API_List` | Alta |
| B051 | Gerar `proc<Nome>_API_Get` | Alta |
| B052 | Gerar `proc<Nome>_API_Create` | Alta |
| B053 | Gerar `proc<Nome>_API_Update` | Alta |
| B054 | Gerar API Object `api<Nome>` delegando para as Procedures | Alta |
| B055 | Validar uso via Business Component | Alta |
| B056 | Gerar `[Description]` por serviço, sem campo no wizard, com fallback de idioma registrado | Alta |

---

## FASE 5 — Organização

| ID | Item | Prioridade |
|---|---|---|
| B060 | Gravar metadata persistente em File | Alta |
| B061 | Aplicar mesmo módulo da Transaction | Alta |
| B062 | Aplicar nomenclatura padrão | Alta |
| B063 | Detectar colisões por metadata e por nome | Alta |
| B064 | Bloquear colisões incompatíveis sem criar `_v2` | Alta |
| B065 | Gravar Services base path, RestPath, campos, filtros, paginação, ordenação e Security Level na metadata | Alta |
| B066 | Diferenciar Folder específico criado de Folder reutilizado, reutilizando com aviso o Folder preexistente no contêiner correto | Alta — concluído (código + U15 2026-08-09: reuso com Description humana, contêiner incorreto, duplicidade e sentinela alheia) |
| B067 | Gravar descrições geradas e dados para detectar alteração manual posterior | Alta |

---

## FASE 6 — Serviços REST

| ID | Item | Prioridade |
|---|---|---|
| B070 | Gerar `List` com filtros, paginação e ordenação determinística | Alta |
| B071 | Gerar `Get` por chave simples ou composta | Alta |
| B072 | Gerar `Create` | Alta |
| B073 | Gerar `Update` com `PUT` e resposta 200 completa | Alta |
| B074 | Gerar paths e operationIds conforme convenção | Alta |
| B075 | Validar ausência de endpoint `Delete` enquanto o serviço estiver desmarcado (padrão; opt-in `B100`) | Alta |
| B076 | Distinguir filtro de `List` ausente de `false`, `0` e string vazia; recusar campo obrigatório não preenchido em `Create` e `Update` | Alta |
| B077 | Retornar paginação com `totalCount` e `totalPages` confiáveis | Alta |
| B078 | Validar `operationId` no padrão `apiNome.Serviço` | Alta |
| B079 | Validar códigos HTTP, corpos de resposta e `Location` opcional de `Create` | Alta |

### Nota operacional

Os quatro serviços obrigatórios são `List`, `Get`, `Create` e `Update`. O endpoint REST `Delete` é opt-in (`B100`, concluído em 2026-08-30), desligado por padrão. A remoção de uma API gerada pertence ao ciclo de vida da ferramenta e depende da metadata persistente. A distinção entre remover um **registro** (serviço `Delete`, via BC) e remover a **API gerada** (tooling, por metadata) permanece integralmente.

### Nota de revisão sobre `B076`

O enunciado original de `B076` era «Distinguir parâmetro ausente de `false`, `0` e string vazia», tratado como um problema único. A implementação mostrou que ele se divide em dois casos com desfechos diferentes.

**Filtros de `List`, na query string — resolvido conforme o enunciado original.** O SDT writer grava os membros nullable de `ListFilters` com a propriedade GeneXus `idJsonInclude=idJsonJsonNull`, correspondente a `Json Null Serialization = JSON null`. Sem ela, membro numérico não informado serializa como `0` e indicaria falsamente filtro aplicado. `B070`/`B077` validou o comportamento em runtime: sem filtro, `AppliedFilters.ContratoNumero=null`; com filtro, o valor informado.

**Membros obrigatórios no corpo de `Create` e `Update` — inviável como enunciado.** Revisto em 2026-08-03, no fechamento de `B071`-`B073`/`B079`, depois que quatro caminhos foram testados e descartados na IDE: comando `csharp` com `IsDirty`, que emite `spc0087` e foi recusado por decisão do projeto; `HttpRequest.ToString()` dentro da Procedure, onde o corpo bruto não chega; `&Sdt.IsDirty()` nativo, que não existe na linguagem; e `HttpRequest.ToString()` no evento `Before` do API Object, que devolveu `len=0` nos dois geradores porque o corpo já foi consumido pelo pipeline REST.

Conclusão registrada: o GeneXus não expõe presença de membro JSON no corpo de request sem comando `csharp`. A geração passou a validar preenchimento, comparando cada campo obrigatório com o valor default do mesmo membro em instância vazia do próprio SDT de request. `Create` e `Update` respondem 400 quando o obrigatório chega ausente ou com o valor default do tipo — vazio, `false` ou `0`.

Limitação assumida e documentada: campo obrigatório cujo valor legítimo seja igual ao default do tipo é recusado com 400. Os textos do wizard e as mensagens de Output de `B033` e `B037` foram corrigidos na mesma frente, porque ainda prometiam semântica de presença.

---

## FASE 7 — Operação IDE

| ID | Item | Prioridade |
|---|---|---|
| B080 | Integrar menu/contexto IDE | Alta — atendido em substância (Wizard + preferências); residual cosmético de nome/rótulo |
| B081 | Exibir relatório final interno | Alta — concluído (código + U15 2026-08-08/09; efeitos colaterais, Folder criado, reuso e dimensões da UI) |
| B082 | Mostrar tempo execução / sinal de vida | Média — **fechado em 2026-09-17**. Fases A+B (2026-08-31); Preview Sync (2026-09-01); corte `0.1.0-alpha.7`; Etapa 1A aceita 2026-09-03; Etapas 2+3 fechadas 2026-09-16; Etapa 1B aceita 2026-09-17 com ressalva de relógio (`Docs/Implementation/2026-09-17-B082-ETAPA-1B-ACEITE.md`). Não misturar com `B108` |
| B083 | Detectar conflito antes salvar | Alta — concluído (núcleo no preflight; residual UX nome/tipo/módulo/Folder validado U15 2026-08-08) |
| B084 | Bloquear overwrite silencioso | Alta — atendido (sem `_v2`) |
| B085 | Sincronizar com a Transaction usando metadata | Alta — concluído (código + validação U15 2026-08-08; SecurityLevel do Delete no Sync, U15 2026-08-31) |
| B086 | Remover API gerada por metadata, sem reverter BC | Alta — concluído (código + validação U15 2026-08-08/09; Folder criado e reutilizado) |
| B087 | Ancorar posse na metadata e liberar a `Description` do API Object | Alta — concluído (código + validação U15 2026-08-07) |
| B088 | Reconciliar restrições do template nativo Swagger.Yaml.stg (respostas declaradas 200/404 e emissão de required em schemas) | Alta — pré-Alpha separado; concluído (2026-08-10; limitação intransponível documentada) |
| B089 | Automatar validação de permissões granulares GAM por roles não-administradoras | Alta — pré-Alpha separado; concluído (2026-08-10; GAM Backoffice + HTTP Get 200 / Create 403) |
| B094 | Comprovar instalação por usuário externo sem clonar o repositório / sem `.bat` de administrador | Alta — Sprint 8 / evidência; concluído (2026-08-10; correção de captura 2026-08-11) |
| B095 | Leitura hierárquica recursiva da estrutura no SDK e modelo de domínio multinível (`ApiPlanLevel`) | Alta — Sprint 9 / Fase 1; concluído (2026-08-25; offline) |
| B096 | Geração de SDTs hierárquicos por subnível e por contrato, com regra de nomes e desambiguação | Alta — Sprint 9 / Fase 2; concluído (2026-08-26; offline) |
| B097 | Geração de código Business Component nas Procedures para subníveis, com substituição completa sob marcador `<Subnível>Replace` | Alta — Sprint 9 / Fase 3; concluído 2026-08-26 |
| B098 | Procedimento de List com contadores numéricos de subníveis diretos | Alta — Sprint 9 / Fase 4; concluído (2026-08-26; offline) |
| B099a | Interface do Wizard (UX) hierárquica: agrupamento por nível, dependência entre níveis, controle de contador e aviso de profundidade | Alta — Sprint 9 / Fase 5; concluído (2026-08-26; smoke U15 de 3 e 4 níveis com `Build All` nos dois environments) |
| B099v | Validação em runtime do que as Fases 2 a 5 emitiram: correção da agregação `count()` com PK composta herdada, smoke HTTP multinível nos dois environments e critério 9 (contrato OpenAPI publicado) | Alta — Sprint 9 / Fase 5-A; concluído (2026-08-28; smoke HTTP + OpenAPI) |
| B099b | Sincronização com metadata hierárquica (`schemaVersion` V2) e integridade | Alta — Sprint 9 / Fase 6; concluído (2026-08-28; smoke IDE Wizard/Sync/Remover) |
| B100 | Serviço `Delete` opt-in, com confirmação consciente, `SecurityLevel` próprio e documentação pública | Alta — Sprint 9 / após a Fase 7, corte `0.1.0-alpha.6`; concluído (2026-08-30; HTTP 401/404/200 nos dois environments, 422 no Framework); corte **publicado** em 2026-08-31 |
| B101 | Experimento: membro nullable no SDT de request para distinguir membro ausente de membro vazio | Média — candidato à Sprint 10; planejado |
| B102 | Repasse do texto emitido pelo Business Component na `Message` do `422`, com `Message` em `LongVarChar`, `Messages[]` como coleção tipada por `sdt_API_ErrorMessage`, filtro por mensagens de erro e opção de desligar por KB e por API | Alta — Sprint 9 / **primeiro item**; concluído (2026-08-24; gate HTTP nos dois environments) |
| B103 | Substituir o reconhecimento de source gerado por catálogo textual de variantes por carimbo de versão do contrato na metadata | Média — candidato à Sprint 10; planejado |
| B104 | Reorganizar `Src` conforme o layout da seção 5.7 da arquitetura, ou revisar o layout para refletir a organização real | Média — após a Sprint 9; planejado |
| B105 | Escolha do chamador sobre o detalhe do corpo de erro, restringindo o default da API e nunca ampliando | Média — Sprint 9 se houver folga, senão Sprint 10; planejado |
| B106 | Alinhar `Docs/Public/DEMO.md` à Alpha `0.1.0-alpha.4` | Baixa — higiene documental; concluído (2026-08-24; checkbox B102 e link das notas alinhados) |
| B107 | `Test-OpenApiClientContractValidity.ps1` validava YAML fora do repositório (falso verde / amarre à máquina) | Alta — antes da Fase 0; concluído (2026-08-25) |
| B108 | Preferências da KB só na criação; no reencontro checkboxes espelham a KB; desmarcar List/BC confirma e rebaixa no Apply (o endpoint Delete some com BC); objetos existentes ficam travados e a remoção fica com o `Remover API gerada` | Alta — **fechado em 2026-11-01**, com smoke na IDE (`Docs/Implementation/2026-11-01-B108-SMOKE-IDE.md`); plano v2 aprovado em 2026-10-31. Plano v1 aprovado em 2026-08-31 e estacionado de 2026-09-05 a 2026-10-31. Plano em `Docs/Implementation/2026-08-31-B108-PLANO-PREFERENCIAS-E-RETRACAO.md` |
| B109 | Bug intermitente `Collection was modified; enumeration operation may not execute` interrompe o Apply sem cancelamento e antes de qualquer gravação — **não é exclusivo da etapa de Business Component** | **Fechado em 2026-09-25 — mitigado**: causa numa corrida do SDK na desserialização de SDT; repetição de leitura validada em campo; ressalvas e critério de reabertura em `Docs/Implementation/2026-09-25-B109-RAMO-C-DIAGNOSTICO.md`, seção 15. Histórico: ~~Alta~~ — observado em 2026-09-04 na `Empresa` (44 SDTs, subníveis); não reproduziu na execução seguinte; evidência em `Docs/Implementation/2026-09-04-EVIDENCIA-IDE-DRIFT-API-OBJECT.md` §3. Em 2026-09-04 o mesmo sintoma ocorreu **fora de BC**, no primeiro `Save()` de um API Object recém-criado por sonda, sem List, Procedures nem metadata no caminho (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §7.1); a hipótese de causa testada ali (atribuir `Guid` antes do Save) **não** se sustentou em 4 execuções. **Terceira ocorrência em 2026-09-05**, na **etapa de List** da `Empresa` em `fabricabrasil18test`, interrompendo o Apply aos 87 s e impedindo a gravação da metadata (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §10.1): o sintoma já foi visto em Business Component, em List e fora de qualquer etapa de consumidor. **Quarta ocorrência** no mesmo dia, de novo em Business Component, com uma camada externa nova — `Unable to Deserialize Data` tendo o `Collection was modified` como inner —, que situa a falha dentro de uma **desserialização** do SDK e é a primeira pista concreta de causa (§10.7). **As quatro ocorreram na `Empresa` de `fabricabrasil18test`** (44 SDTs, 102 campos de Create), nenhuma na `Teste` de `wseducacaospteste` (21 SDTs): o sintoma parece **correlacionado com escala**, e nas duas execuções desta sessão que alcançaram etapas de consumidor na KB grande **as duas falharam** — “intermitente” subestima a taxa observada ali. **Em 2026-09-05 a primeira execução com stack trace capturada mostrou que o enunciado deste item não descreve mais o observado** (§10.8): a etapa de Business Component da `Empresa` falhou com `Artech.Common.Diagnostics.ValidationException` em `KBObjectManager.PrepareSave`, ao validar `procEmpresa_API_Create` — **não** com `Collection was modified`. São ao menos **duas causas distintas** sob a mesma etapa; reescrever o item como família de falhas, com um ramo por causa. O diagnóstico agora captura Rules, ExpectedVariables × CurrentVariables e SourceLines da Procedure recusada. A hipótese do `DoEvents` segue **não testada**; desde 2026-09-06 o interruptor é a preferência «Suprimir a atualização da tela durante as gravações» (Preferências do Wizard → Diagnóstico e recuperação), no lugar da variável de ambiente `GOAB_B109_SUPPRESS_PUMP`. Em 2026-09-05 o **ramo B** (`ValidationException`) foi **encerrado** com causa provável — estado parcial entre API Object, Procedures, SDTs e metadata —, confirmada por remoção limpa, `Build All`, reaplicação e novo build (`Docs/Implementation/2026-09-05-ENCERRAMENTO-BC-EMPRESA.md`). O **ramo A permanece aberto**: não voltou a ocorrer na sequência limpa, o que é ausência de reprodução e não explicação. **Remissão — 2026-09-24 (ramo C):** no Apply Wizard da `Empresa` (`fabricabrasil18test`), após `Get` e `Create` confirmados, a confirmação pós-Save de `procEmpresa_API_Update` falhou com `Outcome='OutcomeUnknown'`, `Confirmation='Unreadable'` e `System.Reflection.TargetInvocationException` (mensagem genérica; `InnerException` não veio na Output). Source preparado ~153 KB / ~82 variáveis; List/API/metadata não executaram; diário `Partial`; `Criados=49`. Sintoma distinto dos ramos A e B; prioridade de investigação na sessão pós-push (sem promover próxima ação neste registro). **Remissão — 2026-09-25 (ramo C, captura):** a falta do inner era garantida pelo desenho — a confirmação guardava só tipo + mensagem da camada externa e a exceção «não foi confirmada» saía sem inner; corrigido nos catorze `catch` de confirmação e nos doze pontos que lançam (`PersistenceConfirmation.Cause`), com gates offline. A reaplicação da `Empresa` na mesma data não reproduziu (diário `Completed`, 56 recibos `Confirmed`). Na mesma data, o ramo C **reproduziu** com a captura nova, no primeiro SDT da `Empresa`: `UdmException: Unable to Deserialize Data` com `Collection was modified` como inner — os ramos A e C podem ser a mesma falha; a stack faltou porque a etapa de SDTs não chamava a sonda, corrigido em seis `catch` de etapa. Dois retestes seguintes não reproduziram (uma falha em três Applies); o ramo C fica, como o A, **condicionado à reprodução**, com captura completa. **Segunda reprodução na mesma tarde, com stack completa:** a falha está no SDK, na desserialização sob demanda da estrutura de um SDT (`PropertyManager.SetInitialValues` percorre uma `List<>` que muda durante a enumeração), disparada aqui pela verificação de posse antes da metadata (`DataType.ParseInto`); **ramos A e C são o mesmo defeito**, e a reentrância por `DoEvents` fica praticamente descartada para essa ocorrência (cadeia síncrona). Mitigação escolhida: repetir leituras que falharem com esse inner, nunca o `Save()` — **implementada offline na mesma data** (`ApiPlanSdkReadRetry`: confirmação no seam, `DataType.ParseInto` e `SDTStructure`; gates no núcleo e na cobertura do seam); a leitura das DLLs mostrou a coleção de definições compartilhada por tipo e percorrida sem trava. ~~Falta a validação na IDE com corrida.~~ (Feita na mesma data: duas recuperações em campo.) **Unificado na mesma data:** o `B109` é um defeito só — a corrida do SDK —, com as ocorrências de 2026-09-04 e 2026-09-05 (antigo ramo A) atribuídas por hipótese e a `ValidationException` (antigo ramo B) como ocorrência distinta e encerrada; o critério da repetição passou a aceitar o frame `SetInitialValues` com ou sem `UdmException`. A **causa** de fundo, no SDK, continua aberta: `Docs/Implementation/2026-09-25-B109-RAMO-C-DIAGNOSTICO.md`. ~~Item continua aberto~~ (fechado por mitigação no fim da mesma data), ~~como família de falhas (A aberto, B fechado, C aberto)~~ unificado num defeito só em 2026-09-25 e ~~em espera~~ **mitigado** desde a mesma data: depois de três rodadas sem corrida, a quarta registrou `Resultado=Recuperada` na 3ª tentativa, no ponto da falha da tarde, e terminou sem bloqueio; o limite passou a 5 tentativas. A causa está no SDK; `Resultado=Esgotada`, falha de `Save()` com `SetInitialValues` na stack, ou `Collection was modified` fora do `SetInitialValues` (defeito novo) reabre o item |
| B110 | Impedir escrita parcial derivada de estado incompleto: T1 bloqueia todo escritor quando a API existente não tem posse/baseline válido; T2 exige revisão do contrato reconstruído após B115 antes de qualquer Apply | Alta — **fechado em 2026-09-27 com exceção de campo explícita**. O incidente de 04/09 (`BaselineServiceSourceHashMismatch`, metadata íntegra) mostrou filtros perdidos no plano em memória e cinco objetos regravados; a perda persistida do membro do SDT não foi comprovada, e a precedência do leitor que zerava filtros foi corrigida em `0902455`. O incidente de 05/09 (`MetadataMissing`) é distinto: o Wizard derivava intenção sem metadata e continuava gravando. B110 agora bloqueia antes do diário, propaga o bloqueio a SDTs/Procedures/BC/List e exige confirmação T2 para metadata importada; Transaction hierárquica sem `levels` permanece bloqueada. Matriz IDE aceita com limites documentados: cenário 14 validado offline, sem diálogo na IDE por falta de diário interrompido; V1 legada sem fixture. Evidência: `Docs/Implementation/2026-09-27-B110-VALIDACAO-IDE.md`; plano: `Docs/Implementation/2026-09-27-B110-PLANO-BARREIRAS-APPLY.md` |
| B111 | API Object gravado uma única vez ao fim do pipeline: Procedures e demais dependências são preparadas antes do API Object; o API fica no fim de `saveSteps` nos writers de consumidor, o writer final é único por seleção e a ordem é registrada na Output | Alta — origem no P1 do plano `B082` (escrita parcial do BC); plano aprovado em 2026-09-04 (`Docs/Implementation/2026-09-04-PLANO-API-OBJECT-GRAVACAO-UNICA.md`) e manuscrito expandido nunca aprovado (`Docs/Implementation/2026-09-04-B111-MANUSCRITO-EXPANDIDO-V24.md`), **ambos superados em 2026-09-05**; a F1 da sprint **S-B111** foi implementada, recebeu validação manual na IDE para encerramento em 2026-09-10/11 com a exceção explícita do `B121` e está commitada localmente; o guard B055 de BC sem habilitação passou no preflight com zero gravações; linha de base de campo em `Docs/Implementation/2026-09-04-EVIDENCIA-IDE-DRIFT-API-OBJECT.md`; sondas de identidade e custo do diário medidas em 2026-09-04 (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md`). Fatiado em 2026-09-04 na sprint **S-B111** com três fases; os planos da **F1** (ordem e writer final único), da **F2** (seam de persistência e recibos) e da **F3** (durabilidade e remoção) foram avaliados na revisão técnica inicial; a rodada manual do Cursor respondeu `APROVAR COM RESSALVAS`, o parecer solo do Claude Code Opus 5 também respondeu `APROVAR COM RESSALVAS`, e o parecer solo do OpenCode Go DeepSeek V4 Pro também respondeu `APROVAR COM RESSALVAS`; suas ressalvas úteis foram aplicadas e a decisão humana autorizou a implementação da F1. A decisão do Modo A foi registrada em 2026-09-07, e a F3 depende de F2 e das decisões consolidadas. Referências: `Docs/Implementation/2026-09-04-B111-F1-PLANO-ORDEM-E-WRITER-FINAL.md`, `Docs/Implementation/2026-09-04-B111-F2-PLANO-SEAM-E-RECIBOS.md` e `Docs/Implementation/2026-09-04-B111-F3-PLANO-DURABILIDADE-E-REMOCAO.md`; **não implementar a F3 pelo manuscrito expandido sem ler a seção 7 do plano vigente**. É frente separada: **não fecha automaticamente o residual 1B/2/3 do `B082`**, que, no encerramento da `S-B111`, ficou fora da sprint e da pauta imediata por decisão declarada. **Remissão — 2026-09-17:** nessa data o residual 1B/2/3 estava aberto; as Etapas 2 e 3 do `B082` fecharam depois; a Etapa **1B** foi aceita no mesmo dia com ressalva de relógio — residual **fechado** (`Docs/Implementation/2026-09-17-B082-ETAPA-1B-ACEITE.md`). A validação manual e a exceção B121 no Sync estão detalhadas em `Docs/Implementation/2026-09-10-S-B111-F1-RECONCILIACAO-EVIDENCIA.md` |
| B112 | `Description` de objeto da KB trunca em 256 caracteres **em silêncio** (o `Save()` não falha nem avisa), e `ApiPlanOwnedObjectDescription` usa a Description canônica como prova de posse histórica | Média — passivo latente medido em 2026-09-04 em duas KBs (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §3); independe de `B111`; não observado em campo porque os nomes praticados são muito menores que o limite |
| B113 | Stall esporádico de dezenas de segundos numa gravação trivial: um `Save()` de API com Description de 120 chars levou **32.206 ms**, contra 25–80 ms na mesma operação em todas as outras execuções | Média — medido em 2026-09-04 na `fabricabrasil18test` (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §7.2); 1 ocorrência em ~40 Saves de API cronometrados; independe de `B111` e não o bloqueia. Importa porque um episódio desses dentro de um Apply explica execução percebida como travada, e otimização de média não o remove. Hipóteses ainda não testadas: pausa de GC gen2 na IDE 32 bits, e contenção de I/O. Caracterizar é barato por sonda (laço de ~200 Saves com mediana/p95/máximo e `GC.CollectionCount(2)` antes e depois de cada um); identificar a causa exige instrumento fora da extensão (perfilador anexado ao processo do GeneXus), porque as DLLs do SDK trazem corpos stub |
| B114 | `WikiFileKBObject` custa uma ordem de grandeza mais que os demais tipos ao gravar, e é o único que escala com o tamanho da KB (~130 ms na KB pequena contra ~1,1 s na grande, enquanto Folder/SDT/Procedure/API ficam em dezenas de ms nas duas) | Média — medido em 2026-09-04 em seis execuções sobre duas KBs (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §4); atinge a metadata B060, que é do mesmo tipo, e define o custo da escrita do File usado pelo diário no Modo A selecionado; causa do custo ainda não investigada. **Remissão — 2026-09-14:** o número da KB grande não se confirmou em campo. A instrumentação da P2 mediu ~45 ms por gravação do diário na mesma KB, em três execuções consistentes, contra os ~1,1 s desta linha; o plano da F3 recebeu remissão nas seções 2.3 e 4.4, e o orçamento que derivava daqui está superestimado. **Reavaliado em 2026-09-14, com autorização do usuário: prioridade rebaixada de Média para Baixa, e o item passa a ser outra pergunta.** O enunciado original existia porque o custo do File ameaçava o orçamento do diário no Modo A; em campo esse orçamento se provou folgado — o diário pesou 0,4% de um Apply de 44,2 s na KB grande. O que resta, e é o `B114` a partir de agora, é **investigar por que a sonda de 2026-09-04 mediu ~1,1 s e a instrumentação da P2 mediu ~45 ms na mesma KB**: uma das duas medições descreve uma condição que a outra não reproduz, e enquanto isso não for entendido nenhuma das duas serve como linha de base. O enunciado acima fica preservado como o que se sabia em 2026-09-04. Evidência: `Docs/Implementation/2026-09-14-S-B111-F3-P2-DIARIO-NA-KB.md`, seção 6.6 |
| B115 | Não há caminho de remoção direta para API gerada **sem metadata** | Alta — o caso foi medido em 2026-09-05 na `Empresa` de `fabricabrasil18test` (`Docs/Implementation/2026-09-04-B111-SONDAS-IDENTIDADE-E-DIARIO.md` §10.6). A opção explícita de recuperação de metadata órfã cria somente o File de metadata, com confirmação do usuário e posse validada, permitindo depois usar `Remover API gerada`; ela não é remoção direta nem fecha a janela de atomicidade entre Saves. **Em 2026-09-06 essa opção foi corrigida em campo:** ela era oferecida depois de o Wizard concluir com sucesso e, como sem metadata o Wizard abre bloqueado com Cancelar como única saída, **nunca era alcançada** — o recurso existia e era inalcançável no único cenário que resolve. Passou para a abertura do Wizard, deixou de depender de um ApiPlan e reconstrói o inventário direto da KB. Medido no mesmo dia: `servicesBasePath`, tamanhos de página, ordenação estática, campos obrigatórios e estrutura hierárquica **não são recuperáveis** — existem só na metadata perdida —, então a metadata recuperada sai marcada como intenção importada, com `Remover` liberado e `Sincronizar` bloqueado até uma aplicação completa. **Validado em campo em 2026-09-06** (seções 13.6 e 13.7 do plano da F3): recuperar e então `Remover API gerada` concluiu com `Removidos=24`, `Bloqueados=0`, Folder e SDTs compartilhados preservados — o objetivo do item está atendido. A primeira tentativa falhou no meio, porque a recuperação gravava o inventário em ordem alfabética e a ordem carrega as dependências entre SDTs; a correção tornou a **remoção resiliente à ordem**, o que vale para qualquer metadata. Descoberto no mesmo teste: a metadata recuperada guarda o `apiGuid` do momento, e se esse API Object for removido e outro criado, o Wizard trava em `OwnershipSchemaApiNameOrGuidMismatch`. **Corrigido em 2026-09-06:** a recuperação passou a se oferecer também com o File presente, quando ele está marcado como intenção importada, é único e registra um `apiGuid` diferente do API Object que existe; nesse caso ela regrava o inventário sobre o mesmo File, em vez de criar um segundo homônimo. O item permanece aberto: a sprint `S-B111` entregou e validou a recuperação de metadata órfã e a remoção via inventário/diário (caminho recuperar → `Remover API gerada`), sem remoção direta sem metadata; o descompasso em metadata **completa** segue exigindo intervenção humana — ali o fingerprint `B067` cobre o conteúdo inteiro, e corrigir só o `apiGuid` trocaria um bloqueio por outro — e a sonda `[B115]` permanece nos critérios de saída do checkpoint. As três decisões da seção 13.5 de `Docs/Implementation/2026-09-04-B111-F3-PLANO-DURABILIDADE-E-REMOCAO.md` estão aprovadas; a F1 foi implementada e recebeu validação manual para encerramento com a exceção explícita do `B121` em 2026-09-10/11 — não rediscutir essas três regras. Evidência da opção e do experimento anterior: `Docs/Implementation/2026-09-05-ENCERRAMENTO-BC-EMPRESA.md` |
| B116 | `ExtensionOutputLocalization` acumula traduções cujo emissor pode ter sido removido, e nada avisa | Baixa — levantado em 2026-09-06, ao remover o fluxo automático `B031`/`B032`: quatro entradas com «fluxo B032» no texto ficaram sem emissor possível. Medindo o dicionário inteiro contra `Src/`, **273 das 404 entradas** têm o texto encontrado no fonte e **131 não** — mas esse número é do método, não da realidade: o dicionário traduz **por fragmento**, e pedaços como «Nenhum ApiPlan foi criado.» ou «em memória:» são emitidos dentro de strings montadas por interpolação, que a busca literal não acha. Distinguir órfã real de falso positivo exige caso a caso. Por isso **nenhuma entrada foi removida**: limpar as quatro que apareceram por acaso deixaria 127 não avaliadas e daria a impressão de dicionário auditado. Um gate auto-verificável como o de `tests.kbIndexReuse` **não** serve aqui — nasceria com 131 exceções, que é o defeito que ele deveria evitar. O item é a auditoria por inteiro, com um método que entenda montagem por fragmento; sem urgência, porque entrada sem emissor é inerte |
| B117 | Reavaliar a localização da saída e do asset da DLL satélite GeneXus 18 U13, hoje em `artifacts/gx18u13`, e documentar um caminho mais intuitivo sem misturá-la à DLL canônica U14+ | Baixa — candidato a manutenção futura; sem impacto funcional imediato |
| B118 | Tornar o build local da extensão, especialmente a DLL satélite GeneXus 18 U13, reproduzível dentro de sessões do Codex sem copiar comandos para um PowerShell externo | Média — candidato a manutenção futura; depende de definir o perfil de permissões do Codex e validar a execução no contexto correto; sem mudança de ACL por padrão |
| B119 | Auditar e remover variáveis locais sem uso efetivo no código C#, começando por `b111ManagedApply` no fluxo de Sync | Baixa — manutenção futura, sem mudança de comportamento esperada; plano em [`Docs/Implementation/B119-LIMPEZA-VARIAVEIS-SEM-USO.md`](../Implementation/B119-LIMPEZA-VARIAVEIS-SEM-USO.md). **Remissão — 2026-11-02:** o item agrega também o ramo inalcançável da trava do BC divergente no Wizard (`PrototypeWizardDialog`, «Travado: REST divergente da geração»), sem uso desde a decisão (a) do `B108`; a remoção depende de revisão que confirme o achado (plano, seção «Ampliação») |
| B120 | Normalizar o envelope HTTP do serviço `List` entre .NET Framework/SQL Server e .NET/PostgreSQL, preservando o `ErrorResponse` público | **Fechado em 2026-09-24** — outs flat + A2; smoke HTTP §6 e regressão CRUD nos dois environments (`apiTeste`). Evidência: [`Docs/Implementation/2026-09-24-B120-ACEITE-IDE-SMOKE-HTTP.md`](../Implementation/2026-09-24-B120-ACEITE-IDE-SMOKE-HTTP.md). Plano: [`Docs/Implementation/2026-09-10-B120-ENVELOPE-HTTP-LIST-MULTIPLATAFORMA.md`](../Implementation/2026-09-10-B120-ENVELOPE-HTTP-LIST-MULTIPLATAFORMA.md) |
| B121 | Tornar explícita a seleção das etapas `Business Component` e `List` no Sync, sem inferir a intenção pela lista de serviços | Média — melhoria futura, fora da sprint `S-B111`; os perfis Sync sem BC/List, somente BC e BC+List foram aceitos na F1, enquanto o perfil somente List isolado é a exceção formal transferida para este item e permanece não comprovado até sua implementação. Evidência IDE em 2026-09-11: no Sync de `Contrato`, sem opção de BC e com `ContratoObservacao` marcado somente em `Response`, o Output executou BC (`Get/Create/Update`) antes de List; `FinalWriter='List'`, `ApiSaveCount=1`, `Bloqueados=0`. O perfil somente List não foi comprovado. Plano: [`Docs/Implementation/2026-09-10-B121-SYNC-SELECAO-BC-LIST.md`](../Implementation/2026-09-10-B121-SYNC-SELECAO-BC-LIST.md) |
| B122 | Dar aos agentes uma ferramenta versionada de edição textual ancorada, no lugar do script descartável que cada sessão reinventa | **Fechado em 2026-09-18** (commits `ce1cf44` / `bf40b3b`). `scripts/Apply-TextPatch.ps1` + gate `tests.textPatch`. Plano: `Docs/Implementation/2026-09-18-B122-PLANO-EDICAO-TEXTUAL-ANCORADA.md`. Não muda o produto |
| B123 | Registrar a **posse histórica do Folder** da API na metadata, para que a remoção possa apagar um Folder próprio que ficou vazio | **Fechado em 2026-09-20** (código, gates e smoke IDE §6 do **núcleo**; hardenings `86ef414`/`c358fb2` com evidência IDE em `B127`, 2026-09-22). Também consertou Remover sobre B115 (`IntentKind`/`recovery.imported`). Medido em campo no cenário 8 da P8: o `TesteOpenApi` ficou na KB, vazio, depois de uma remoção completa. Era o comportamento correto até o `B123` — a fila só apagava Folder `wasCreated=true`, e `wasCreated` descreve a operação corrente, não quem criou o Folder —, e o efeito era permanente: assim que um Folder sobrevivia a uma remoção, toda geração seguinte o reencontrava como reutilizado. A saída barata, apagar Folder vazio com Description canônica, foi **recusada** por ser menos segura: Description isolada nunca autorizou exclusão neste projeto (seção 4.3 do plano da F3). Em 2026-09-20 o contrato entrou no código: schema V4 com `guid` e `ownedByThisApi`; remoção pela posse histórica + GUID; B115 sem reivindicar dono; «nunca apagar» só sem posse. Metadata V1–V3 ainda é lida; Folder legado já gravado com `wasCreated=false` continua fora da adoção retroativa. Plano: `Docs/Implementation/2026-09-20-B123-PLANO-POSSE-HISTORICA-FOLDER.md`. Evidência do achado: `Docs/Implementation/2026-09-14-S-B111-F3-P8-VALIDACAO-IDE.md`, seção 12 |
| B124 | Definir **quando** um aceite ou smoke de campo (IDE ou runtime HTTP) exige documento dedicado de evidência em `Docs/Implementation/`, em vez de ficar só no item do checkpoint e na entrada Validated do `CHANGELOG` | **Fechado em 2026-09-21** — regra publicada no documento 15 §18.2 e no `AGENTS.md`; aviso não bloqueante `evidence-doc-required:*` no checker. Plano: `Docs/Implementation/2026-09-21-B124-PLANO-REGRA-DOCUMENTO-EVIDENCIA-IDE.md`; primeira aplicação: `Docs/Implementation/2026-09-16-B082-ETAPAS-2-3-SESSAO-B-ACEITE-IDE.md` |
| B125 | Preview do Remover, após aborto parcial, listava alvos já apagados na KB (inventário vinha só da metadata) | **Fechado em 2026-09-22** — Preview separa os alvos presentes dos já ausentes sem reduzir o inventário do diário; re-smoke IDE e recuperação da mesma fila passaram. Evidência: `Docs/Implementation/2026-09-22-B125-VALIDACAO-IDE-PREVIEW-POS-ABORTO.md` |
| B126 | Confirmação do Remover anuncia «apaga se ficar vazio» para Folder com posse, mas Description editada (ou contêiner inesperado) preserva em silêncio em `DeleteOwnFolder` | **Fechado em 2026-09-22** (código + smoke IDE). Evidência: `Docs/Implementation/2026-09-22-B126-CONFIRMACAO-FOLDER-DESCRIPTION.md` |
| B127 | Re-smoke IDE dos hardenings pós-§6 do `B123`: Preview/contagem com GUID divergente (`86ef414`); regravação com homônimo sem herdar `ownedByThisApi` (`c358fb2`) | **Fechado em 2026-09-22** — smoke IDE na `Teste`/`wsEducacaoSpTeste`. Evidência: `Docs/Implementation/2026-09-22-B127-RESMOKE-GUID-HOMONIMO.md` |
| B128 | Gate incremental no pré-push para reduzir a entrada de novas referências C# por linha móvel em `Docs/` e validar citações históricas fixas novas | **Fechado em 2026-09-23** (commit de implementação `f5b9016`; pré-push local da implementação aprovado). O contrato versionado não migra referências legadas nem prova semântica; impede aumento global dos tokens móveis reconhecidos e valida endereços fixos excedentes contra commit ancestral, blob C# e linhas físicas existentes. Mediu 45 ocorrências em 37 linhas de cinco planos; não migradas. Integra `docs.csharpLineReferences`, tokenizer comum ao checker/teste, aviso heurístico não bloqueante para referência numérica provável ao `CHANGELOG` e `notCovered` explícito. Evidência: `Docs/Implementation/2026-09-23-B128-IMPLEMENTACAO-E-GATES.md`; contrato versionado: `Docs/Implementation/2026-09-23-B128-CONTRATO-REFERENCIAS-C.md`. Proveniência local não normativa: `Temp/revisao-por-pares/B128-20260923-0925/manuscrito-v8.md` (ignorado pelo Git). |
| B129 | Rever a decisão D45 (pré-push mecânico só compila a DLL canônica): entre dois cortes, uma mudança pode compilar no canônico e quebrar a DLL satélite U13 sem que nenhum gate perceba | **Fechado em 2026-09-28** (commit de implementação `46ce082`) — D45 emendada pela D55: o pré-push roda sempre a paridade dos itens `Compile` avaliados (`msbuild.compileSetParity`), compila a solution satélite quando `Src/Lib/Gx18u13` existe (`dotnet.buildSatellite`; ausente = `skipped` fora de `warnings[]`, incompleta = `environmentBlocked`) e cumpre a guarda da D15 (`source.packageNoIfDirective`); campo `satelliteRefs` no JSON. Corrigiu de passagem o `Compile.Shared.props`, que não excluía `Temp\**`. Evidência: `Docs/Implementation/2026-09-28-B129-EMENDA-D45-COBERTURA-SATELITE.md`. Histórico: ~~Média — rever antes do próximo corte de release~~, registrado em 2026-09-25; a nota operacional abaixo fica como registro |
| B130 | O diário registra `inventory[].action=Update` para objeto **criado** numa etapa que falhou: a decisão Create/Update vem da lista de criados do relatório final, que só recebe o objeto quando a etapa termina bem | Média — registrado em 2026-09-25 como baixa-média e **elevado na mesma data**: além do texto errado, um Apply interrompido que cria o Folder da API perde a posse dele, e o Folder fica órfão depois do próximo Remover. **Gatilho:** resolver antes de qualquer uso desse campo para decidir remoção ou reversão; ver a nota operacional abaixo |
| B131 | Relatório do `Sincronizar` sem diferenças: a ausência de diferença sai como **aviso** (`SuccessWithWarnings`, `Avisos=1`) e a duração como `DuraçãoMs=0`, embora a pré-visualização tenha rodado | **Fechado em 2026-10-24** — o relatório sai como `Success`, com a frase em «Informações» e `DuraçãoMs` igual à pré-visualização; validado na IDE nas KBs pequena e grande. Evidência: `Docs/Implementation/2026-10-24-B131-SYNC-SEM-DIFERENCA-ACEITE-IDE.md`. Histórico: Baixa — registrado em 2026-09-25; só texto do relatório, sem efeito na KB; a nota operacional abaixo fica como registro |
| B132 | Subníveis podados podem voltar incluídos ao reabrir metadata completa com `levels: null` | A avaliar — inferência de leitura registrada em 2026-09-27 na §4.5 do plano B110; requer medição, fora do B110 |
| B133 | Metadata obsoleta com API ausente: criação da API sem regravar metadata pode deixar GUID divergente | A avaliar — registrado em 2026-09-27 na §8 do plano B110; requer diagnóstico, fora do B110 |
| B134 | Avaliar se as etapas de SDTs e Procedures devem permanecer em abas separadas ou ser agrupadas no Wizard | A avaliar — estudo de UX levantado em 2026-09-27; ao desmarcar SDTs, Procedures também é desmarcada. Considerar clareza da dependência, necessidade de controles distintos e espaço disponível na tela; ver a nota operacional abaixo |
| B135 | Corrigir ou esclarecer a contagem exibida como “SDTs” quando inclui o Folder da Transaction | A avaliar — na validação IDE da B110, `Teste` mostrou 21 planejados sob “SDTs”, enquanto o Output registrou 20 SDTs; a leitura estática atribuiu a diferença ao Folder. Confirmar a composição do contador e ajustar o rótulo ou a contagem, sem alterar a barreira de escrita; evidência em `Docs/Implementation/2026-09-27-B110-VALIDACAO-IDE.md`, “Observações e limites” |
| B136 | Relatório final de falha inesperada do `Sincronizar` e do `Remover API gerada` sai com `DuraçãoMs=0`: o `catch` externo dos dois comandos passa `TimeSpan.Zero` ao relatório | Baixa — registrado em 2026-10-24, por decisão do mantenedor no fechamento do `B131` (decisão D4 do plano do `B131`); só a duração exibida no relatório de falha, sem efeito na KB nem no resultado; ver a nota operacional abaixo |
| B137 | Com o contrato reconstruído bloqueado pela hierarquia (`B110`), uma API que já tinha Delete faz o «Próximo» do Wizard recusar com a mensagem do Delete, que esconde a causa real e impede chegar ao Resumo | Baixa — registrado em 2026-11-01, durante o smoke do `B108`; só apresentação, nenhuma escrita acontece; reprodução preservada na `apiTeste` da `wsEducacaoSpTeste` — **não remover nem regerar essa API** até esta frente decidir; ver a nota operacional abaixo |
| B138 | A extensão LSI.Extensions avisa, a cada operação, que o File `GxOpenApiBuilder_OperationJournal` não tem pasta nem módulo atribuído | A avaliar — registrado em 2026-11-01, durante o smoke do `B108`; ruído para quem usa o LSI, sem efeito na KB; ver a nota operacional abaixo |
| B139 | Desmarcar List, Get, Create ou Update numa API existente pode tirar a Procedure do serviço de `objects.procedures`, e o `Remover API gerada` deixa de levá-la | Média — registrado em 2026-11-02 e reescrito em 2026-12-23, por **dedução de leitura, sem medição na IDE**. A lista de Procedures do plano sai só dos serviços marcados (`ApiPlanNames.Create`), e a retenção do `B108` (`ApiPlanRetractionWriter.ResolveRetainedProcedureNames`) cobre só o Delete. Trata-se do serviço, na lista de serviços do Wizard, não da etapa «Completar listagem». O desfecho depende do estado da API, e só a medição o fixa. Pela leitura, há três: o Apply regrava a metadata sem a Procedure (o furo); é recusado antes do primeiro `Save`; ou é recusado depois de etapas que já gravam, com possível escrita parcial. Recusas a observar: a trava do `B054`, `ThrowIfApiWouldLoseBusinessComponentParameters`, o `B070` e a de Events divergentes (`HasManagedApiEvents`), quando os Events ainda trazem o `List.After`. Pela leitura das tags, a origem do furo já estava na `0.1.0-alpha.1`. Ordem: (1) medir na IDE, desmarcando o List e, à parte, um entre Get, Create e Update, e anotar em separado o estado inicial de BC e listagem, as etapas marcadas no Apply e o rebaixamento confirmado; o furo se comprova por `objects.procedures` antes e depois, pela Procedure ainda na KB e pela ausência dela na prévia do `Remover API gerada`; conferir também se a gravação da metadata falhou, porque o Apply segue nesse caso (`B140`); (2) decidir com o mantenedor se a Procedure fica retida na metadata, se volta a esqueleto (a do Delete faz as duas coisas quando a retirada é confirmada), se as recusas tardias devem ser antecipadas e se tirar o List com o BC mantido deve ser permitido; (3) corrigir junto os comentários de `ResolveRetainedProcedureNames` e `ResolveServicesToSkeleton`, e os documentos 04, 05, 07, 08, 10, 12 e 22 e a nota operacional da FASE 6 deste documento, que chamam os quatro serviços de obrigatórios: o plano parcial só com List/Get é suporte publicado desde a `0.1.0-alpha.3`. Muda a DLL e pede smoke |
| B140 | No Wizard, a falha ao gravar a metadata não interrompe o Apply, e o diário o registra como concluído | A avaliar — registrado em 2026-12-23, por **dedução de leitura, sem medição na IDE**, a partir da revisão pré-push do `B139`. `TryWriteMetadataFile` devolve `false` e o relatório mostra o bloqueio, mas o Apply do Wizard ignora o retorno e chama `CompleteJournal`; o outro chamador do método confere o retorno. Avaliar se o diário deve ficar interrompido, e o efeito disso no `Recuperar operação interrompida`. Muda a DLL e pede smoke |

### Nota operacional — B138, registrada em 2026-11-01

**Observado.** Na `wsEducacaoSpTeste`, logo depois de um Apply do Wizard (criação da
`apiDistribuidora`), a janela Output mostrou, vindo de outra extensão instalada na IDE:
`========== LSI.Extensions started ==========`, `warning: Object GxOpenApiBuilder_OperationJournal
has no folder/module assigned` e `Failed: LSI.Extensions`. A mensagem não é da Genexus Open API
Builder.

**Contexto.** O diário durável nasceu na `S-B111` (F3) como File único da KB, na raiz, por ser da
KB inteira e não de uma API. O `GxOpenApiBuilder_Settings` e os `api<Nome>_Metadata` também ficam
em `Root Module`; o MCP lista os três com `parentPath='Root Module'`, e só o diário foi citado
pelo LSI nesta observação. Não está medido se o LSI avisa também dos outros, nem o que ele lê para
concluir que não há pasta ou módulo.

**A avaliar:** o que o LSI verifica; se o diário (e os demais Files da extensão) deve ganhar
pasta ou módulo explícito; e o efeito de mover o diário sobre o reencontro por `FileId` e sobre os
gates do diário. Sem decisão tomada.

### Nota operacional — B137, registrada em 2026-11-01

**Observado.** Em 2026-11-01, no preparo do smoke do `B108` (DLL do commit `9654beb`), o Wizard
aberto sobre a `Teste` (`wsEducacaoSpTeste`, quatro níveis, API com List, BC e Delete) mostrou a
aba «Contrato reconstruído» com o aviso «Contrato reconstruído bloqueado: a Transaction tem
subníveis e a metadata recuperada não contém levels». Com o contrato não saudável, o Wizard
desmarcou e desabilitou todas as etapas, inclusive Completar REST via Business Component. O
serviço Delete, que vem marcado do contrato da API existente, ficou sem a etapa de que depende, e
o «Próximo» rumo ao Resumo recusou com «O serviço Delete exige Completar REST via Business
Component no mesmo Apply...». Cancelado em seguida, sem escrita na KB (Output `B034`).

**Por que a mensagem engana.** O usuário vê a recusa do Delete e é levado a marcar a etapa BC,
que está bloqueada; a causa — o bloqueio do `B110` — só aparece no rodapé da aba de contrato e
nas abas de geração. A leitura do código indica que o comportamento é anterior ao `B108`: a
verificação `IsDeleteAllowed` roda ao montar a seleção, depois de o estado não saudável ter
desmarcado o BC.

**Reprodução preservada.** A `apiTeste_Metadata` tem 2346 bytes (contra 174 665 da
`apiEscola_Metadata`), coerente com a metadata reconstruída pela recuperação de metadata órfã,
sem `levels`; é a mesma metadata que bloqueou o Sync na validação do `B131` (nota do `B136`). A
`apiTeste` fica como está para a frente deste item encontrar a situação igual.

**Sem decisão tomada** sobre a correção: dar precedência à mensagem do `B110` ao montar a
seleção, ou não exigir a coerência Delete/BC quando nenhuma escrita será pedida.

### Nota operacional — B136, registrada em 2026-10-24

**Origem.** No plano do `B131`
(`Docs/Implementation/2026-09-27-B131-PLANO-SYNC-SEM-DIFERENCA.md`, decisão D4), o mesmo vício
corrigido no ramo sem diferença do Sync foi encontrado em mais dois pontos e deixado fora do
escopo: o `catch` externo de `ExecuteSynchronizeWithTransactionCore` e o de
`ExecuteRemoveGeneratedApiCore` chamam `ShowFinalReport(report, TimeSpan.Zero, …)`. Observado na
validação do `B131` em 2026-10-23: um Sync na `Teste` (`wsEducacaoSpTeste`), bloqueado porque a
metadata reconstruída pela recuperação de metadata órfã não tinha o contrato, terminou com
`Resultado='Interrupted'` e `DuraçãoMs=0` (`Docs/Implementation/2026-10-24-B131-SYNC-SEM-DIFERENCA-ACEITE-IDE.md`,
seção 2).

**Por que não é só trocar o argumento.** Nos dois métodos o cronômetro do relatório
(`stopwatch`) é declarado dentro do `try`, e o `catch` externo não o enxerga. Corrigir exige
declarar um cronômetro visível no `catch` e decidir o que a duração mede numa falha: do início
do comando até o erro, ou só a fase que estava em andamento.

**Impacto.** Só apresentação: o resultado («interrompido») e a mensagem de erro já saem certos, e
nada é gravado na KB por causa disso. Quem lê o relatório vê «0 ms» numa operação que levou
segundos.

**Sem decisão tomada** sobre a semântica da duração na falha.

### Nota operacional — B129, registrada em 2026-09-25

*Registro histórico: o `B129` foi fechado em 2026-09-28 (ver a linha da tabela).*

**Origem.** No pré-push do `B109` ramo C (`c4202c6`), o orquestrador passou com 71 checks, e o
único build executado foi o da solution canônica (`dotnet.build`). A build da solution
`GenexusOpenApiBuilder.Gx18u13.sln` foi feita à mão depois, fora do orquestrador, e passou (0
erros, só o `MSB3277` conhecido da linha satélite).

**Por que é assim hoje.** Decisão D45 do plano
`Docs/Decisions/2026-08-12-PLANO_SUPORTE_PARALELO_GX18U13_OPCAO_B.md`: o satélite referencia
DLLs Artech da instalação U13 copiadas para `Src/Lib/Gx18u13/`, que é gitignored (D44) porque
DLL proprietária não entra no repositório público. Um clone sem essa pasta não compila o
satélite, e o pré-push precisa dar o mesmo resultado em qualquer clone; o meta-teste do checker
exige `warnings` vazio e proíbe o checker de invocar `Tools/`, Program Files ou DLL. A build do
satélite fica no corte de release (D31).

**O risco.** Os dois `.csproj` compilam o mesmo código-fonte contra SDKs diferentes. Um uso de API
que exista no U14+ e não no U13, ou uma assinatura diferente, só aparece no corte, quando a
frente que o introduziu já foi fechada. Hoje a cobertura depende de hábito: vários documentos de
evidência (`B095`, `B096`, `B097`, entre outros) registram a build satélite manual, mas nada
obriga a fazê-la.

**Por que média, e não alta.** O defeito não chega ao usuário: o corte compila o satélite antes de
publicar e o rito de release confere o asset. O custo de descobrir no corte é retrabalho e atraso
do corte, não DLL quebrada publicada. E a build acusa só diferença de compilação: divergência de
comportamento do SDK U13 em runtime escapa de qualquer gate de build, com ou sem esta mudança.
Por outro lado, o número de cortes é alto (nove Alphas até aqui) e a distância entre corte e
frente tende a crescer — por isso a revisão tem prazo: antes do próximo corte.

**Opções para a revisão, sem decisão tomada:**

1. manter a D45 e tornar a build satélite item obrigatório da checklist de fechamento de frente
   no `AGENTS.md`, quando a frente toca `Src/`;
2. check condicional no orquestrador: roda quando `Src/Lib/Gx18u13` está populada e sai
   `skipped` — não `warning` — quando não está; exige emendar a D45 e o meta-teste
   `Tests/PrePushChecker/Test-OpenApiBuilderPrePushChecks.ps1`;
3. script separado de pré-corte, fora do pré-push, chamado pelo rito de release e pela checklist
   de frente.

Relaciona-se a `B117` (localização da saída satélite) e `B118` (build satélite dentro do Codex).

### Nota operacional — B131, registrada em 2026-09-25

**Observado.** Na `Empresa` da `fabricabrasil18test`, logo depois de um Wizard, o `Sincronizar`
não encontrou diferença (221 campos inalterados) e o relatório final saiu com
`Resultado='SuccessWithWarnings'`, `Avisos=1` («Nenhuma diferença entre Transaction e metadata…»)
e `DuraçãoMs=0`, embora a Output registrasse `Sync PreviewMs=4920`.

**Causa, lida no código.** No ramo sem diferença do Sync, em `Package`, o relatório é montado com
`noOpReport.AddWarning(...)` e exibido com `ShowFinalReport(noOpReport, TimeSpan.Zero, ...)`. O
coletor já tem `AddInformation`, e o cronômetro da pré-visualização (`previewWatch`) está
disponível no mesmo método.

**Correção sugerida, sem decisão.** Registrar a ausência de diferença como informação — o
resultado passaria a `Success` — e passar ao relatório o tempo da pré-visualização. Conferir antes
se algum gate ou documento público descreve o `SuccessWithWarnings` desse caso.

**Remissão de 2026-10-24:** B131 fechado. O relatório do `Sincronizar` sem diferença sai como
`Success`, com a frase em «Informações», e a duração é a da pré-visualização. Evidência:
`Docs/Implementation/2026-10-24-B131-SYNC-SEM-DIFERENCA-ACEITE-IDE.md`. O texto acima fica como
registro de 2026-09-25.

### Nota operacional — B130, registrada em 2026-09-25

**Evidência.** Na sessão do `B109` ramo C (`Docs/Implementation/2026-09-25-B109-RAMO-C-DIAGNOSTICO.md`,
seção 6), o Apply da `Empresa` na `fabricabrasil18test` rodou logo depois de um Remover que
apagara o Folder `EmpresaOpenApi`. O Apply criou o Folder e o SDT
`sdtEmpresa_API_CreateRequest_CriacaoVolumes` e parou na confirmação do SDT. O diálogo de
`Recuperar operação interrompida` listou os dois como «previsto: Update; na KB: Present», e o
relatório final do mesmo Apply dizia `Criados=1`: os dois registros se contradizem.

**Causa.** `ApiPlanOperationJournalReceiptMapper.ResolveAction` devolve `Create` só quando o nome
está em `report.CreatedObjectNames` (ligado por `AttachPersistence` no Apply e no Sync em
`Package`). O relatório recebe o objeto depois que a etapa conclui; numa etapa interrompida, o
que foi gravado antes da falha nunca entra na lista e sai como `Update`. O caso atingido é
justamente o que a recuperação existe para tratar.

**Consequência medida (mesma data, elevou a urgência para média).** O reteste depois da recuperação reencontrou o `EmpresaOpenApi` criado pelo Apply interrompido e o tratou como reutilizado: «Folder preexistente ... será reutilizado; ... nunca será removido pela remoção desta API». O Remover seguinte anunciou «reutilizado; nunca apagar» e deixou o Folder na KB (`FolderShouldBeRemoved=False`, `Preservados=5`); foi apagado à mão. Mecanismo: o Apply interrompido criou o Folder e parou antes da metadata; o único registro durável da criação era o diário, que a marcou como `Update`; sem posse comprovada, a regra do `B123` (Description sozinha não prova posse) trata o Folder como alheio. É o resíduo que o `B123` existe para eliminar. Correção possível, sem decisão: uma reaplicação sobre envelope encerrado por `Discard` herdar a posse do Folder que aquele envelope registrou como `Create` — o que depende primeiro de o diário registrar `Create` corretamente.

**Também em operação concluída (mesma data, à tarde).** Num Apply que terminou, o Folder criado nele saiu `previsto: Update`, enquanto SDTs, Procedures e API Object saíram `Create`: o Folder, ao que parece, nunca entra na lista de criados do relatório. Detalhe na seção 8 do documento do ramo C.

**Por que era tida como não urgente.** Busca no código em 2026-09-25: `JournalInventoryAction.Create` é
produzido pelo mapeador e aceito pelo validador do schema; nenhum consumidor decide por ele. A
recuperação faz `Discard`, que não apaga nada, e a posse do Folder vem da metadata (`B123`), não
do diário.

**Correção proposta, sem decisão tomada.** O passo físico declara a intenção antes do `Save` — ele
sabe se instanciou um objeto novo ou reencontrou um existente —, e o recibo carrega essa
intenção; o mapeador passa a lê-la do recibo, e não do relatório. Toca a assinatura de
`ApiPlanPersistenceCore.Persist` e as 19 chamadas físicas do inventário de
`Tests/PersistenceProbe/Test-ApiPlanPersistenceSeamCoverage.ps1`. Não misturar com uma frente
que esteja medindo os writers em campo: mudar o emissor no meio invalida a evidência da DLL
instalada.

### Nota operacional — B134, registrada em 2026-09-27

**Observação de campo.** Durante a validação IDE do `B110`, o mantenedor notou que desmarcar
SDTs também desmarca Procedures. A observação está registrada em “Observações e limites” de
`Docs/Implementation/2026-09-27-B110-VALIDACAO-IDE.md`; o registro não a vincula ao cenário 6
nem a uma Transaction específica.

**Questão a estudar.** Comparar uma aba comum com seções de SDTs e Procedures com a organização
atual em abas separadas. Avaliar se as abas atuais ajudam a distinguir os artefatos e decisões
de geração, como a dependência fica visível para o usuário e se o espaço disponível na tela
exige manter a separação. A hipótese de limitação de espaço ainda não foi medida.

**Limite.** A observação confirma a dependência unidirecional do controle, mas não demonstra
defeito de geração, necessidade de espaço nem que os conteúdos devam ser combinados. O item é
um estudo de UX; não implica alteração imediata do Wizard.

### Nota operacional — B127, registrada em 2026-09-21

**O que é.** O smoke §6 do `B123` (quatro cenários) fechou na DLL de `05da79a`. No mesmo dia,
`86ef414` alinhou anúncio/contagem do Preview ao GUID e `c358fb2` impediu herança de posse
para homônimo com GUID novo. Ambos têm gate offline; nenhum tinha evidência IDE até o
fechamento abaixo.

**O que não é.** Não invalida os quatro PASS do núcleo V4/posse/terceiro/B115. Não é o
`B126` (confirmação vs Description; **fechado** 2026-09-22).

**Remissão — 2026-09-22: fechado.** Re-smoke IDE na `Teste`/`wsEducacaoSpTeste`: Preview com
GUID divergente → `reutilizado; nunca apagar` (cancelado); Apply com GUID falso →
`ownedByThisApi=false` + GUID vivo. Evidência:
`Docs/Implementation/2026-09-22-B127-RESMOKE-GUID-HOMONIMO.md`.

**Fora de escopo.** Anúncio Description/`B126`; Preview pós-aborto/`B125`.

### Nota operacional — B126, registrada em 2026-09-21

**O que é.** Com `ownedByThisApi=true`, a confirmação dizia «próprio da API; a remoção apaga se
ficar vazio». Em `DeleteOwnFolder`, Description diferente da canônica/legada (ou contêiner
inesperado) devolvia `Preserved` **sem** o aviso tipado de Folder não-vazio. O usuário podia
concluir que o Folder saiu e ele permanece.

**O que não é.** Não é falha de posse/GUID na fila; a fila está correta. Não é o «nunca
apagar» de Folder sem posse. Pré-existente ao `B123`; o B123 amplia o alcance porque mais
Folders entram na fila com posse.

**Remissão — 2026-09-22: fechado.** Código offline + smoke IDE na `Teste`/`wsEducacaoSpTeste`:
recriação com posse, Description editada, anúncio «será preservado», Folder permanece,
aviso tipado no B081. Evidência:
`Docs/Implementation/2026-09-22-B126-CONFIRMACAO-FOLDER-DESCRIPTION.md`.

**Fora de escopo.** Preview pós-aborto (`B125`); re-smoke Preview-GUID/homônimo (`B127`); mudança de schema da metadata.

### Nota operacional — B125, registrada em 2026-09-17

**O que era.** Depois de um `Remover API gerada` abortado com objetos já excluídos
(`JaRemovidos>0`, diário `Partial`), um segundo clique em Remover montava o diálogo de Preview a
partir de `ApiPlanGeneratedApiRemovalPlan.FromMetadata`. A metadata **não** era reescrita no meio
da fila; objetos já ausentes na KB (ex.: `apiTeste`, procedure `List`) continuavam na lista que
o usuário confirmava.

**O que não é.** Não é o caso «Preview divergente → zero exclusões» (item 145 / decisão 7 do
plano B082), nem a retomada por `Recuperar`/`ContinueRemovePass` (que já trata ausentes). No
fluxo observado, o segundo Remover encerrou em `GateBlocked` pelo diário parcial — **não** chegou
a excluir; o dano medido é Preview mentiroso, não exclusão errada.

**Remissão — 2026-09-22: fechado.** O re-smoke na IDE em `Teste`/`wsEducacaoSpTeste` confirmou
o Preview com 0 Procedures, 14 SDTs próprios presentes e 10 alvos já ausentes separados; a
recusa da confirmação não alterou a KB. A recuperação usou o inventário durável original e
removeu os 15 alvos restantes no mesmo envelope. Evidência:
`Docs/Implementation/2026-09-22-B125-VALIDACAO-IDE-PREVIEW-POS-ABORTO.md`.

**Fora de escopo.** Regra de documento de evidência (`B124`); residual do `B082`
(**fechado** 2026-09-17, `Docs/Implementation/2026-09-17-B082-ETAPA-1B-ACEITE.md`);
mudança de schema da metadata.

### Nota operacional — B124, registrada em 2026-09-16

**Remissão — 2026-09-21:** item **fechado**. A regra foi definida e publicada no documento 15
§18.2 e no `AGENTS.md`, com aviso não bloqueante `evidence-doc-required:*` no checker; o
enunciado foi realinhado a «campo: IDE ou runtime HTTP». Plano:
`Docs/Implementation/2026-09-21-B124-PLANO-REGRA-DOCUMENTO-EVIDENCIA-IDE.md`; primeira aplicação
(itens 142–149): `Docs/Implementation/2026-09-16-B082-ETAPAS-2-3-SESSAO-B-ACEITE-IDE.md`. Os
quatro pontos «O que estudar e decidir» abaixo ficam decididos pela régua do plano (§3).

**Remissão — 2026-09-17:** a cobertura citada abaixo nasceu com o item 142. Sessão B e Etapa 3
do `B082` fecharam depois; a evidência vigente no checkpoint é **142–149**. O enunciado do item
(definir a regra) permanece. O Preview pós-aborto saiu deste «Fora de escopo» e virou o
**`B125`**. Residual do plano `B082` neste parágrafo: **fechado** (Etapa 1B aceita
2026-09-17, `Docs/Implementation/2026-09-17-B082-ETAPA-1B-ACEITE.md`).

**O sintoma.** O smoke parcial da Etapa 2 do `B082` (guarda com Recuperar, diálogos unificados,
oferta proativa, `ContinueRemovePass`) foi exercido na IDE e registrado com cuidado no **item 142**
do checkpoint, no progresso Sessão B do plano e no Validated do `CHANGELOG`. Não nasceu, porém, o
documento espelho em `Docs/Implementation/` no molde da 1A (`…-B082-ETAPA-1A-ACEITE.md`) ou das
F1/F2 (`…-ACEITE-IDE.md`). Quem retoma a frente numa sessão nova precisa remontar a bateria a
partir de um parágrafo longo do log. O mesmo vale para a série **142–149** (aceite Sessão B e
Etapa 3): evidência só no checkpoint/`CHANGELOG`, sem doc espelho.

**O que este item não é.** Não é “escrever agora o doc que faltou” como único entregável, nem
obrigar doc dedicado para todo clique. O caso 142 (depois 142–149) é a **prova do gap**; a
entrega é a regra.

**O que estudar e decidir noutra sessão.**

1. **Critério de obrigatoriedade.** Quando o item do checkpoint basta (correção pontual,
   smoke de uma linha) e quando o doc dedicado é obrigatório (aceite de etapa, Sessão B de
   retomada, bateria com mais de um cenário, ou quando o Validated do release citaria a evidência).
2. **Conteúdo mínimo do doc**, quando existir: KB/Transaction; commit ou hash da DLL; passos
   na ordem; resultado esperado × obtido (Output e/ou print); o que passou; o que ficou aberto;
   problemas observados sem correção na sessão.
3. **Momento.** Escrever na mesma sessão do teste, ou aceitar rascunho no item e promover a doc
   no fechamento da Sessão B / da etapa.
4. **Primeira aplicação.** Redigir a evidência do smoke/aceite 2026-09-16 (itens **142–149**) sob
   a regra aprovada — não inventar o doc antes do critério.

**Fora de escopo deste item.** Preview pós-aborto com alvos já apagados na lista (`B125`);
residual do `B082` (**fechado** 2026-09-17; plano de hardening).

### Nota operacional — B122, registrada em 2026-09-15

**O sintoma.** Numa única sessão de trabalho, um agente criou **39 scripts Python descartáveis**
no scratchpad para aplicar edições de texto neste repositório. Todos faziam a mesma coisa: abrir o
arquivo com encoding explícito, procurar uma âncora, substituir, gravar com quebra de linha
explícita. Nenhum sobreviveu à sessão, nenhum foi revisado, e nenhum pode ser reexecutado por
outra pessoa.

**Por que o agente não usou a ferramenta de edição direta.** Ela resolve uma edição por vez, com
verificação de unicidade por edição. O que faltava era o resto:

1. **Lote atômico.** Uma mudança de contrato costuma tocar cinco ou seis pontos que só fazem
   sentido juntos. Aplicar um a um deixa o arquivo consistente apenas no fim; se a terceira âncora
   não existir mais, as duas primeiras já foram gravadas. O certo é **conferir todas as âncoras
   antes de gravar qualquer uma**.
2. **Quebra de linha e encoding por construção, não por decisão.** Este repositório tem
   `.gitattributes` com `eol=lf` explícito para `*.md`, `*.yml` e `*.yaml`. Demais tipos
   (incluindo `.cs` e `.ps1`) ficam sem `eol=` no attributes — a working tree pode ser LF,
   CRLF ou MIXED. Cada um dos 39 scripts **escolheu à mão** qual usar. Acertar 39 vezes
   seguidas é sorte administrada, não processo. O mesmo vale para a proibição de BOM, que
   hoje depende de o agente lembrar de `UTF8Encoding($false)`. Remissão — 2026-09-18: a
   redação anterior desta nota que associava «`.cs` em CRLF via attributes» estava imprecisa;
   a medição e o contrato vigentes estão em
   `Docs/Implementation/2026-09-18-B122-PLANO-EDICAO-TEXTUAL-ANCORADA.md`.
3. **Unicidade da âncora.** O padrão que os 39 usaram foi `assert âncora in texto` seguido de
   substituir a primeira ocorrência. Isso **não** verifica que a âncora é única: numa âncora curta
   ou repetida, a substituição acerta a primeira e ninguém percebe. A verificação correta é contar
   as ocorrências e recusar quando forem diferentes de uma.
4. **Prévia antes de gravar.** Não havia como ver o efeito sem já tê-lo causado.
5. **Rastro.** O que foi alterado, e com que âncora, morre com a sessão. Numa revisão pré-push,
   isso é justamente o que se quer poder reler.

**Direção recomendada.** Um script versionado em `scripts/` — `Apply-TextPatch.ps1` —
que receba um manifesto `{path, ops[{from,to}]}`, **valide todas** as âncoras (existe e é
única) no original, revalide no buffer antes de cada substituição (D16), derive quebra de
linha e encoding da política do alvo / `.gitattributes` em vez de aceitá-los como parâmetro,
recuse BOM e MIXED, ofereça `-WhatIf`, e registre o que aplicou em JSON no stdout. Fica no
repositório porque é aqui que a política de EOL vive; promover a skill global só depois de a
ferramenta provar valor em uso real. Plano e aceite:
`Docs/Implementation/2026-09-18-B122-PLANO-EDICAO-TEXTUAL-ANCORADA.md`.

**O que esta nota não afirma.** Não há evidência de que algum dos 39 scripts tenha corrompido
arquivo: os gates mecânicos, o build e a releitura das seções alteradas passaram em todas as
rodadas. O item existe porque o método dependia de o agente acertar à mão, toda vez, aquilo que
uma ferramenta deveria garantir — e porque a regra global de edição segura de `.md` longos já
alerta exatamente para esse risco.

### Nota operacional — B118

B118 nasceu do diagnóstico de 2026-09-10: o `dotnet` iniciado pelo Codex sob o sandbox nativo do Windows falhou ao gravar em `artifacts/gx18u13/obj`, enquanto o mesmo build executado no PowerShell normal do usuário concluiu e gerou a DLL canônica. O sintoma não deve ser tratado automaticamente como ACL corrompida do repositório.

Escopo do item:

1. definir e documentar o perfil de permissões adequado para sessões de build;
2. criar um único script de preflight/build que detecte o contexto efetivo, desligue os servidores de build, execute o fluxo normal e valide a DLL canônica, a cópia raiz e os hashes;
3. fazer a sessão falhar cedo, com diagnóstico explícito, quando o processo estiver no usuário restrito do sandbox;
4. validar o fluxo em uma nova sessão sem copiar comandos entre janelas.

Fora do escopo por padrão: `icacls` amplo, `takeown`, build elevado, redirecionamento permanente de `obj/bin` e qualquer alteração em `C:\Program Files (x86)\GeneXus`.

Critério de aceite: uma nova sessão do Codex executa o build U13 pelo fluxo normal, produz `artifacts/gx18u13/bin/Release/net471/GenexusOpenApiBuilder.Extension.dll`, atualiza o asset raiz com o mesmo SHA-256 e entrega um relatório claro sem intervenção manual do usuário.

**Atualização da S-B111 — 2026-09-10.** A documentação dos planos F1, F2 e F3 foi
consolidada com as decisões aprovadas: Modo A, diário único por KB sem histórico, ciclo
`Prepared`/`Active` como fases do envelope, `Pending`/`Running`/`Partial`/`OutcomeUnknown`
como estados não terminais, `OperationId` separado de `ApplicationId`, B115 dentro do
escopo gerenciado, `OutcomeUnknown`, `StillPresentAfterDelete`, fila de remoção por
passadas e comando unificado de recuperação. O painel CLI de quatro revisores respondeu
`REVISAR` em todos os pareceres, com diversidade de três famílias de modelo; os ajustes
documentais da segunda rodada e as clarificações úteis dos pareceres solo posteriores do
MiMo V2.5 Pro e do Codex GPT-5.6-luna foram incorporados e commitados; a rodada manual do
Cursor, o parecer solo do Claude Code Opus 5 e o parecer solo do OpenCode Go DeepSeek V4 Pro
responderam `APROVAR COM RESSALVAS`, suas ressalvas úteis foram aplicadas e a decisão
humana autorizou a implementação da F1. A F1 foi implementada e recebeu validação manual
na IDE em 2026-09-10/11 para encerramento da frente, com a exceção explícita do `B121`:
o guard B055 de Business Component sem habilitação passou no preflight, enquanto o perfil
Sync somente List não foi comprovado isoladamente. O aceite e a reconciliação estão registrados em
`Docs/Implementation/2026-09-10-S-B111-F1-ACEITE-IDE.md` e
`Docs/Implementation/2026-09-10-S-B111-F1-RECONCILIACAO-EVIDENCIA.md`;
a revisão por pares não foi encerrada e B109, B110, B112, B113 e B114 permanecem fora da
S-B111.

**Atualização da S-B111 — 2026-09-12.** A implementação local da F2 foi concluída com bateria
offline e build Release aprovados. O cenário positivo do `Wizard` para `Laudo`, com `List`,
`Get`, `Create`, `Update`, `Business Component` apto e `FinalWriter='List'`, foi aceito na IDE:
`ApiSaveCount=1`, `PersistenceReceipts=10`, `PersistenceStageFailures=0`, `Bloqueados=0` e
recibos confirmados. A F2 permanece aberta para falhas controladas e habilitação diferida de
Business Component. O relatório contém a ressalva conhecida de listar SDTs reencontrados sem
gravação física em `Atualizados=14`; a correção dessa contagem foi deliberadamente postergada.
Evidência: `Docs/Implementation/2026-09-12-S-B111-F2-ACEITE-IDE.md`.

**Atualização da S-B111 — 2026-09-13.** O reteste da habilitação diferida de
Business Component na `Produto`, o cancelamento cooperativo durante o Apply, a
recomposição posterior e o teste adicional 4 na `Empresa` foram aceitos na IDE.
O teste 4 foi uma criação nova na KB grande `FabricaBrasil18Test`, com 13
subníveis, `Criados=55`, `PersistenceReceipts=59`, `PersistenceStageFailures=0`
e `Bloqueados=0`; todos os recibos ficaram confirmados e presentes. A medição
de `79041 ms` fica registrada como telemetria atual de escala, sem comparação
estatística com o histórico de reencontro de DLL anterior. A F2 permanece
aberta somente para as fronteiras de falha controlada e os ajustes já
postergados. Evidência: `Docs/Implementation/2026-09-12-S-B111-F2-ACEITE-IDE.md`.

**Fechamento da S-B111 F2 — 2026-09-13.** As três fronteiras controladas foram
capturadas na `Teste` descartável: retorno sem mutação antes de `SDT.Save`,
confirmação divergente após `API.Save` e falha antes de `Procedure.Delete`.
Houve recuperação B115 e limpeza idempotente dos objetos restantes. A F2 está
encerrada; journal durável, reconciliação e retry continuam exclusivamente na
F3. Evidência: `Docs/Implementation/2026-09-12-S-B111-F2-ACEITE-IDE.md`.

**Início da S-B111 F3 — 2026-09-14.** As etapas P0 e P1 da F3 foram implementadas
offline. A metadata de negócio passou a ser emitida como `GOAB_API_METADATA_B060_V3`,
com `ownership.applicationId` no payload e no fingerprint e leitura ainda tolerante a
V1 e V2 sem regravação implícita; e o schema V1 do diário
`GxOpenApiBuilder_OperationJournal` ganhou modelo, serializer canônico determinístico,
`snapshotHash` SHA-256 e validador que recusa envelope inválido antes de qualquer
`File.Save()`. Evidência:
`Docs/Implementation/2026-09-14-S-B111-F3-P0-P1-IMPLEMENTACAO-OFFLINE.md`.

**Condição para o próximo corte — 2026-09-14, atualizada na mesma data.** A etapa P2 da F3
cria na KB do usuário o File `GxOpenApiBuilder_OperationJournal` e permite que Apply e
Sincronizar sejam bloqueados por um estado do diário. Enquanto não havia comando de
recuperação, a única saída desse bloqueio era apagar o File à mão, e a condição era entregar
a P6 **ou** documentar o contorno. A P6 foi implementada em 2026-09-14 — comando
`Recuperar operação interrompida` nas duas superfícies e nos três idiomas —, mas **sem
validação na IDE**: a condição passa a ser a P8. Um corte com a P2 dentro exige a validação
integrada da P8, ou `Docs/Public/DEMO.md` e os três `README` explicando o File, o bloqueio e
o comando, com aviso nas notas do corte. Detalhe: seção 7.1 de
`Docs/Implementation/2026-09-14-S-B111-F3-P2-DIARIO-NA-KB.md`.

**Satisfeita em 2026-09-15.** A condição é uma disjunção, e o **primeiro** ramo foi cumprido: a
P8 está validada e concluída, com os nove cenários exercidos. O corte **não está bloqueado** por
esta condição. O que continua pendente é outra coisa, e por outra regra: o rito do corte, no
`AGENTS.md`, manda atualizar `Docs/Public/DEMO.md` e os três `README` quando a entrega muda
comportamento visível — e um comando novo no menu muda. Isso é item da sessão do corte, não gate
desta condição.

**Etapa P2 da S-B111 F3 — 2026-09-14.** O diário passou a existir na KB: Apply e
Sincronizar registram a intenção no File único `GxOpenApiBuilder_OperationJournal` antes de
qualquer gravação de negócio, em duas fases confirmadas, e o fecham na conclusão, na falha
de etapa e no aborto. Um envelope anterior não terminal bloqueia a operação seguinte em vez
de ser sobrescrito. Reconciliar e continuar operações permanecem abertos, nas etapas P3 a
P6. A P2 foi **validada na IDE em 2026-09-14**, nos quatro fluxos que cobre — Apply de
criação, Apply de reencontro, Apply abortado com bloqueio da operação seguinte e Sync com
delta —, em `wsEducacaoSpTeste` e `FabricaBrasil18Test`. O custo do diário ficou em 182 ms
sobre um Apply de 44,2 s na KB grande, contra os ~4,4 s do orçamento, que recebeu nota de
remissão no plano. Evidência:
`Docs/Implementation/2026-09-14-S-B111-F3-P2-DIARIO-NA-KB.md`, seções 6.1 a 6.8.

**Etapa P3 da S-B111 F3 — 2026-09-14, offline.** O bloqueio do diário deixou de ser uma
frase: o gate estendido classifica o motivo com a precedência fechada da decisão 24
(`JournalUnavailable`, `DurabilityUnknown`, `GateBlocked`, `PreconditionFailed`), cada um com
`reasonCode` estável, a pré-condição que reprovou e contexto estruturado. Duas lacunas foram
fechadas: um diário de outra KB era aceito como governante desta, e `Prepared` era
indistinguível de um envelope ativo. O enum `blockReason` recebeu `UserAborted` — mudança
incompatível de schema, feita enquanto o V1 não saiu num release. **Validada na IDE em
2026-09-14** na `Escola` da `wsEducacaoSpTeste`, nos cinco cenários do roteiro — inclusive os
dois caminhos que passavam antes da P3, o diário de outra KB e a colisão externa. Um sexto cenário,
nascido da bateria, expôs que a fronteira `ApiPhysicallySaved` era registrada sem gravação do
API Object. Quatro correções foram aplicadas e validadas em campo na mesma
data — fronteira exigindo `ApiSaveCount > 0`, `composite.apiGuid` apontando para o API Object,
`SetMainObject` deixando de declarar persistência e a remoção do fallback equivalente no
construtor do relatório, que sobrevivera à terceira. Gate novo `tests.journalFrontierSentinel`
e casos novos em `tests.applicationFinalReport`, verificados por mutação. **A P3 está
concluída**; a etapa seguinte era a P4. Seções 6 e 9 de
`Docs/Implementation/2026-09-14-S-B111-F3-P3-GATE-ESTENDIDO.md`.

**Etapas P4 a P7 da S-B111 F3 — 2026-09-14, offline.** A remoção passou a registrar a
intenção com o inventário completo antes do primeiro `Delete()` e a excluir por uma fila
única de todos os tipos removíveis, em passadas, com orçamento `max(1, itens da fila)` e
checkpoint durável ao fim de cada uma; só um alvo comprovadamente presente depois do Delete
volta para a fila, e um resultado indeterminado bloqueia sem retry. Nasceram os serviços de
recuperação — leitura e validação do diário, releitura de cada alvo por identidade,
reidratação que devolve uma única etapa autorizada e executor que revalida o snapshot antes
de mutar — e o comando `Recuperar operação interrompida`, nas duas superfícies de menu e nos
três idiomas, com a preferência `ShowRecoveryOptionProactively` ligada por padrão. **Duas
mudanças precisam ser conhecidas antes do teste:** remover duas vezes a mesma API agora
bloqueia, porque um alvo previsto e já ausente encerra a operação em remoção parcial; e a
continuação de um `Apply` ou `Sync` interrompido não foi entregue, porque o envelope guarda
identidade, hash de contrato e flags, não o contrato. Para esses envelopes, a recuperação
oferece **encerrar o registro** — estágio terminal `Discarded`, sem apagar objeto nenhum —,
que substitui o contorno de apagar o File do diário à mão. Gates novos `tests.removalQueue` e
`tests.operationJournalRecovery`. Evidência:
`Docs/Implementation/2026-09-14-S-B111-F3-P4-P7-IMPLEMENTACAO-OFFLINE.md`.

**Etapa P8 da S-B111 F3 — 2026-09-14 e 15, concluída.** Dos nove cenários da seção 9 do plano, oito passaram e um foi reformulado pelo que mediu; a **F3 e a sprint `S-B111` foram encerradas em 2026-09-15**, por decisão humana. O registro abaixo descreve a bateria na ordem em que ela aconteceu; os três últimos cenários estão nas seções 11 a 14 do documento de evidência. Quatro cenários passaram na `Teste` da
`wsEducacaoSpTeste`: remoção completa pela fila nova (`Removed`, uma passada, quatro
checkpoints), alvo previsto ausente antes do `Delete()` (`Partial` com
`TargetAbsentBeforeDelete`, nenhum objeto tocado), recuperação encerrando o registro de uma
remoção interrompida (`Discard`, mesmo `operationId`, nada apagado) e devolução da KB ao normal
pelo Wizard, com o `PlannedContractHash` idêntico ao da geração original. A bateria produziu
seis correções — diálogo próprio da recuperação, três rodadas de orientação nas mensagens de
bloqueio, limpeza do bloco técnico de diagnóstico e o módulo do File do diário, que nascia sem
módulo e foi apontado por uma extensão de terceiros. O quinto cenário — Apply abortado no meio, com bloqueio da operação
seguinte, oferta da recuperação, encerramento do registro e Apply normal depois — passou em
2026-09-15 e expôs um defeito **publicado na `0.1.0-alpha.7`**: a janela de progresso ficava
viva, com `Abortar` ativo, atrás do relatório final. Os quatro cenários que restavam fecharam em 2026-09-15: a
**retomada de remoção interrompida** — primeira execução de `ContinueRemovePass` em campo, no
mesmo envelope, terminando em `Removed` —, a **remoção de API legado** em três variantes, com
adoção tardia na válida e bloqueio antes do primeiro `Delete()` nas duas insuficientes, e a
**medição na KB grande** nas duas metades, com mediana de 33,0 ms por gravação no Apply e 32,8 ms
na remoção, contra um teto de 60, e `P=1` nas três remoções de 50 alvos. Saíram deles seis
correções de texto e o achado de que **70% do tempo da remoção são as varreduras por alvo**, não
o diário. O do envelope `Prepared` segue logo abaixo. O sexto cenário
mostrou que `Prepared` **não é alcançável pela interface** — CP1 e CP2 acontecem na mesma
chamada —, e no lugar dele nasceu a quarta ação da recuperação: encerrar o registro de uma
operação que gravou e parou no meio. Evidência:
`Docs/Implementation/2026-09-14-S-B111-F3-P8-VALIDACAO-IDE.md`.

**Dívida aberta e fechada em 2026-09-15 — localização do diário.** A bateria expôs que os textos da
recuperação, do gate e do store nasciam em português e não passavam pelo catálogo de saída; 147
frases foram cadastradas em espanhol e inglês em três rodadas, com asserções no gate
`tests.extensionOutputLocalization` e uma varredura que exige que a versão inglesa difira da
portuguesa. Restavam 47 frases que o usuário lê — 24 recusas de transição do
`ApiPlanOperationJournalCheckpoints`, 12 da `ApiPlanOperationJournalSession`, 8 do preflight do
`ApiPlanGeneratedApiRemover` e três avulsas. Elas escaparam das três primeiras rodadas porque não
nascem como mensagem de tela: nascem como `InvalidOperationException` e só viram tela
concatenadas a um prefixo que já é trilíngue. **Fechadas numa quarta rodada, na mesma data**, com
93 entradas novas. A rodada também corrigiu a própria sonda que as tinha medido: ela exigia acento
ou palavra-marcador em português e por isso não via as mensagens em ASCII sem acento de levas
anteriores (`nao e proprio da extensao`) — uma segunda sonda achou mais catorze. O que resta em
português está classificado como não-tela: contrato de programador, rótulo `Chave=valor` de
diagnóstico, `Detail` de observação não renderizado e conteúdo gravado no diário. Seções 8.2.4 e
8.2.5 do registro da P8.

**B106 — concluído em 2026-08-24.** O roteiro foi atualizado para a Alpha `0.1.0-alpha.4`, passou a registrar o checkbox de repasse das mensagens do Business Component e aponta para as notas da Alpha 4. A captura de Segurança foi explicitamente marcada como referência visual anterior; uma nova captura da UI permanece uma melhoria visual separada, sem bloquear a documentação textual.

**B107 — concluído em 2026-08-25.** O teste deixou de ler YAML publicado pelo Build da KB (`C:\KBs\...`): esse artefato pertence ao ambiente GeneXus, não ao pré-push deste repositório. A trava permanece offline sobre `Src/Domain/ApiPlan.cs` e, a partir de B096, também sobre `Src/Domain/ApiPlanSdtHierarchicalNaming.cs`, agora incluindo `sdt_API_ErrorMessage` além de `sdt_API_ErrorResponse` e dos padrões `_API_*` / serviços. Não foi absorvido pela Fase 0 (`Tests/GenerationBaseline/` cobre Source / Service Source / plano de SDT; a conferência de YAML publicado continua evidência pontual na IDE, prevista ao fim da Fase 4). Encontrado na revisão pré-push retroativa de 2026-08-24.

**B108 — preferências só na criação + checkboxes alinhados à KB com retração (planejado 2026-08-31; estacionado de 2026-09-05 a 2026-10-31; plano v2 aprovado em 2026-10-31).** O File `GxOpenApiBuilder_Settings` (B068) é default por KB. No diagnóstico de 2026-08-31, o Wizard aplicava esses defaults também no reencontro (`ApplyPreference`, `_applyBusinessComponentWhenReady`, `ResolveApplyBusinessComponentAfterGenerationRefresh`). Observado na `NotaFiscal`: após Apply com “Completar REST via Business Component” desmarcado, a reabertura religou o checkbox porque a preferência da KB estava marcada — e desmarcar BC só pulava o writer; o Source REST/BC permanecia; o B054 bloqueava o rebaixamento acidental.

Decisão aprovada na mesma data (escopo ampliado): (1) defaults da KB **somente na criação**; (2) no reencontro, checkboxes de geração **espelham a KB** (não o File); (3) Apply com etapa desmarcada **rebaixa** (List/BC) ou **remove** objetos (SDTs próprios, Procedures, API Object, metadata), com MessageBox ao desmarcar (default Não) e cascata de dependências; (4) Delete **some junto** com BC. Plano normativo: `Docs/Implementation/2026-08-31-B108-PLANO-PREFERENCIAS-E-RETRACAO.md`. ~~`B108` recuou em 2026-09-02 para a ação seguinte (1A do `B082`).~~ **Em 2026-09-05**, B108 foi estacionado e a pauta passou à sprint `S-B111`; a avaliação da F2 foi encerrada em 2026-09-13 e a F3/`S-B111` foram encerradas em 2026-09-15; ~~este item permanece estacionado.~~

**Revisão de 2026-10-31 (plano v2).** O mantenedor escolheu o `B108` como frente ativa, e o plano foi reconciliado com o código que entrou depois de 2026-09-05 (`S-B111`, `B110`, `B123`, `B131`). O diário só aceita `Delete` em envelope `Remove`, então a remoção de objetos no Apply do item (3) acima saiu do escopo: no reencontro, caixas de objetos existentes ficam travadas e a remoção fica com o `Remover API gerada`. Vigoram: rebaixamento de List e BC por `Save`, sob intenção explícita confirmada (sem ela, a trava B054 e as recusas `B070`/`B050` continuam); o Delete sai do endpoint e a `proc<Nome>_API_Delete` é rebaixada ao esqueleto `B100`, continuando na metadata; espelho de List e BC lido do Source, com Source divergente travado; API Object gravado por último. Detalhe e smoke de nove cenários: seções 0, 2, 3 e 6 do plano. **Remissão — 2026-11-01:** fechado depois do smoke na IDE; no caminho, o espelho do BC passou a ler as Procedures, e o estado misto deixou de travar (seções 2.2, 7.1 do plano e `Docs/Implementation/2026-11-01-B108-SMOKE-IDE.md`).

### Nota operacional — B095–B099 (Suporte a Transactions com Subníveis), registrada em 2026-08-20 (revisada em 2026-08-22 e em 2026-08-23)

A frente de subníveis (B095–B099) absorve a expansão estrutural do MVP durante a Sprint 9 para viabilizar o uso da extensão em KBs de produção reais (10,2% das transações em `Gx_FabricaBrasil` são multinível, com até 3 níveis e múltiplos subníveis paralelos). O plano e decisões estão detalhados em `Docs/Implementation/2026-08-20-SUPORTE-TRANSACTIONS-SUBNIVEIS.md`, na `Emenda técnica — 2026-08-20` e na `Emenda técnica — 2026-08-23` do registro de decisões do MVP.

**Revisão de 2026-08-23.** A especificação passou por revisão dirigida e ganhou duas fases além de B095–B099: a **Fase 0** (linha de base de não regressão para transações planas, por arquivos de referência) e a **Fase 7** (ciclo de vida sob hierarquia: releitura de contrato existente, preferências do Wizard e inventário dinâmico de remoção). A metadata passa a `schemaVersion` V2 com leitura tolerante a V1 e conversão apenas no apply.

### Nota operacional — B100 a B105, registrada em 2026-08-23

Os itens nasceram de duas revisões da mesma data — a primeira sobre a especificação de subníveis, a segunda sobre o plano de trabalho da sprint — e **não pertencem** à frente de subníveis; cada um tem gate próprio. `B102` e `B100` executam dentro da Sprint 9; `B105` entra na Sprint 9 se houver folga; `B101` e `B103` são candidatos à Sprint 10; `B104` fica para depois da Sprint 9.

**B105 — detalhe do erro escolhido pelo chamador.** O consumidor pode pedir menos detalhe do que o default configurado na API, nunca mais: se o mantenedor desligou o repasse porque a API é pública, nenhum parâmetro de requisição pode religá-lo. Sem essa regra de teto, a opção de desligar de `B102` viraria decorativa. Fica **fora** de `B102` porque acrescenta parâmetro aos serviços `Create` e `Update`, muda a assinatura no API Object, muda o YAML publicado e pede caso de teste HTTP próprio — enquanto o que a linha de base da Fase 0 precisa ter estabilizado é apenas o default por API.

**B102 — urgente, primeiro item da Sprint 9; concluído em 2026-08-24.** O registro de decisões estabelece, desde 2026-07-14, que a `Message` de erro é texto legível produzido pela aplicação e que a extensão não traduz mensagens do Business Component. Até 2026-08-23 a geração não cumpria essa decisão: em falha de `Save()`, respondia `422` com o texto fixo `"Business rules rejected the request."` e descartava as mensagens do BC. O código de 2026-08-24 implementa o repasse; o gate HTTP nos dois environments da KB `wsEducacaoSpTeste` (`apiTeste`) fechou na mesma data. Decisões fechadas na revisão de plano de 2026-08-23:

- **`Message` passa a `LongVarChar`**, com truncamento explícito pela geração em cerca de 2K e reticência final, no lugar do `VarChar(256)` que cortava em silêncio. A mudança é no SDT compartilhado `sdt_API_ErrorResponse`, que atinge toda API — e por isso precisa acontecer aqui, antes da linha de base da Fase 0. Nota de coerência e comprimento declarado do tipo: ver o **gate humano** no documento 27.
- **Forma do corpo, fechada em 2026-08-24.** O experimento na IDE aceitou `Messages[]` tipado por `sdt_API_ErrorMessage`. A geração atual emite essa coleção e mantém `Message` top-level concatenada por `" | "`, truncada visivelmente em cerca de 2K. O ramo de concatenação como forma única não se aplica. Evidência: `Docs/Implementation/2026-08-24-B102-EXPERIMENTO-E-GATE-HTTP.md`. Gate HTTP fechado nos dois environments: texto da rule, acento, truncamento 2045 + `...` = 2048, `Messages[]` com `business_rule`, opção desligada com texto genérico, filtro de `Msg()` (tipo 0) fora do 422. YAML de `apiTeste` declara `Messages` e não emite `maxLength`. Reencontro Alpha: cobertura parcial.
- **Somente mensagens de erro** são repassadas. No gate HTTP, `Error()` entra como tipo 1 e `Msg()` como tipo 0; o Create copia só `Type == 1`. Não afirmar `Warning = 2`.
- **Ligado por padrão**, com aviso quando `SecurityLevel = None`. Desligado por padrão manteria na prática o defeito atual para quem não sabe que a opção existe.
- **Preferência em dois lugares:** default por KB no File `GxOpenApiBuilder_Settings` e escolha por API persistida na metadata, sem a qual reabrir o Wizard perderia a decisão. Isso acrescenta `PrototypeWizardPreferencesCodec.cs` e `ApiPlanMetadataFileWriter.cs` ao escopo do item.

**Requisito obrigatório de compatibilidade:** o formato atual do bloco de erro precisa ser acrescentado às variantes reconhecidas pelo writer, sob pena de toda API gerada na Alpha passar a ser vista como source estranho no reencontro. Executou **antes** da Fase 0, porque altera o código gerado para todas as transações e obrigaria a recapturar a linha de base no meio da sprint.

**B100 — serviço `Delete`; concluído em 2026-08-30.** Frente própria após a Fase 7. Contrato: `200` com a chave primária removida; `404` em registro inexistente (a não idempotência do status fica declarada na documentação); `422` com `validation_error` em recusa do BC, inclusive por integridade referencial, sem classificar erro por texto de mensagem. Quatro camadas anti acidente: opt-in com padrão desligado; confirmação consciente ao marcar, reaproveitando `RequiresGenerationConfirmation`, com aviso de que apagar o cabeçalho apaga todas as linhas filhas na mesma transação atômica; `SecurityLevel` próprio por serviço, com aviso destacado quando `None`; e recusa do BC respeitada, sem exclusão forçada. Documentação pública revisada no mesmo fechamento (README ×3 e `DEMO`). HTTP: 401/404/200 nos dois environments da `apiNotaFiscal`; 422 de integridade no Framework (PostgreSQL dispensado). Evidência: `Docs/Implementation/2026-08-30-B100-DELETE-OPT-IN.md`. **Nota de 2026-08-24 — o condicionamento antecipado foi revertido** (histórica): entre 2026-08-23 e 2026-08-24, o documento 15 e o critério de aceite do documento 27 passaram a condicionar o `Delete` ao serviço "estar marcado no Wizard" antes de a UI existir; ambos foram restaurados à forma absoluta até este fechamento.

**B103 — reconhecimento de source por versão de contrato.** Para decidir se uma Procedure da KB foi gerada pela extensão, `ApiPlanBusinessComponentWriter` compara o source atual contra um catálogo de formas conhecidas. **Medição de 2026-08-23**, contando as ramificações de `IsManagedCreateSource` e `IsManagedUpdateSource` e incluindo o formato vigente: **16** no `Create` e **11** no `Update` — ou seja, 15 e 10 formas históricas preservadas além da atual. O número é retrato daquela data, não compromisso de atualização: ele cresce por construção a cada mudança de emissor, e a Sprint 9 o empurra em três frentes ao mesmo tempo (`B102`, subníveis, `B100`). Cada mudança obriga a preservar mais uma versão literal do código gerado. O item propõe carimbar na metadata a **versão do contrato gerado**, de modo que o reconhecimento passe a perguntar por qual versão do emissor a API foi produzida, em vez de comparar texto contra N formas conhecidas. Fica fora da Sprint 9: mexeria no mesmo ponto que a linha de base da Fase 0 protege.

**B104 — organização de `Src`.** O layout declarado na seção 5.7 de `Docs/Foundation/05-ARQUITETURA_FUNCIONAL_MVP.md` reserva `Src/Core/` para orquestração, `Src/Infrastructure/` para adaptadores do SDK e `Src/UI/` para o wizard. As três permanecem vazias, com `.gitkeep`, por decisão consciente registrada em `B011`, enquanto o código real ficou em `Src/Extension/` — o wizard em `PrototypeWizardDialog.cs`, a orquestração em `Package.cs` e os adaptadores, escritores e comparadores em `Src/Extension/Diagnostics/`, que concentra a maior parte do código do projeto e abriga geração sob um nome que anuncia diagnóstico. O item decide entre mover o código para o layout declarado ou revisar o layout para refletir a organização real. Executa **após** a Sprint 9: mover arquivos durante a frente invalidaria a linha de base de não regressão da Fase 0.

**B101 — experimento de membro nullable.** A `Emenda técnica — 2026-08-03` assumiu como limitação que campo obrigatório cujo valor legítimo seja igual ao default do tipo é recusado com `400`. Os quatro caminhos descartados naquele fechamento atacavam o mesmo ponto: recuperar a presença **depois** que o SDT já foi materializado. O experimento ataca ângulo distinto — o tipo do membro —, verificando se o deserializador de entrada preenche `null` (e não `0`) em membro nullable ausente, o que tornaria a distinção testável nativamente com `IsNull()`, sem comando `csharp` e sem acesso ao corpo bruto. Escopo: uma transação, um SDT com membro numérico nullable, dois `POST` (um com `0` explícito, outro sem o membro), resultado registrado. Fica **fora** da Sprint 9: mexeria no contrato de request de todas as transações e colidiria com a linha de base da Fase 0. **Ponto público a revisar caso o experimento derrube a limitação:** a lista *Limitações honestas* dos três READMEs, que hoje declara a validação de obrigatoriedade por preenchimento "com a limitação conhecida de valores iguais ao default do tipo".

### Nota operacional — revisão da Sprint 7 / Fase 7, registrada em 2026-08-07 (fechada em 2026-08-09)

Após a Sprint 6, o pacote histórico “conflitos e reexecução” da Fase 7 ficou defasado: colisão, overwrite, `_v2` e integridade de metadata já foram entregues. A linha de corte obrigatória do marco **wizard funcional do MVP** foi concluída:

1. `B087` (posse sem travar `Description`) — concluído
2. `B086` (`Remover API gerada`) — concluído (U15 2026-08-08)
3. `B085` (`Sincronizar com a Transaction`) — concluído (U15 2026-08-08; preservação do SecurityLevel do Delete no Apply do Sync, U15 2026-08-31)
4. `B081` (relatório final pós-aplicação) — concluído (U15 2026-08-08/09; criação reportada como `Created=12`, incluindo o Folder)
5. residual de apresentação de `B083` — concluído (U15 2026-08-08)
6. alinhamento de Folder reutilizado à decisão do MVP (reutilizar `NomeOpenApi` preexistente no módulo correto com aviso) — concluído (U15 2026-08-09; caminho feliz e bloqueios para contêiner incorreto, duplicidade e sentinela alheia)
7. comprovação integrada dos dez gates — concluído (2026-08-09; `Docs/Implementation/2026-08-09-COMPROVACAO-DEZ-GATES-SPRINT7.md`); marco **wizard funcional do MVP concluído**; U14 residual na data do fechamento, confirmado depois (2026-08-12) por usuário externo

`B088` e `B089` ficaram **fora** do gate obrigatório da Sprint 7 e foram tratados **uma frente de cada vez** antes da Alpha. Em 2026-08-10, `B088` e `B089` foram concluídos e o pacote documental da Alpha `0.1.0-alpha.1` foi preparado. Em 2026-08-11 a documentação pública foi alinhada ao `B094` e a Alpha foi publicada; em 2026-08-12 o gate da Sprint 8 fechou com usuário externo (U14; issue #1). A Fase 2 do suporte `Gx18u13` foi concluída. Em 2026-08-16 fecharam a localização residual e a relitura estável do fingerprint B060; na data deste registro, a Sprint 9 era a próxima ação operacional no checkpoint. A pauta vigente é sempre a do checkpoint, não a desta frase.

### Nota operacional — B087, registrada em 2026-08-03 (atualizada em 2026-08-05)

A `Description` do API Object acumula dois papéis: é copiada pelo gerador para `info.description` do contrato OpenAPI, portanto documentação pública, e é a sentinela de posse comparada por igualdade exata antes de qualquer reescrita.

Enquanto o texto era `Genexus Open API Builder B054 API Object - Transaction=... - Procedures=B050-B053`, a acumulação se protegia pela própria feiura: ninguém tentaria melhorar aquela string. Ao retirar o jargão interno do contrato público, a frente registrada em `Docs/Implementation/2026-08-03-CONTRATO-OPENAPI-GAPS.md` trocou o texto por uma frase de documentação legível — e, com isso, aumentou a chance de um usuário querer traduzi-la, encurtá-la ou personalizá-la. Qualquer edição faz a API deixar de ser reconhecida como própria e bloqueia a regeração.

B087 separa os dois papéis: a posse passa a ser verificada apenas pela metadata de integridade B067, e a `Description` fica livre para edição humana. O item é anterior à Alpha, porque a Alpha expõe a ferramenta a usuários que não conhecem essa armadilha.

**Pontos do código afetados pela sentinela de Description:**
- `ApiPlanApiObjectWriter.CreateOwnedDescription(apiPlan)`
- `ApiPlanGenerationStateReader.IsOwnedApiObject` e `IsCurrentB055ApiObject`
- `ApiPlanBusinessComponentWriter.IsCurrentB055ApiObject` e `IsB054ApiObject`
- `ApiPlanListProcedureWriter.IsCurrentB070ApiObject`
- `ApiPlanMetadataFileWriter.cs` (`descriptionSentinel`)

**Especificação do comportamento em B087 (Sprint 7):**
- A verificação de posse do API Object consultará obrigatoriamente o File de metadata B060/B067 (`ownership.apiName` e `PlannedContractHash`);
- Para preservar o reencontro conservador de APIs já geradas anteriormente sem metadata ou durante transição, o leitor aceitará fallback para a `Description` legível quando o File de metadata ainda não existir;
- Uma vez associado à metadata, alterações manuais na `Description` do API Object na IDE GeneXus não causarão perda de posse nem bloquearão regerações.

### Nota operacional — B088, registrada em 2026-08-04 (atualizada em 2026-08-10)

O gerador nativo de documentação REST OpenAPI do GeneXus (`Swagger.Yaml.stg`) gera um bloco estático declarando apenas códigos de resposta 200 e 404 por operação, sem refletir respostas como 201, 400 ou 422 devolvidas pelo pipeline REST em runtime. Adicionalmente, o gerador nativo não emite a lista `required:` nos schemas de request/response mesmo quando a propriedade `Required` está gravada e persistida nos itens de SDT/API Object.

B088 investigou extensibilidade do gerador de documentação REST e a inclusão de notas de compatibilidade para geradores de clientes a partir do YAML produzido.

**Critérios de aceite para conclusão de B088 (pré-Alpha separado; não gate da Sprint 7):**
1. *Investigação de Extensibilidade*: mapear e provar se o mecanismo de extensibilidade da IDE/SDK permite substituir ou interceptar o template `Swagger.Yaml.stg` sem modificar a instalação central do GeneXus;
2. *Ressalva e Compatibilidade*: caso a alteração do template nativo exija modificar `C:\Program Files (x86)\GeneXus` (o que é proibido), registrar formalmente a limitação intransponível em `Docs/Foundation/12-REGRAS_CRIACAO_API_OBJECTS.md` e `Docs/Foundation/27-CONTRATO_HTTP_ERROS_E_SDTS_COMPARTILHADOS.md`, definindo as orientações de consumo para o `openapi-generator-cli`;
3. *Definição de Concluído*: o item estará pronto com o relatório técnico de viabilidade e as ressalvas de compatibilidade incorporadas à documentação.

**Fechamento 2026-08-10:** os três critérios foram atendidos. Override inviável sem alterar a instalação; relatório em `Docs/Implementation/2026-08-10-B088-LIMITACOES-YAML-NATIVO.md`; ressalvas e orientação de consumo nos documentos 12 e 27. Sem mudança de código da extensão.

### Nota operacional — B089, registrada em 2026-08-04 (atualizada em 2026-08-10)

Quando um API Object opera sob `SecurityLevel = Authorization`, o GeneXus gera permissões granulares por serviço REST (ex: `apinotafiscal_Services_Get`, `apinotafiscal_Services_Create`, etc.). O teste granular exige role não-administradora com Get permitido e Create não atribuído.

B089 foi registrado como item de backlog pré-Alpha para evidenciar HTTP **403 Forbidden** quando a role autenticada não tem a permissão do serviço. O enunciado original privilegiava Programmatic GAM API; o fechamento usou as telas nativas do GAM Backoffice, suficientes para o aceite.

**Critérios de aceite e requisitos de ambiente para B089 (pré-Alpha separado; não gate da Sprint 7):**
1. *Ambiente*: dispor de ambiente de teste com GAM (`SecurityLevel = Authorization`) e configurar role `Role_GOAB_Test_Denied` com Get permitido e Create não atribuído (Backoffice ou Programmatic GAM API);
2. *Evidência HTTP 403*: executar requisições HTTP autenticadas com usuário vinculado a essa role restrita e comprovar retorno **403 Forbidden** no `POST` (Create) e **200 OK** no `GET`;
3. *Definição de Concluído*: o item estará pronto quando a resposta 403 estiver capturada e documentada em `Docs/Implementation/B093-SECURITY-LEVEL-APIPLAN-OBJETO.md`.

**Fechamento 2026-08-10:** os três critérios foram atendidos via GAM Backoffice (role `Role_GOAB_Test_Denied`, usuário `goab_role_denied`) nos environments .NET Framework/SQL Server e .NET/PostgreSQL: GET **200**, POST Create **403** (`code` 139); evidência em `Docs/Implementation/B093-SECURITY-LEVEL-APIPLAN-OBJETO.md` §4.A.3.D. Sem mudança de código da extensão. Programmatic GAM API não foi obrigatória.

### Nota operacional — B094, registrada em 2026-08-10 (atualizada em 2026-08-11)

B094 investigou, no GeneXus 18 U15, qual artefato distribuir e se um usuário externo consegue instalar a extensão Alpha sem clonar o repositório e sem os `.bat` elevados do mantenedor. Evidência em `Docs/Implementation/B094-INSTALACAO-APENAS-COM-A-DLL-SEM-CLONAR.md`. Sem mudança de código da extensão. A atualização da documentação pública (`README`, `INSTALL`, `Releases`, `CHANGELOG`), declarada fora do escopo do B094, foi concluída em 2026-08-11.

**Fechamento e correção:** em 2026-08-10 o relatório inicial errou o argumento decisivo por captura incompleta do `/install`. Em 2026-08-11, redo Add > Local + `/install` ativou marcada + menus (com UAC); captura em cmd já elevado registrou literalmente `Package 'GenexusOpenApiBuilder.Extension.dll' added`. Caminho sem elevação alguma continua não comprovado; observações de extensão desmarcada após Add > Local e marcação só na UI que não persiste permanecem válidas.

---

## FASE 8 — Segurança

| ID | Item | Prioridade |
|---|---|---|
| B090 | Classificar sensíveis por configuração explícita | Alta |
| B091 | Classificar auditoria separadamente | Alta |
| B092 | Configurar Security Level e GAM/None quando aplicável | Alta |
| B093 | Aplicar Security Level explicitamente em todos os serviços | Alta |

---

# 7. Critérios de Aceite por Itens-Chave

| ID | Aceite |
|---|---|
| B010 | SDK identificado por versão e origem; dependências localizáveis sem caminho absoluto da máquina; `Src/GenexusOpenApiBuilder.sln` e `Src/Extension/GenexusOpenApiBuilder.Extension.csproj` criados; comando e evidência registrados em `Docs/Implementation/B010-SDK-E-BUILD-MINIMO.md` |
| B011 | Estrutura interna confirmada conforme o layout do documento 05, seção 5.7 |
| B012 | Convenções congeladas confirmadas e aplicadas à estrutura inicial |
| B004 | Existe evidência prática de criação, alteração, releitura e exclusão de API Object oficial |
| B005 | Existe evidência prática de criação, alteração, releitura e exclusão de Procedure, SDT, Folder e File |
| B006 | Metadata em File sobrevive ao fechamento e reabertura da KB |
| B060 | Cliente grava metadata de geração persistente |
| B040 | Cliente gera `sdtCliente_API_CreateRequest` |
| B041 | Cliente gera `sdtCliente_API_UpdateRequest` |
| B042 | Cliente gera `sdtCliente_API_Response` |
| B070 | Existe `List` funcional |
| B071 | Existe `Get` funcional para chave simples e composta |
| B072 | Existe `Create` funcional |
| B073 | Existe `Update` funcional com HTTP 200 e Response completo |
| B075 | Sem endpoint `Delete` enquanto o serviço estiver desmarcado; marcado, vale o contrato `B100` |
| B076 | Filtros de `List` distinguem ausência de valores válidos `false`, `0` e string vazia; `Create` e `Update` respondem 400 quando campo obrigatório chega ausente ou com o valor default do tipo, conforme a nota de revisão da Fase 6 |
| B077 | ListResponse retorna `items`, `pagination` e `appliedFilters` |
| B078 | OperationIds seguem `apiCliente.List`, `apiCliente.Get`, `apiCliente.Create` e `apiCliente.Update` |
| B079 | Códigos HTTP e corpos respeitam o contrato; `Location` é emitido em `Create` quando o runtime permitir controle seguro |
| B080 | Menu/contexto acessível dentro IDE |
| B081 | Relatório lista criados/atualizados |

## 7.1 Rastreabilidade dos Gates Técnicos Transversais

| Gate | Evidência principal no backlog |
|---|---|
| 1. Carregamento no GeneXus 18 U14 ou posterior (U15 como validação inicial) | B000 |
| 2. Ciclo de vida dos objetos nativos pelo SDK | B003–B005 |
| 3. Delegação, propriedades e segurança do API Object | B004, B054, B056, B065, B074, B092 e B093 |
| 4. Contrato refletido no YAML gerado | B047, B054 e B070–B079 |
| 5. Create/Update via BC com chaves simples e compostas | B025, B052, B053, B055 e B071–B073 |
| 6. Filtro ausente distinto de vazio, `false` e zero; obrigatório não preenchido recusado com 400 | B037, B070 e B076 |
| 7. Códigos HTTP, corpos e `Location` | B046, B052, B053, B072, B073 e B079 |
| 8. List com filtros, períodos, paginação, totais e ordem determinística | B031, B043, B044, B050, B070 e B077 |
| 9. Metadata persistente e reconhecimento seguro | B006, B060, B063, B065–B067, B085–B087 |
| 10. Colisão, regeneração e remoção conservadoras | B063, B064 e B083–B086 |

Esses gates foram comprovados progressivamente nas Sprints 1–7 e estão aprovados no pacote integrado de 2026-08-09 (`Docs/Implementation/2026-08-09-COMPROVACAO-DEZ-GATES-SPRINT7.md`), com o marco **wizard funcional do MVP concluído**. U14 nesta máquina do mantenedor permanece sem bateria completa; em 2026-08-12 usuário externo confirmou carregamento + geração em U14 (issue #1). Em 2026-08-10, `B088` e `B089` fecharam as frentes pré-Alpha e o pacote documental `0.1.0-alpha.1` foi preparado; em 2026-08-11 a documentação pública foi alinhada ao `B094` e a Alpha foi publicada; em 2026-08-12 o gate da Sprint 8 fechou. A Fase 2 do suporte `Gx18u13` foi concluída; a localização residual e o fingerprint B060 fecharam em 2026-08-16, e a próxima ação operacional estava, na data deste registro, no checkpoint (Sprint 9) — que segue sendo a fonte da pauta vigente.

[BG-F06]

---

# 8. MVP Real (linha de corte)

Os itens e intervalos abaixo formam a linha de corte exaustiva do MVP. Um item omitido desta lista não é necessário para declarar o MVP concluído; qualquer mudança nessa interpretação exige atualizar esta seção e a matriz de gates em conjunto.

- Fase 0: B010–B012
- Fase -1: B000–B006
- Fase 1: B020–B025
- Fase 2: B030–B037
- Fase 3: B040–B047
- Fase 4: B050–B056
- Fase 5: B060–B067
- Fase 6: B070–B079
- Fase 7: B080, B081 e B083–B087 (B088 e B089 saem do gate obrigatório da Sprint 7 e ficam pré-Alpha separados; ver nota de 2026-08-07)
- Fase 8: B090–B093

`B082` Fases A+B estão em código desde 2026-08-31, integrando o corte `0.1.0-alpha.7`. Desde 2026-09-02 o residual foi medido no plano `Docs/Implementation/2026-09-02-B082-PLANO-HARDENING-E-DESEMPENHO.md`; a Etapa 1A foi **aceita** em 2026-09-03; Etapas 2 e 3 fecharam na retomada de 2026-09-16; a Etapa 1B foi **aceita** em 2026-09-17 com ressalva de relógio — **residual fechado** (`Docs/Implementation/2026-09-17-B082-ETAPA-1B-ACEITE.md`). A F1 da sprint `S-B111` foi autorizada, implementada e recebeu validação manual para encerramento com a exceção explícita do `B121` em 2026-09-10/11 (`Docs/Implementation/2026-09-10-S-B111-F1-RECONCILIACAO-EVIDENCIA.md`). A `Empresa` em 2026-08-29 motivou o sinal de vida; Apply ~4,2 min em 2026-08-31; Preview do Sync (`5089` ms) e do Remover (`2525` ms, Não) em 2026-09-01.

**Remissão de 2026-09-27 — B110 e custo de leitura.** Depois do aceite B082, o Apply da B110 passou a reler o contrato existente antes do diário, além da leitura feita por `ApiPlanBuilder.Build`, para revalidar a intenção contra a KB atual. Não há sintoma de lentidão relatado nem medição do custo adicional dessa releitura; isso não reabre o B082. Se houver investigação de desempenho em KB grande, cronometrar a leitura inteira antes de propor reuso ou otimização: `ApiPlanScanProbe` cobre a leitura de SDTs nesse reader, mas `API.GetAll` e `WikiFileKBObject.GetAll` são chamados diretamente e não aparecem nessa telemetria. O plano B082 já registra custos unitários históricos dessas varreduras e ressalva que sua instrumentação é seletiva.

`B088` e `B089` foram concluídos em 2026-08-10 e não bloqueiam o marco **wizard funcional do MVP** da Sprint 7 revisada.

[BG-F06]

---

# 9. Ordem Operacional por Dependência

1. Fase 0 completa (`B010`–`B012`)
2. Pacote inicial da Fase -1 completo (`B000`–`B006`)
3. Fases 1 e 2 (`B020`–`B037`) no protótipo navegável e não persistente
4. Planejamento de segurança (`B090`–`B092`) dentro do `ApiPlan`
5. Fase 3 até `B046`, criando os SDTs antes de seus consumidores
6. Fases 4 e 5 (`B050`–`B067`), criando Procedures, API Object e metadata
7. `B047`, Fase 6 (`B070`–`B079`) e aplicação da segurança em `B093`
8. Fase 7 revisada concluída (`B087`, `B086`, `B085`, `B081`, residual `B083`, Folder reutilizado e comprovação integrada dos dez gates; marco wizard funcional do MVP); `B088`/`B089` concluídos em 2026-08-10; pacote Alpha `0.1.0-alpha.1` preparado; documentação pública alinhada ao `B094` e Alpha publicada em 2026-08-11; gate Sprint 8 fechado em 2026-08-12 (usuário externo U14; issue #1); Fase 2 do suporte `Gx18u13` concluída; localização residual e fingerprint B060 encerrados em 2026-08-16; próxima ação operacional no checkpoint (Sprint 9, na data deste registro)

`B047` é validado somente depois do API Object e dos serviços porque depende do YAML gerado pelo GeneXus; esse deslocamento de evidência não antecipa consumidores antes dos SDTs.

[BG-F06]

---

# 10. Fora do MVP

- IA generativa
- GraphQL
- OpenAPI avançado
- OAuth avançado
- analytics
- marketplace
- suporte Java
- múltiplos templates
- endpoint REST `Delete`
- reuso arbitrário de SDTs externos
- versionamento automático por `_v2`

[DP-F04]

---

# 11. Dependências Técnicas

| Item | Depende de |
|---|---|
| Fase 0 | Consolidação documental concluída |
| Fase -1 | Fase 0 concluída |
| Fases 1–8 | Pacote inicial do spike (`B000`–`B006`) aprovado |
| Wizard | Seleção Transaction |
| Criar SDT | Wizard |
| Procedures/API Object | Criar SDT |
| Organização/metadata | Procedures/API Object |
| Serviços REST | Organização/metadata |
| Operação IDE | Serviços iniciais |
| Segurança | Serviços iniciais |

[AF-F05]

---

# 12. Definição de Pronto

Todo item concluído deve:

- funcionar no fluxo real
- ser testável manualmente
- não quebrar fase anterior
- possuir commit rastreável
- atender critério explícito quando existir

[BG-F06]

---

# 13. Critérios de Parada

Parar e revisar se ocorrer:

- impossibilidade oficial de API Object
- corrupção de KB
- falhas imprevisíveis recorrentes
- dependência externa anti-tese
- arquitetura excessivamente complexa

[HP-F06]

---

# 14. Riscos Iniciais

| Risco | Mitigação |
|---|---|
| SDK limitado | spike técnico cedo |
| geração quebrar KB | ambiente teste |
| escopo inflar | seguir linha MVP |
| UX ruim | testar cedo |
| naming ruim | congelar no momento certo |

[HP-F06]

---

# 15. Uso Correto por Agentes de IA

## Pode assumir

- backlog segue ordem do F05
- a Fase 0 precede o pacote inicial do spike; os dez gates técnicos são comprovados progressivamente até o fim da Sprint 7
- itens Alta entram primeiro
- segurança mínima já está no MVP

## Deve tratar com cautela

- backlog muda após descoberta real do SDK
- itens podem virar subtarefas
- ordem pode ajustar por bloqueio técnico

---

# 16. Grau de Confiança

| Área | Grau | Evidência |
|---|---|---|
| Ordem geral execução | Alto | [F04][F05] |
| MVP definido corretamente | Alto | [F04] |
| Dependências técnicas | Alto | [AF-F05] |
| Estimativa futura esforço | Baixo | [HP-F06] |

---

# 17. Conclusão Objetiva

O backlog v1.1 prioriza:

Spike técnico → Transaction → Wizard → SDTs próprios → Procedures/API Object → metadata → List/Get → Create/Update → IDE → Segurança.

Tudo além disso fica para versões futuras.
