# B119 — Limpeza de variáveis locais sem uso

**Estado:** planejado; manutenção futura.

**Correlato de backlog:** [`B119`](../Foundation/06-BACKLOG_v0.1.md).

**Escopo:** limpeza pontual de código local, sem mudança de comportamento esperado.

## Objetivo

Auditar e remover variáveis locais declaradas sem uso efetivo, começando por
`b111ManagedApply` no fluxo de Sync em `Src/Extension/Package.cs`.

O item fica fora da frente atual da sprint `S-B111` e deve ser puxado
separadamente, como manutenção de clareza do código.

## Evidência inicial

- O fluxo de Sync declara `b111ManagedApply` junto da preparação do `ApiPlan`.
- No estado atual, essa declaração do Sync não possui consumidor posterior no
  fluxo.
- A declaração homônima do fluxo de Wizard é usada no teste que decide se há
  escrita a executar e não faz parte deste item.
- O teste `Tests/ApplicationFinalReport/Test-ApiPlanApplicationFinalReport.ps1`
  verifica textualmente que o mesmo predicado aparece nos dois fluxos; uma
  limpeza futura deverá atualizar esse contrato de teste somente se a decisão
  técnica for remover a duplicação.
- O build Release e os checkers atuais passam; portanto, a evidência inicial
  caracteriza manutenção de clareza, não uma falha funcional observada.

## Limites

- não alterar a lógica do Wizard ou do Sync além de remover variáveis
  comprovadamente sem uso;
- não remover métodos, parâmetros, campos ou variáveis apenas por busca textual;
- não confundir símbolos públicos ou usados por reflexão, geração, testes ou
  contratos com variáveis locais sem uso;
- não transformar este item em refatoração ampla.

## Plano futuro

1. Revalidar o uso real da variável e possíveis referências indiretas.
2. Remover somente a declaração que permanecer sem consumidor.
3. Executar testes, restore/build Release e os checkers aplicáveis.
4. Revisar o diff e registrar a evidência do comportamento preservado.

## Critério de aceite

- `b111ManagedApply` do Sync é removida somente se a revalidação confirmar que
  não há uso efetivo;
- a lógica e o contrato do Wizard permanecem inalterados;
- testes, checkers e build passam;
- não sobra referência órfã ao símbolo no trecho alterado;
- o item só é fechado com commit específico e evidência da validação.

## Ampliação — 2026-11-02: ramo inalcançável da trava do BC

O item passa a agregar também um ramo de código sem uso efetivo, achado em revisão externa da
documentação do `B108`. Os limites acima continuam valendo, em especial o de não remover por
busca textual.

**Achado.** Em `PrototypeWizardDialog`, o ramo que testa
`_appliedStages.BusinessComponent == ApiPlanAppliedStage.Divergent` trava a caixa `Completar
REST via Business Component` com o texto «Travado: REST divergente da geração; nada será
rebaixado». Desde a decisão (a) do `B108` (2026-11-01, `c168c66`), o leitor de estágios em
`ApiPlanRetractionWriter` converte o estado misto do BC em `Applied`. Nenhum outro caminho
entrega `Divergent` para o BC, e só o List continua podendo ficar divergente. O comentário do
ramo («decisão 4: Source REST não reconhecido fica como está») descreve a regra anterior ao
ajuste da decisão 4, e por isso já levou um revisor a tomar a trava como vigente.

**O que a revisão precisa confirmar antes de apagar:**

1. que nenhum produtor de `ApiPlanAppliedStages` entrega `Divergent` para o BC, inclusive o
   caminho do contrato reconstruído (`B110`) e o estado inicial da abertura;
2. que a decisão (a) continua vigente, ou seja, que o misto do BC não voltou a travar.

**Se confirmado, a remoção vai num commit só e cobre:**

- o ramo e o comentário em `PrototypeWizardDialog`;
- as duas traduções da frase em `ExtensionLocalization` (espanhol e inglês);
- a frase na lista `$b108Phrases` de `Tests/WizardRetraction/Test-ApiPlanWizardRetraction.ps1`,
  que hoje exige a frase no Wizard e as duas traduções.

Como muda a DLL, a remoção pede uma prova de fumaça na IDE: o Wizard aplicado numa Transaction
com BC aplicado, sem mudar nada, deve abrir com a caixa do BC marcada e desmarcável.

Os documentos do `B108` já descrevem a trava só no List (documento 07, seção 8; plano do
`B108`, seção 2.2) e não mudam com a remoção.
