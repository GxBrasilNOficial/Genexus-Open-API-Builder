using System;
using System.Collections.Generic;
using System.Globalization;
using Artech.Architecture.Common.Objects;
using Artech.Architecture.UI.Framework.Services;
using Artech.Genexus.Common.Objects;
using GenexusOpenApiBuilder.Extension.Domain;

namespace GenexusOpenApiBuilder.Extension;

internal sealed class ExtensionTexts
{
    public ExtensionTexts(ExtensionLanguage language)
    {
        Language = language;
    }

    public ExtensionLanguage Language { get; }

    public string ConfigureWizardPreferences => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Configurar Preferências do Wizard",
        ExtensionLanguage.Spanish => "Configurar preferencias del Wizard",
        _ => "Configure Wizard Preferences",
    };

    public string Wizard => "Wizard";

    public string SynchronizeWithTransaction => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Sincronizar com a Transaction",
        ExtensionLanguage.Spanish => "Sincronizar con la Transaction",
        _ => "Synchronize with the Transaction",
    };

    public string RemoveGeneratedApi => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Remover API gerada",
        ExtensionLanguage.Spanish => "Eliminar API generada",
        _ => "Remove generated API",
    };

    /// <summary>
    /// B111/F3 P6 — comando de recuperação explícita, nas duas superfícies de menu.
    /// </summary>
    public string RecoverInterruptedOperation => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Recuperar operação interrompida",
        ExtensionLanguage.Spanish => "Recuperar operación interrumpida",
        _ => "Recover interrupted operation",
    };

    public string RecoveryDialogTitle => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder - Recuperar operação interrompida",
        ExtensionLanguage.Spanish => "Genexus Open API Builder - Recuperar operación interrumpida",
        _ => "Genexus Open API Builder - Recover interrupted operation",
    };

    /// <summary>Não há diário na KB: nenhuma operação desta ferramenta ficou pendente aqui.</summary>
    public string RecoveryNoJournal => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Esta Knowledge Base não tem diário de operação: nenhuma operação desta ferramenta ficou pendente aqui.",
        ExtensionLanguage.Spanish => "Esta Knowledge Base no tiene diario de operación: ninguna operación de esta herramienta quedó pendiente aquí.",
        _ => "This Knowledge Base has no operation journal: no operation from this tool was left pending here.",
    };

    public string RecoveryNothingToDo => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A última operação registrada está encerrada. Não há nada a recuperar.",
        ExtensionLanguage.Spanish => "La última operación registrada está cerrada. No hay nada que recuperar.",
        _ => "The last recorded operation is closed. There is nothing to recover.",
    };

    /// <summary>
    /// O bloqueio é resultado, não erro: dizer o que impede e o que a pessoa pode fazer é o
    /// serviço que a recuperação presta quando não pode agir sozinha.
    /// </summary>
    public string RecoveryBlockedIntro => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A operação registrada não pode ser continuada automaticamente. O diagnóstico está na janela Output.",
        ExtensionLanguage.Spanish => "La operación registrada no puede continuarse automáticamente. El diagnóstico está en la ventana Output.",
        _ => "The recorded operation cannot be continued automatically. The diagnosis is in the Output window.",
    };

    public string RecoveryConfirmAbandon => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A operação registrada foi preparada e nunca gravou nada na Knowledge Base. Abandoná-la explicitamente libera a KB para a próxima operação e preserva o registro dessa decisão. Nenhum objeto será alterado. Abandonar agora?",
        ExtensionLanguage.Spanish => "La operación registrada fue preparada y nunca grabó nada en la Knowledge Base. Abandonarla explícitamente libera la KB para la próxima operación y preserva el registro de esa decisión. Ningún objeto será modificado. ¿Abandonar ahora?",
        _ => "The recorded operation was prepared and never wrote anything to the Knowledge Base. Abandoning it explicitly frees the KB for the next operation and preserves the record of that decision. No object will be changed. Abandon now?",
    };

    public string RecoveryConfirmReconcile => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Todos os objetos previstos pela remoção já estão ausentes da Knowledge Base: a remoção chegou ao fim e só o registro ficou aberto. Fechar o registro como concluído não altera nenhum objeto. Fechar agora?",
        ExtensionLanguage.Spanish => "Todos los objetos previstos por la eliminación ya están ausentes de la Knowledge Base: la eliminación llegó al final y solo el registro quedó abierto. Cerrar el registro como concluido no modifica ningún objeto. ¿Cerrar ahora?",
        _ => "Every object planned for removal is already absent from the Knowledge Base: the removal finished and only the record stayed open. Closing the record as completed changes no object. Close now?",
    };

    public string RecoveryConfirmContinueRemoval => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A remoção registrada parou com objetos ainda na Knowledge Base. Retomar usa o mesmo inventário e o mesmo registro, e exclui apenas o que foi previsto. Retomar agora?",
        ExtensionLanguage.Spanish => "La eliminación registrada se detuvo con objetos aún en la Knowledge Base. Retomar usa el mismo inventario y el mismo registro, y elimina solo lo previsto. ¿Retomar ahora?",
        _ => "The recorded removal stopped with objects still in the Knowledge Base. Resuming uses the same inventory and the same record, and deletes only what was planned. Resume now?",
    };

    /// <summary>
    /// Encerrar o registro é a decisão mais delicada da recuperação: ela libera a KB sem
    /// concluir nada. O texto diz isso na cara, e o diagnóstico com o inventário já foi
    /// publicado na Output antes da pergunta.
    /// </summary>
    public string RecoveryConfirmDiscard => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A operação registrada gravou objetos na Knowledge Base e parou no meio, e a ferramenta não consegue retomá-la de onde parou. Encerrar este registro libera a KB para as próximas operações e NÃO APAGA NADA: o que ficou pela metade continua exatamente como está, e o inventário permanece gravado no diário. Depois disso, abra o Wizard para avaliar o estado atual: ele indicará a saída conforme a metadata e o API Object encontrados. Encerrar o registro não recupera o contrato original. Encerrar o registro agora?",
        ExtensionLanguage.Spanish => "La operación registrada grabó objetos en la Knowledge Base y se detuvo a la mitad, y la herramienta no puede retomarla desde donde quedó. Cerrar este registro libera la KB para las próximas operaciones y NO BORRA NADA: lo que quedó a medias sigue exactamente como está, y el inventario permanece grabado en el diario. Después, abra el Wizard para evaluar el estado actual: indicará la salida según los metadatos y el API Object encontrados. Cerrar el registro no recupera el contrato original. ¿Cerrar el registro ahora?",
        _ => "The recorded operation wrote objects to the Knowledge Base and stopped halfway, and the tool cannot resume it from where it stopped. Closing this record frees the KB for the next operations and DELETES NOTHING: whatever was left halfway stays exactly as it is, and the inventory remains recorded in the journal. Then open the Wizard to assess the current state: it will indicate the way forward according to the metadata and API Object found. Closing the record does not recover the original contract. Close the record now?",
    };

    /// <summary>
    /// A mesma decisão, para um envelope sem recibo nenhum: aqui não há «o que ficou pela
    /// metade», e prometer o contrário seria mentir sobre o estado da KB.
    /// </summary>
    public string RecoveryConfirmDiscardNothingWritten => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "A operação registrada foi interrompida antes de gravar qualquer objeto: o diário não tem nenhum recibo, e a Knowledge Base está como estava antes dela. Encerrar este registro libera a KB para as próximas operações e NÃO APAGA NADA. Encerrar o registro agora?",
        ExtensionLanguage.Spanish => "La operación registrada fue interrumpida antes de grabar cualquier objeto: el diario no tiene ningún recibo, y la Knowledge Base está como estaba antes de ella. Cerrar este registro libera la KB para las próximas operaciones y NO BORRA NADA. ¿Cerrar el registro ahora?",
        _ => "The recorded operation was interrupted before writing any object: the journal has no receipts, and the Knowledge Base is as it was before it. Closing this record frees the KB for the next operations and DELETES NOTHING. Close the record now?",
    };

    public string RecoveryDeclined => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Recuperação recusada. Nada foi alterado.",
        ExtensionLanguage.Spanish => "Recuperación rechazada. No se modificó nada.",
        _ => "Recovery declined. Nothing was changed.",
    };

    /// <summary>
    /// Oferta proativa: quando o diário bloqueia Apply, Sync ou Remover, a saída fica à mão em
    /// vez de exigir que alguém apague o File do diário.
    /// </summary>
    public string RecoveryOfferAfterBlock => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Há uma operação interrompida registrada nesta Knowledge Base, e ela impede a operação atual. Abrir a recuperação agora?",
        ExtensionLanguage.Spanish => "Hay una operación interrumpida registrada en esta Knowledge Base, y ella impide la operación actual. ¿Abrir la recuperación ahora?",
        _ => "There is an interrupted operation recorded in this Knowledge Base, and it blocks the current operation. Open recovery now?",
    };

    public string PreferencesDialogTitle => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder - Preferências do Wizard",
        ExtensionLanguage.Spanish => "Genexus Open API Builder - Preferencias del Wizard",
        _ => "Genexus Open API Builder - Wizard Preferences",
    };

    public string SynchronizeDialogTitle => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder - Sincronizar com a Transaction",
        ExtensionLanguage.Spanish => "Genexus Open API Builder - Sincronizar con la Transaction",
        _ => "Genexus Open API Builder - Synchronize with the Transaction",
    };

    public string ApplySynchronization => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Aplicar sincronização",
        ExtensionLanguage.Spanish => "Aplicar sincronización",
        _ => "Apply synchronization",
    };

    public string WizardTitle => "Genexus Open API Builder - Wizard";

    public string WizardContractTitle => "Genexus Open API Builder - Wizard B031";

    public string WizardReviewTitle => "Genexus Open API Builder - Wizard B032";

    public string FinalReportTitle => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder - Relatório final",
        ExtensionLanguage.Spanish => "Genexus Open API Builder - Informe final",
        _ => "Genexus Open API Builder - Final report",
    };

    public string Close => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Fechar",
        ExtensionLanguage.Spanish => "Cerrar",
        _ => "Close",
    };

    public string Cancel => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Cancelar",
        ExtensionLanguage.Spanish => "Cancelar",
        _ => "Cancel",
    };

    public string Next => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Próximo",
        ExtensionLanguage.Spanish => "Siguiente",
        _ => "Next",
    };

    public string Back => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Voltar",
        ExtensionLanguage.Spanish => "Atrás",
        _ => "Back",
    };

    public string Save => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Salvar",
        ExtensionLanguage.Spanish => "Guardar",
        _ => "Save",
    };

    public string CompleteAndApply => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Concluir e aplicar",
        ExtensionLanguage.Spanish => "Finalizar y aplicar",
        _ => "Complete and apply",
    };

    public string CompleteTest => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Concluir teste",
        ExtensionLanguage.Spanish => "Finalizar prueba",
        _ => "Complete test",
    };

    public string OpenMainObject => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Fechar e abrir objeto principal",
        ExtensionLanguage.Spanish => "Cerrar y abrir el objeto principal",
        _ => "Close and open main object",
    };

    public string Yes => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Sim",
        ExtensionLanguage.Spanish => "Sí",
        _ => "Yes",
    };

    public string No => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Não",
        ExtensionLanguage.Spanish => "No",
        _ => "No",
    };

    public string RemovalConfirmationIntro => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Remover API gerada apaga somente objetos próprios identificados pela metadata.",
        ExtensionLanguage.Spanish => "Eliminar API generada borra únicamente objetos propios identificados por los metadatos.",
        _ => "Remove generated API deletes only owned objects identified by metadata.",
    };

    public string ConfirmDeletion => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Confirma a exclusão?",
        ExtensionLanguage.Spanish => "¿Confirma la eliminación?",
        _ => "Confirm deletion?",
    };

    public string BusyProgressStarting => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Processando…",
        ExtensionLanguage.Spanish => "Procesando…",
        _ => "Processing…",
    };

    public string BusyProgressAbort => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Abortar",
        ExtensionLanguage.Spanish => "Abortar",
        _ => "Abort",
    };

    public string BusyProgressAbortHint => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Abortar pede parada após o objeto atual. A KB pode ficar inconsistente — melhor que fechar o GeneXus na marra.",
        ExtensionLanguage.Spanish => "Abortar pide detenerse tras el objeto actual. La KB puede quedar inconsistente — mejor que cerrar GeneXus a la fuerza.",
        _ => "Abort stops after the current object. The KB may be left inconsistent — better than force-closing GeneXus.",
    };

    public string BusyProgressAbortRequested => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Abortar solicitado — aguardando o objeto atual terminar…",
        ExtensionLanguage.Spanish => "Abortar solicitado — esperando a que termine el objeto actual…",
        _ => "Abort requested — waiting for the current object to finish…",
    };

    public string BusyProgressTitleApply => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Aplicando",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Aplicando",
        _ => "Genexus Open API Builder — Applying",
    };

    public string BusyProgressTitleRemove => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Removendo",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Eliminando",
        _ => "Genexus Open API Builder — Removing",
    };

    public string BusyProgressTitleSync => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Sincronizando",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Sincronizando",
        _ => "Genexus Open API Builder — Synchronizing",
    };

    public string BusyProgressTitleLoadingWizard => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Carregando Wizard",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Cargando Wizard",
        _ => "Genexus Open API Builder — Loading Wizard",
    };

    public string BusyProgressTitleLoadingRemove => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Preparando remoção",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Preparando eliminación",
        _ => "Genexus Open API Builder — Preparing removal",
    };

    public string BusyProgressTitleLoadingSync => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Genexus Open API Builder — Preparando sincronização",
        ExtensionLanguage.Spanish => "Genexus Open API Builder — Preparando sincronización",
        _ => "Genexus Open API Builder — Preparing synchronization",
    };

    public string BusyProgressLastItemMs => Language switch
    {
        ExtensionLanguage.PortugueseBrazil => "Último item: {0} ms",
        ExtensionLanguage.Spanish => "Último ítem: {0} ms",
        _ => "Last item: {0} ms",
    };

    public string BusyProgressStageLabel(string stage)
    {
        if (string.IsNullOrWhiteSpace(stage))
        {
            return stage;
        }

        const string removingPrefix = "Removendo ";
        if (stage.StartsWith(removingPrefix, StringComparison.Ordinal))
        {
            var kind = BusyProgressStageLabel(stage.Substring(removingPrefix.Length));
            return Language switch
            {
                ExtensionLanguage.PortugueseBrazil => "Removendo " + kind,
                ExtensionLanguage.Spanish => "Eliminando " + kind,
                _ => "Removing " + kind,
            };
        }

        return stage switch
        {
            "Preferências" => Language switch
            {
                ExtensionLanguage.Spanish => "Preferencias",
                ExtensionLanguage.English => "Preferences",
                _ => stage,
            },
            "Contrato" => Language == ExtensionLanguage.English ? "Contract" : stage,
            "Interface" => Language switch
            {
                ExtensionLanguage.Spanish => "Interfaz",
                ExtensionLanguage.English => "Interface",
                _ => stage,
            },
            "Validando" => Language == ExtensionLanguage.English ? "Validating" : stage,
            "Metadata" => Language switch
            {
                ExtensionLanguage.Spanish => "Metadatos",
                ExtensionLanguage.English => "Metadata",
                _ => stage,
            },
            "Diff" => Language switch
            {
                ExtensionLanguage.PortugueseBrazil => "Comparação",
                ExtensionLanguage.Spanish => "Comparación",
                _ => stage,
            },
            _ => stage,
        };
    }

    public string BusyProgressItemLabel(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return itemName;
        }

        if (string.Equals(itemName, "Indexando objetos", StringComparison.Ordinal))
        {
            return Language switch
            {
                ExtensionLanguage.Spanish => "Indexando objetos",
                ExtensionLanguage.English => "Indexing objects",
                _ => itemName,
            };
        }

        if (string.Equals(itemName, "Preparando", StringComparison.Ordinal))
        {
            return Language == ExtensionLanguage.English ? "Preparing" : itemName;
        }

        if (string.Equals(itemName, "Preflight", StringComparison.Ordinal))
        {
            return Language switch
            {
                ExtensionLanguage.PortugueseBrazil => "Pré-verificação",
                ExtensionLanguage.Spanish => "Comprobación previa",
                _ => "Preflight",
            };
        }

        const string preflightPrefix = "Preflight ";
        if (itemName.StartsWith(preflightPrefix, StringComparison.Ordinal))
        {
            var rest = itemName.Substring(preflightPrefix.Length);
            return Language switch
            {
                ExtensionLanguage.PortugueseBrazil => "Pré-verificação " + rest,
                ExtensionLanguage.Spanish => "Comprobación previa " + rest,
                _ => "Preflight " + rest,
            };
        }

        if (string.Equals(itemName, "Conflitos", StringComparison.Ordinal))
        {
            return Language switch
            {
                ExtensionLanguage.Spanish => "Conflictos",
                ExtensionLanguage.English => "Conflicts",
                _ => itemName,
            };
        }

        return itemName;
    }

    public string RoleLabel(string role)
    {
        return ExtensionUiTerms.RoleLabel(Language, role);
    }

    public string Translate(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return source;
        }

        if (Language == ExtensionLanguage.PortugueseBrazil)
        {
            return ExtensionUiTerms.PortugueseChrome(source);
        }

        return Language == ExtensionLanguage.Spanish
            ? source switch
            {
                "Preferencias gerais do wizard na KB ativa" => "Preferencias generales del wizard en la KB activa",
                "Passo 2 - Configurar contrato" => "Paso 2 - Configurar contrato",
                "Passo 3 - Revisar paths e seguranca" => "Paso 3 - Revisar rutas y seguridad",
                "Paths" => "Rutas",
                "Seguranca" => "Seguridad",
                "Paginacao" => "Paginación",
                "Ordenacao" => "Ordenación",
                "Resumo B033" => "Resumen B033",
                "Services base path" => "Ruta base de servicios",
                "Resumo das decisoes acumuladas. B033 ainda nao executa nada na KB." => "Resumen de las decisiones acumuladas. B033 aún no ejecuta nada en la KB.",
                "Servicos" => "Servicios",
                "Serviços" => "Servicios",
                "Serviços REST. List, Get, Create e Update iniciam habilitados. Delete é opcional e inicia desmarcado." => "Servicios REST. List, Get, Create y Update comienzan habilitados. Delete es opcional y comienza desmarcado.",
                "Serviços REST do MVP. Todos iniciam habilitados." => "Servicios REST del MVP. Todos comienzan habilitados.",
                "Aba atual" => "Pestaña actual",
                "<nenhuma>" => "<ninguna>",
                "<não definido>" => "<no definido>",
                "Plano da Transaction ainda nao consultado na KB." => "Plan de la Transaction aún no consultado en la KB.",
                "Requests" => "Solicitudes",
                "Response" => "Respuesta",
                "Filtros List" => "Filtros de List",
                "Resumo B032" => "Resumen B032",
                "Segurança" => "Seguridad",
                "Paginação" => "Paginación",
                "Ordenação" => "Ordenación",
                "Obrigatórios" => "Obligatorios",
                "Business Component" => "Business Component",
                "SDTs" => "SDTs",
                "Procedures" => "Procedures",
                "API Object" => "API Object",
                "Metadata" => "Metadatos",
                "List" => "List",
                "Resumo" => "Resumen",
                "Decisões" => "Decisiones",
                "Endpoints e garantias" => "Endpoints y garantías",
                "Paths dos serviços" => "Rutas de los servicios",
                "CreateRequest - Obrigatório no payload (editável)" => "CreateRequest - Obligatorio en el payload (editable)",
                "UpdateRequest - Obrigatório no payload" => "UpdateRequest - Obligatorio en el payload",
                "Obrigatório no payload (editável)" => "Obligatorio en el payload (editable)",
                "Obrigatório no payload" => "Obligatorio en el payload",
                "Revise os SDTs planejados. A escrita so sera executada ao concluir o wizard se esta confirmacao estiver marcada e o preflight tecnico estiver OK." => "Revise los SDTs planificados. La escritura solo se ejecutará al finalizar el wizard si esta confirmación está marcada y el preflight técnico está correcto.",
                "Revise as Procedures planejadas. Esta etapa depende das estruturas de dados ja confirmadas ou reencontraveis na KB ativa." => "Revise las Procedures planificadas. Esta etapa depende de las estructuras de datos ya confirmadas o recuperables en la KB activa.",
                "Revise o API Object planejado. Esta etapa depende das estruturas de dados e das Procedures ja confirmadas ou reencontraveis na KB ativa." => "Revise el API Object planificado. Esta etapa depende de las estructuras de datos y las Procedures ya confirmadas o recuperables en la KB activa.",
                "Revise o File JSON de metadata. A gravação depende do API Object próprio já confirmado ou reencontrado." => "Revise el archivo JSON de metadatos. La escritura depende del API Object propio ya confirmado o recuperado.",
                "Revise a listagem da API. A conclusão atualiza a Procedure de listagem e sincroniza o API Object com parâmetros de página, filtros e retorno paginado." => "Revise el listado de la API. La finalización actualiza la Procedure de listado y sincroniza el API Object con parámetros de página, filtros y respuesta paginada.",
                "CreateRequest" => "CreateRequest",
                "UpdateRequest" => "UpdateRequest",
                "Description" => "Descripción",
                "Sensivel" => "Sensible",
                "Formula" => "Fórmula",
                "Auditoria" => "Auditoría",
                "Periodo" => "Período",
                "Intervalo" => "Intervalo",
                "Resumo das decisoes acumuladas. B032 ainda nao executa nada na KB." => "Resumen de las decisiones acumuladas. B032 aún no ejecuta nada en la KB.",
                "Selecione ao menos um servico." => "Seleccione al menos un servicio.",
                "Defaults de geracao" => "Valores predeterminados de generación",
                "Servicos marcados por padrao" => "Servicios marcados por defecto",
                "Seguranca e paginacao" => "Seguridad y paginación",
                "Security Level" => "Nivel de seguridad",
                "Incluir mensagens de erro do Business Component no corpo HTTP 422" => "Incluir los mensajes de error del Business Component en el cuerpo HTTP 422",
                "Com Security Level = None a API e publica: as mensagens de regra de negocio da KB ficam visiveis no JSON de erro." => "Con Security Level = None la API es pública: los mensajes de regla de negocio de la KB quedan visibles en el JSON de error.",
                "Authentication" => "Autenticación",
                "Authorization" => "Autorización",
                "None" => "Ninguno",
                "Default Page Size" => "Tamaño de página predeterminado",
                "Maximum Page Size" => "Tamaño máximo de página",
                "Marcar SDTs por padrao" => "Marcar SDTs por defecto",
                "Marcar Procedures por padrao" => "Marcar Procedures por defecto",
                "Marcar API Object por padrao" => "Marcar API Object por defecto",
                "Marcar metadata da API por padrao" => "Marcar metadatos de la API por defecto",
                "Marcar listagem por padrao" => "Marcar listado por defecto",
                "Marcar REST via Business Component por padrao" => "Marcar REST mediante Business Component por defecto",
                "Oferecer recuperacao de metadata orfa no Wizard" => "Ofrecer recuperación de metadatos huérfanos en el Wizard",
                "Oferecer a recuperacao quando o diario bloquear uma operacao" => "Ofrecer la recuperación cuando el diario bloquee una operación",
                "Diagnostico e recuperacao" => "Diagnóstico y recuperación",
                "Opcoes de investigacao. Nao sao necessarias no uso normal da extensao." => "Opciones de investigación. No son necesarias en el uso normal de la extensión.",
                "Habilitar Business Component agora" => "Habilitar Business Component ahora",
                "Foi encontrada uma API gerada pela extensao sem o File de metadata '{0}'. A recuperacao criara somente esse File, com o inventario dos objetos encontrados na KB ({1} Procedures, {2} SDTs proprios, {3} compartilhados). Ela devolve a possibilidade de remover a API gerada, mas nao recupera o contrato original: paginacao, ordenacao, campos obrigatorios e a estrutura hierarquica nao existem fora da metadata perdida, e o Sincronizar seguira bloqueado ate uma nova aplicacao completa. Nada mais sera alterado. Deseja recuperar agora?" => "Se encontró una API generada por la extensión sin el archivo de metadatos '{0}'. La recuperación creará solo ese archivo, con el inventario de los objetos encontrados en la KB ({1} Procedures, {2} SDTs propios, {3} compartidos). Devuelve la posibilidad de eliminar la API generada, pero no recupera el contrato original: paginación, ordenación, campos obligatorios y la estructura jerárquica no existen fuera de los metadatos perdidos, y Sincronizar seguirá bloqueado hasta una nueva aplicación completa. Nada más será modificado. ¿Desea recuperar ahora?",
                "A metadata '{0}' foi recuperada. Reabra o Wizard para continuar; nenhuma outra etapa foi executada nesta aplicacao." => "Los metadatos '{0}' fueron recuperados. Abra nuevamente el Wizard para continuar; no se ejecutó ninguna otra etapa en esta aplicación.",
                "A recuperacao da metadata '{0}' falhou: {1}" => "La recuperación de los metadatos '{0}' falló: {1}",
                "O File de metadata '{0}' existe, mas registra um API Object que nao esta mais na KB — tipicamente porque ele foi removido e outro foi gerado com o mesmo nome. Nesse estado o Wizard e o Remover ficam bloqueados. A recuperacao regravara esse File com o inventario atual ({1} Procedures, {2} SDTs proprios, {3} compartilhados) e o API Object que existe agora. O File ja era uma metadata reconstruida, sem o contrato original, entao nada de contrato se perde e o Sincronizar segue bloqueado ate uma nova aplicacao completa. Nenhum API Object, Procedure ou SDT sera alterado. Deseja recuperar agora?" => "El archivo de metadatos '{0}' existe, pero registra un API Object que ya no está en la KB — típicamente porque fue eliminado y se generó otro con el mismo nombre. En ese estado el Wizard y Eliminar quedan bloqueados. La recuperación reescribirá ese archivo con el inventario actual ({1} Procedures, {2} SDTs propios, {3} compartidos) y el API Object que existe ahora. El archivo ya era un metadato reconstruido, sin el contrato original, así que no se pierde ningún contrato y Sincronizar sigue bloqueado hasta una nueva aplicación completa. No se modificará ningún API Object, Procedure ni SDT. ¿Desea recuperar ahora?",
                "Habilitar Business Component altera a Transaction '{0}' na KB. A alteração não será revertida automaticamente ao cancelar o wizard ou remover a extensão. Deseja habilitar agora?" => "Habilitar Business Component cambia la Transaction '{0}' en la KB. El cambio no se revertirá automáticamente al cancelar el wizard o quitar la extensión. ¿Desea habilitarla ahora?",
                "Objeto principal '{0}' não foi encontrado na KB." => "No se encontró el objeto principal '{0}' en la KB.",
                "Não foi possível abrir o objeto principal: {0}" => "No fue posible abrir el objeto principal: {0}",
                "Confirmar: Criar ou validar estruturas de dados ao concluir" => "Confirmar: crear o validar estructuras de datos al finalizar",
                "Confirmar: Criar ou validar Procedures ao concluir" => "Confirmar: crear o validar Procedures al finalizar",
                "Confirmar: Criar ou validar API Object ao concluir" => "Confirmar: crear o validar API Object al finalizar",
                "Confirmar: Gravar metadata da API ao concluir" => "Confirmar: guardar los metadatos de la API al finalizar",
                "Completar REST via Business Component ao concluir" => "Completar REST mediante Business Component al finalizar",
                "Completar listagem ao concluir" => "Completar el listado al finalizar",
                "Marque ao menos um servico padrao." => "Marque al menos un servicio predeterminado.",
                "Delete marcado exige Get, Create e Update nos servicos padrao. Marque os tres ou desmarque Delete." => "Delete marcado exige Get, Create y Update en los servicios predeterminados. Marque los tres o desmarque Delete.",
                "Confirmar" => "Confirmar",
                "Confirmar: Completar REST via Business Component ao concluir" => "Confirmar: completar REST mediante Business Component al finalizar",
                "ao concluir" => "al finalizar",
                "Bloqueado: confirme SDTs, Procedures e API Object" => "Bloqueado: confirme SDTs, Procedures y API Object",
                "Bloqueado: confirme SDTs, Procedures e API Object antes de aplicar BC" => "Bloqueado: confirme SDTs, Procedures y API Object antes de aplicar BC",
                "Bloqueado: marque Get, Create e Update nos Serviços" => "Bloqueado: marque Get, Create y Update en Servicios",
                "Confirmar: Completar REST via Business Component após habilitar" => "Confirmar: completar REST mediante Business Component después de habilitar",
                "Business Component está desabilitado. Marque a habilitação explícita para continuar ou cancele o wizard." => "Business Component está deshabilitado. Marque la habilitación explícita para continuar o cancele el wizard.",
                "Não foi possível confirmar Business Component habilitado após a gravação." => "No fue posible confirmar Business Component habilitado después de guardar.",
                "Não foi possível ler os subníveis desta Transaction. O Wizard continua só com o cabeçalho. Detalhe: " => "No fue posible leer los subniveles de esta Transaction. El Wizard continúa solo con el encabezado. Detalle: ",
                "Falha ao habilitar Business Component: " => "Error al habilitar Business Component: ",
                "Bloqueado" => "Bloqueado",
                "Dependencia" => "Dependencia",
                "confirmada nesta execucao" => "confirmada en esta ejecución",
                "ja reencontrada na KB ativa" => "ya recuperada en la KB activa",
                "nao confirmada" => "no confirmada",
                "Estado: plano em memoria" => "Estado: plan en memoria",
                "Estado: teste bloqueado" => "Estado: prueba bloqueada",
                "conflito(s)" => "conflicto(s)",
                "Estado: teste de reencontro" => "Estado: prueba de recuperación",
                "Estado: teste de criacao" => "Estado: prueba de creación",
                "Estado: teste de complementacao" => "Estado: prueba de complementación",
                "estruturas de dados" => "estructuras de datos",
                "metadata da API" => "metadatos de la API",
                "Estado atual da KB indisponivel. Ajuste os campos obrigatorios do contrato para consultar a geracao." => "Estado actual de la KB no disponible. Ajuste los campos obligatorios del contrato para consultar la generación.",
                "Estado atual da KB" => "Estado actual de la KB",
                "Confirmado para escrita" => "Confirmado para escritura",
                "Sincronizar API com a Transaction" => "Sincronizar API con la Transaction",
                "Campos adicionados — marque onde incluir" => "Campos agregados — marque dónde incluir",
                "Conflitos de SDT editado manualmente" => "Conflictos de SDT editado manualmente",
                "Nenhum conflito de SDT detectado." => "No se detectaron conflictos de SDT.",
                "Avisos: remocoes e mudancas de tipo podem quebrar clientes; novo campo obrigatorio via BC pode quebrar Create." => "Avisos: las eliminaciones y los cambios de tipo pueden romper clientes; un campo nuevo obligatorio vía BC puede romper Create.",
                "Servicos REST do MVP. Todos iniciam habilitados." => "Servicios REST del MVP. Todos comienzan habilitados.",
                "Campos devolvidos no response principal." => "Campos devueltos en la respuesta principal.",
                "Incluir este subnível" => "Incluir este subnivel",
                "Incluir contador no List" => "Incluir contador en List",
                "Subníveis selecionados" => "Subniveles seleccionados",
                "Atributo inferido" => "Atributo inferido",
                "Atributo redundante" => "Atributo redundante",
                "Chave autonumerada" => "Clave autonumerada",
                "Chave herdada do nível pai" => "Clave heredada del nivel padre",
                "Campo tecnicamente inadequado" => "Campo técnicamente inadecuado",
                "Profundidade não validada: a evidência da sprint cobre até 4 níveis. A geração não é bloqueada; desmarque os níveis mais profundos se não quiser incluí-los." => "Profundidad no validada: la evidencia de la sprint cubre hasta 4 niveles. La generación no se bloquea; desmarque los niveles más profundos si no quiere incluirlos.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0). Chave primária não autonumerada inicia opcional no Create; marque aqui se quiser exigir o valor no payload. Em subnível, a marcação fica só na UI nesta frente: o writer ainda valida Required apenas no cabeçalho." => "Required marca el miembro como obligatorio en el payload: Create/Update responden 400 cuando falta o tiene el valor predeterminado del tipo (vacío, false o 0). La clave primaria no autonumerada inicia opcional en Create; márquela aquí si quiere exigir el valor en el payload. En un subnivel, la marca queda solo en la UI en esta fase: el writer todavía valida Required solo en el encabezado.",
                "Filtros candidatos para o servico List." => "Filtros candidatos para el servicio List.",
                "Filtros candidatos para o serviço List." => "Filtros candidatos para el servicio List.",
                "Paths dos servicos" => "Rutas de los servicios",
                "Nome API" => "Nombre de la API",
                "Security Level unico aplicado aos servicos gerados no MVP." => "Nivel de seguridad único aplicado a los servicios generados en el MVP.",
                "Security Level único aplicado aos serviços gerados no MVP." => "Nivel de seguridad único aplicado a los servicios generados en el MVP.",
                "Authentication inicia selecionado por seguranca. None permanece apenas como decisao prototipica nesta etapa." => "Authentication comienza seleccionado por seguridad. None permanece solo como decisión prototípica en esta etapa.",
                "Security Level do Delete (somente quando o serviço Delete estiver marcado). Pode ser mais restritivo que o dos demais serviços." => "Security Level de Delete (solo cuando el servicio Delete esté marcado). Puede ser más restrictivo que el de los demás servicios.",
                "Security Level do Delete" => "Security Level de Delete",
                "Delete com Security Level = None deixa a exclusao publica. Confirme com consciencia." => "Delete con Security Level = None deja la eliminación pública. Confirme con conciencia.",
                "Delete com Security Level = None deixa a exclusao publica." => "Delete con Security Level = None deja la eliminación pública.",
                "Marcar Delete gera exclusao de registro via Business Component. Apagar o cabecalho apaga as linhas filhas na mesma transacao atomica. Continuar?" => "Marcar Delete genera eliminación de registro vía Business Component. Borrar el encabezado borra las líneas hijas en la misma transacción atómica. ¿Continuar?",
                "Delete exige Completar REST via Business Component no mesmo Apply." => "Delete exige Completar REST vía Business Component en el mismo Apply.",
                "Delete exige Completar REST via Business Component. Desmarcar essa etapa também desmarca Delete. Continuar?" => "Delete exige Completar REST vía Business Component. Desmarcar esta etapa también desmarca Delete. ¿Continuar?",
                "Existe na KB" => "Existe en la KB",
                "Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. Os objetos continuam na KB. Continuar?" => "Desmarcar Completar REST vía Business Component revierte Get, Create y Update a esqueleto al finalizar, y el API Object pierde los parámetros REST. Los objetos siguen en la KB. ¿Continuar?",
                "para remover, use Remover API gerada" => "para eliminar, use Eliminar API generada",
                "Travado: listagem divergente da geração; nada será rebaixado" => "Bloqueado: listado divergente de la generación; no se revertirá nada",
                "Travado: REST divergente da geração; nada será rebaixado" => "Bloqueado: REST divergente de la generación; no se revertirá nada",
                "Desmarcar Completar listagem rebaixa a Procedure do List a esqueleto ao concluir: o endpoint List perde filtros, paginação e ordenação. Os objetos continuam na KB. Continuar?" => "Desmarcar Completar listado revierte la Procedure de List a esqueleto al finalizar: el endpoint List pierde filtros, paginación y ordenación. Los objetos siguen en la KB. ¿Continuar?",
                "Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. O endpoint Delete também sai, e a Procedure do Delete vira esqueleto. Os objetos continuam na KB. Continuar?" => "Desmarcar Completar REST vía Business Component revierte Get, Create y Update a esqueleto al finalizar, y el API Object pierde los parámetros REST. El endpoint Delete también sale, y la Procedure de Delete pasa a esqueleto. Los objetos siguen en la KB. ¿Continuar?",
                "Desmarcar Delete tira o endpoint Delete do API Object ao concluir, e a Procedure do Delete vira esqueleto. A Procedure continua na KB e na metadata. Continuar?" => "Desmarcar Delete quita el endpoint Delete del API Object al finalizar, y la Procedure de Delete pasa a esqueleto. La Procedure sigue en la KB y en la metadata. ¿Continuar?",
                "*** REBAIXAMENTO CONFIRMADO *** Ao concluir, estas etapas voltam a esqueleto; nenhum objeto é apagado:" => "*** REVERSIÓN CONFIRMADA *** Al finalizar, estas etapas vuelven a esqueleto; no se elimina ningún objeto:",
                "Completar REST via Business Component: Get, Create e Update viram esqueleto e o API Object perde os parâmetros REST." => "Completar REST vía Business Component: Get, Create y Update pasan a esqueleto y el API Object pierde los parámetros REST.",
                "Completar listagem: a Procedure do List vira esqueleto." => "Completar listado: la Procedure de List pasa a esqueleto.",
                "Delete: o endpoint sai do API Object e a Procedure do Delete vira esqueleto, sem sair da metadata." => "Delete: el endpoint sale del API Object y la Procedure de Delete pasa a esqueleto, sin salir de la metadata.",
                "O serviço Delete exige Completar REST via Business Component no mesmo Apply. Não gera skeleton nem rota sem 200/404/422. Marque a etapa ou desmarque Delete. Nenhuma alteração foi feita." => "El servicio Delete exige Completar REST vía Business Component en el mismo Apply. No genera skeleton ni ruta sin 200/404/422. Marque la etapa o desmarque Delete. No se realizó ningún cambio.",
                "Delete marcado sem Completar REST via Business Component não gera o endpoint." => "Delete marcado sin Completar REST vía Business Component no genera el endpoint.",
                "*** DESISTÊNCIA DO DELETE *** A confirmação foi recusada nesta sessão. O serviço Delete foi desmarcado e não será gerado." => "*** DESISTENCIA DE DELETE *** La confirmación fue rechazada en esta sesión. El servicio Delete fue desmarcado y no será generado.",
                "Ordenacao estatica inicial. A chave primaria completa e acrescentada como desempate ascendente." => "Ordenación estática inicial. La clave primaria completa se añade como desempate ascendente.",
                "Ordenação estática inicial. A chave primária completa é acrescentada como desempate ascendente." => "Ordenación estática inicial. La clave primaria completa se añade como desempate ascendente.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0). Chave primária não autonumerada inicia opcional no Create; marque aqui se quiser exigir o valor no payload." => "Required marca el miembro obligatorio en el payload: Create/Update responden 400 cuando llega ausente o con el valor predeterminado del tipo (vacío, false o 0). La clave primaria no autonumerada comienza opcional en Create; márquela aquí si desea exigir el valor en el payload.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0)." => "Required marca el miembro obligatorio en el payload: Create/Update responden 400 cuando llega ausente o con el valor predeterminado del tipo (vacío, false o 0).",
                "Business Component preserva as regras da Transaction. A confirmação abaixo completa Get, Create e Update nas Procedures já geradas e, se Delete estiver marcado, também o Delete; sincroniza o API Object; não cria novos objetos." => "Business Component conserva las reglas de la Transaction. La confirmación completa Get, Create y Update en las Procedures ya generadas y, si Delete está marcado, también Delete; sincroniza el API Object; no crea objetos nuevos.",
                "SDTs planejados" => "SDTs planificados",
                "Procedures planejadas" => "Procedures planificadas",
                "API Object planejado" => "API Object planificado",
                "File de metadata planejado" => "Archivo de metadatos planificado",
                "List planejado" => "List planificado",
                "Resumo das decisões acumuladas para montagem do ApiPlan em memória." => "Resumen de las decisiones acumuladas para montar el ApiPlan en memoria.",
                "AVISO DE ESCALA: esta Transaction planeja {0} objetos (SDTs + Procedures). O Apply pode levar vários minutos. Abortar só para depois do objeto atual; um Save() longo pode congelar a IDE." => "AVISO DE ESCALA: esta Transaction planifica {0} objetos (SDTs + Procedures). El Apply puede tardar varios minutos. Abortar solo para después del objeto actual; un Save() largo puede congelar la IDE.",
                "Selecione ao menos um serviço." => "Seleccione al menos un servicio.",
                "Informe Nome API, Services base path e RestPath." => "Informe Nombre de la API, ruta base de servicios y RestPath.",
                "RestPath deve iniciar com '/'." => "RestPath debe comenzar con '/'.",
                "Default Page Size deve ser menor ou igual a Maximum Page Size." => "El tamaño de página predeterminado debe ser menor o igual que el tamaño máximo de página.",
                "Estado atual indisponivel" => "Estado actual no disponible",
                "Bloqueado: Business Component desabilitado" => "Bloqueado: Business Component deshabilitado",
                "Confirmar: Completar listagem ao concluir" => "Confirmar: completar el listado al finalizar",
                "Período" => "Período",
                "Sensível" => "Sensible",
                "Fórmula" => "Fórmula",
                "Reencontrar e validar" => "Reencontrar y validar",
                "Criar" => "Crear",
                "Completar" => "Completar",
                "Contem" => "Contiene",
                "Igual" => "Igual",
                "ComecaCom" => "Empieza con",
                "Começa com" => "Empieza con",
                "Bloqueado - Motivo: " => "Bloqueado - Motivo: ",
                "Desabilitado em request: regra NoAccept torna o atributo somente leitura via BC" => "Deshabilitado en request: la regla NoAccept deja el atributo de solo lectura vía BC",
                "Desabilitado no CreateRequest: chave primaria autonumerada pelo BC" => "Deshabilitado en CreateRequest: clave primaria autonumerada por el BC",
                "Desabilitado em request: auditoria operacional" => "Deshabilitado en request: auditoría operacional",
                "Desabilitado no UpdateRequest: chave primaria fica no RestPath" => "Deshabilitado en UpdateRequest: la clave primaria queda en el RestPath",
                "Desabilitado: atributo redundante" => "Deshabilitado: atributo redundante",
                "Desabilitado: formula nao atribuivel via BC" => "Deshabilitado: fórmula no asignable vía BC",
                "Desabilitado: tipo tecnico inadequado" => "Deshabilitado: tipo técnico inadecuado",
                "campo(s)" => "campo(s)",
                "filtro(s)" => "filtro(s)",
                "obrigatório(s) no payload" => "obligatorio(s) en el payload",
                "obrigatório no payload; 400 quando ausente ou com o valor default do tipo (vazio, false ou 0)" => "obligatorio en el payload; 400 cuando falta o tiene el valor predeterminado del tipo (vacío, false o 0)",
                "Campos bloqueados visíveis" => "Campos bloqueados visibles",
                "Criar ou validar estruturas de dados" => "Crear o validar estructuras de datos",
                "Criar ou validar Procedures" => "Crear o validar Procedures",
                "Criar ou validar API Object" => "Crear o validar API Object",
                "Completar listagem" => "Completar el listado",
                "Gravar metadata da API" => "Guardar metadatos de la API",
                "Completar REST via Business Component" => "Completar REST mediante Business Component",
                "Estado da geracao" => "Estado de la generación",
                "Campos bloqueados ficam visíveis com motivo no fluxo do wizard." => "Los campos bloqueados quedan visibles con motivo en el flujo del wizard.",
                "ApiPlan sera montado em memoria ao concluir o wizard." => "El ApiPlan se montará en memoria al finalizar el wizard.",
                "Estruturas de dados, Procedures, API Object, listagem e metadata so serao escritos se as respectivas abas estiverem confirmadas e o preflight tecnico estiver OK." => "Las estructuras de datos, Procedures, API Object, listado y metadatos solo se escribirán si las pestañas respectivas están confirmadas y el preflight técnico está correcto.",
                "A opção de Business Component completa Get, Create, Update e, se marcado, Delete, com status HTTP nas Procedures já geradas." => "La opción de Business Component completa Get, Create, Update y, si está marcado, Delete, con estado HTTP en las Procedures ya generadas.",
                "A listagem completa a primeira versão paginada do endpoint; a metadata grava o File JSON inicial." => "El listado completa la primera versión paginada del endpoint; los metadatos graban el File JSON inicial.",
                "Apta via Business Component" => "Apta mediante Business Component",
                "Sem Business Component, a habilitação e a aplicação REST via Business Component ficam bloqueadas. O wizard pode continuar para etapas que não exigem habilitar essa propriedade. A habilitação exige confirmação explícita e altera a Transaction na KB; cancelar o wizard depois disso não reverte automaticamente a propriedade." => "Sin Business Component, la habilitación y la aplicación REST mediante Business Component quedan bloqueadas. El wizard puede continuar en etapas que no exigen habilitar esa propiedad. La habilitación exige confirmación explícita y altera la Transaction en la KB; cancelar el wizard después no revierte automáticamente la propiedad.",
                "Filtros planejados" => "Filtros planificados",
                "Campo marcado como obrigatório no payload; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400." => "Campo marcado como obligatorio en el payload; ausente o con el valor predeterminado del tipo (vacío, false o 0) devuelve 400.",
                "Campo sensível selecionado permanece opcional no protótipo; se enviado, o valor é validado pelo BC." => "El campo sensible seleccionado permanece opcional en el prototipo; si se envía, el valor lo valida el BC.",
                "Chave primária não autonumerada inicia opcional no CreateRequest; omitida ou com default do tipo fica a cargo do BC/rules. Marque para exigir no payload." => "La clave primaria no autonumerada comienza opcional en CreateRequest; omitida o con el valor predeterminado del tipo queda a cargo del BC/rules. Márquela para exigirla en el payload.",
                "Campo nullable pode ser omitido; valor vazio presente continua valor enviado e sujeito ao BC." => "El campo nullable puede omitirse; un valor vacío presente sigue siendo valor enviado y sujeto al BC.",
                "Campo opcional no CreateRequest; omitido ou com default do tipo fica a cargo do BC/rules." => "Campo opcional en CreateRequest; omitido o con el valor predeterminado del tipo queda a cargo del BC/rules.",
                "Update via PUT exige todo membro selecionado preenchido; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400." => "Update vía PUT exige todo miembro seleccionado completado; ausente o con el valor predeterminado del tipo (vacío, false o 0) devuelve 400.",
                _ => source,
            }
            : source switch
            {
                "Preferencias gerais do wizard na KB ativa" => "General wizard preferences in the active KB",
                "Passo 2 - Configurar contrato" => "Step 2 - Configure contract",
                "Passo 3 - Revisar paths e seguranca" => "Step 3 - Review paths and security",
                "Paths" => "Paths",
                "Seguranca" => "Security",
                "Paginacao" => "Pagination",
                "Ordenacao" => "Ordering",
                "Resumo B033" => "B033 summary",
                "Resumo das decisoes acumuladas. B033 ainda nao executa nada na KB." => "Summary of accumulated decisions. B033 does not execute anything in the KB yet.",
                "Servicos" => "Services",
                "Serviços" => "Services",
                "Serviços REST. List, Get, Create e Update iniciam habilitados. Delete é opcional e inicia desmarcado." => "REST services. List, Get, Create, and Update start enabled. Delete is optional and starts unchecked.",
                "Serviços REST do MVP. Todos iniciam habilitados." => "MVP REST services. All start enabled.",
                "Aba atual" => "Current tab",
                "<nenhuma>" => "<none>",
                "<não definido>" => "<undefined>",
                "Plano da Transaction ainda nao consultado na KB." => "Transaction plan not yet read from the KB.",
                "Requests" => "Requests",
                "Response" => "Response",
                "Filtros List" => "List filters",
                "Resumo B032" => "B032 summary",
                "Segurança" => "Security",
                "Paginação" => "Pagination",
                "Ordenação" => "Ordering",
                "Obrigatórios" => "Required fields",
                "Business Component" => "Business Component",
                "SDTs" => "SDTs",
                "Procedures" => "Procedures",
                "API Object" => "API Object",
                "Metadata" => "Metadata",
                "List" => "List",
                "Resumo" => "Summary",
                "Decisões" => "Decisions",
                "Endpoints e garantias" => "Endpoints and guarantees",
                "Paths dos serviços" => "Service paths",
                "CreateRequest - Obrigatório no payload (editável)" => "CreateRequest - Required in payload (editable)",
                "UpdateRequest - Obrigatório no payload" => "UpdateRequest - Required in payload",
                "Obrigatório no payload (editável)" => "Required in payload (editable)",
                "Obrigatório no payload" => "Required in payload",
                "Revise os SDTs planejados. A escrita so sera executada ao concluir o wizard se esta confirmacao estiver marcada e o preflight tecnico estiver OK." => "Review the planned SDTs. Writing occurs on wizard completion only when this confirmation is selected and the technical preflight is successful.",
                "Revise as Procedures planejadas. Esta etapa depende das estruturas de dados ja confirmadas ou reencontraveis na KB ativa." => "Review the planned Procedures. This step depends on data structures already confirmed or recoverable in the active KB.",
                "Revise o API Object planejado. Esta etapa depende das estruturas de dados e das Procedures ja confirmadas ou reencontraveis na KB ativa." => "Review the planned API Object. This step depends on data structures and Procedures already confirmed or recoverable in the active KB.",
                "Revise o File JSON de metadata. A gravação depende do API Object próprio já confirmado ou reencontrado." => "Review the metadata JSON file. Writing depends on the owned API Object already confirmed or recovered.",
                "Revise a listagem da API. A conclusão atualiza a Procedure de listagem e sincroniza o API Object com parâmetros de página, filtros e retorno paginado." => "Review the API List endpoint. Completion updates the List Procedure and synchronizes the API Object with page parameters, filters, and paginated response.",
                "CreateRequest" => "CreateRequest",
                "UpdateRequest" => "UpdateRequest",
                "Description" => "Description",
                "Sensivel" => "Sensitive",
                "Formula" => "Formula",
                "Auditoria" => "Audit",
                "Periodo" => "Period",
                "Intervalo" => "Range",
                "Resumo das decisoes acumuladas. B032 ainda nao executa nada na KB." => "Summary of accumulated decisions. B032 does not execute anything in the KB yet.",
                "Selecione ao menos um servico." => "Select at least one service.",
                "Defaults de geracao" => "Generation defaults",
                "Servicos marcados por padrao" => "Services selected by default",
                "Seguranca e paginacao" => "Security and pagination",
                "Security Level" => "Security level",
                "Incluir mensagens de erro do Business Component no corpo HTTP 422" => "Include Business Component error messages in the HTTP 422 body",
                "Com Security Level = None a API e publica: as mensagens de regra de negocio da KB ficam visiveis no JSON de erro." => "With Security Level = None the API is public: Knowledge Base business rule messages become visible in the error JSON.",
                "Authentication" => "Authentication",
                "Authorization" => "Authorization",
                "None" => "None",
                "Default Page Size" => "Default page size",
                "Maximum Page Size" => "Maximum page size",
                "Marcar SDTs por padrao" => "Select SDTs by default",
                "Marcar Procedures por padrao" => "Select Procedures by default",
                "Marcar API Object por padrao" => "Select API Object by default",
                "Marcar metadata da API por padrao" => "Select API metadata by default",
                "Marcar listagem por padrao" => "Select list endpoint by default",
                "Marcar REST via Business Component por padrao" => "Select REST via Business Component by default",
                "Oferecer recuperacao de metadata orfa no Wizard" => "Offer orphan metadata recovery in the Wizard",
                "Oferecer a recuperacao quando o diario bloquear uma operacao" => "Offer recovery when the journal blocks an operation",
                "Diagnostico e recuperacao" => "Diagnostics and recovery",
                "Opcoes de investigacao. Nao sao necessarias no uso normal da extensao." => "Investigation options. They are not needed in normal use of the extension.",
                "Habilitar Business Component agora" => "Enable Business Component now",
                "Foi encontrada uma API gerada pela extensao sem o File de metadata '{0}'. A recuperacao criara somente esse File, com o inventario dos objetos encontrados na KB ({1} Procedures, {2} SDTs proprios, {3} compartilhados). Ela devolve a possibilidade de remover a API gerada, mas nao recupera o contrato original: paginacao, ordenacao, campos obrigatorios e a estrutura hierarquica nao existem fora da metadata perdida, e o Sincronizar seguira bloqueado ate uma nova aplicacao completa. Nada mais sera alterado. Deseja recuperar agora?" => "An extension-generated API was found without the metadata File '{0}'. Recovery will create only that File, holding the inventory of the objects found in the KB ({1} Procedures, {2} own SDTs, {3} shared). It restores the ability to remove the generated API, but it does not restore the original contract: pagination, ordering, required fields, and the hierarchical structure exist only in the lost metadata, and Synchronize stays blocked until a full apply. Nothing else will be changed. Recover now?",
                "A metadata '{0}' foi recuperada. Reabra o Wizard para continuar; nenhuma outra etapa foi executada nesta aplicacao." => "Metadata '{0}' was recovered. Reopen the Wizard to continue; no other stage was executed in this application.",
                "A recuperacao da metadata '{0}' falhou: {1}" => "Metadata recovery for '{0}' failed: {1}",
                "O File de metadata '{0}' existe, mas registra um API Object que nao esta mais na KB — tipicamente porque ele foi removido e outro foi gerado com o mesmo nome. Nesse estado o Wizard e o Remover ficam bloqueados. A recuperacao regravara esse File com o inventario atual ({1} Procedures, {2} SDTs proprios, {3} compartilhados) e o API Object que existe agora. O File ja era uma metadata reconstruida, sem o contrato original, entao nada de contrato se perde e o Sincronizar segue bloqueado ate uma nova aplicacao completa. Nenhum API Object, Procedure ou SDT sera alterado. Deseja recuperar agora?" => "The metadata File '{0}' exists, but records an API Object that is no longer in the KB — typically because it was removed and another was generated with the same name. In that state the Wizard and Remove are blocked. Recovery will rewrite that File with the current inventory ({1} Procedures, {2} own SDTs, {3} shared) and the API Object that exists now. The File was already a reconstructed metadata, without the original contract, so no contract is lost and Synchronize stays blocked until a full apply. No API Object, Procedure, or SDT will be changed. Recover now?",
                "Habilitar Business Component altera a Transaction '{0}' na KB. A alteração não será revertida automaticamente ao cancelar o wizard ou remover a extensão. Deseja habilitar agora?" => "Enabling Business Component changes the Transaction '{0}' in the KB. The change will not be reverted automatically when canceling the wizard or removing the extension. Enable it now?",
                "Objeto principal '{0}' não foi encontrado na KB." => "The main object '{0}' was not found in the KB.",
                "Não foi possível abrir o objeto principal: {0}" => "Could not open the main object: {0}",
                "Confirmar: Criar ou validar estruturas de dados ao concluir" => "Confirm: create or validate data structures on finish",
                "Confirmar: Criar ou validar Procedures ao concluir" => "Confirm: create or validate Procedures on finish",
                "Confirmar: Criar ou validar API Object ao concluir" => "Confirm: create or validate API Object on finish",
                "Confirmar: Gravar metadata da API ao concluir" => "Confirm: save API metadata on finish",
                "Completar REST via Business Component ao concluir" => "Complete REST via Business Component on finish",
                "Completar listagem ao concluir" => "Complete the List endpoint on finish",
                "Marque ao menos um servico padrao." => "Select at least one default service.",
                "Delete marcado exige Get, Create e Update nos servicos padrao. Marque os tres ou desmarque Delete." => "A marked Delete requires Get, Create, and Update among the default services. Check all three or clear Delete.",
                "Confirmar" => "Confirm",
                "Confirmar: Completar REST via Business Component ao concluir" => "Confirm: complete REST via Business Component on finish",
                "ao concluir" => "on finish",
                "Bloqueado: confirme SDTs, Procedures e API Object" => "Blocked: confirm SDTs, Procedures, and API Object",
                "Bloqueado: confirme SDTs, Procedures e API Object antes de aplicar BC" => "Blocked: confirm SDTs, Procedures, and API Object before applying BC",
                "Bloqueado: marque Get, Create e Update nos Serviços" => "Blocked: select Get, Create, and Update in Services",
                "Confirmar: Completar REST via Business Component após habilitar" => "Confirm: complete REST via Business Component after enabling",
                "Business Component está desabilitado. Marque a habilitação explícita para continuar ou cancele o wizard." => "Business Component is disabled. Select explicit enablement to continue or cancel the wizard.",
                "Não foi possível confirmar Business Component habilitado após a gravação." => "Could not confirm that Business Component was enabled after saving.",
                "Não foi possível ler os subníveis desta Transaction. O Wizard continua só com o cabeçalho. Detalhe: " => "Could not read sublevels of this Transaction. The Wizard continues with the header only. Detail: ",
                "Falha ao habilitar Business Component: " => "Failed to enable Business Component: ",
                "Bloqueado" => "Blocked",
                "Dependencia" => "Dependency",
                "confirmada nesta execucao" => "confirmed in this run",
                "ja reencontrada na KB ativa" => "already recovered in the active KB",
                "nao confirmada" => "not confirmed",
                "Estado: plano em memoria" => "Status: plan in memory",
                "Estado: teste bloqueado" => "Status: test blocked",
                "conflito(s)" => "conflict(s)",
                "Estado: teste de reencontro" => "Status: recovery test",
                "Estado: teste de criacao" => "Status: creation test",
                "Estado: teste de complementacao" => "Status: completion test",
                "estruturas de dados" => "data structures",
                "metadata da API" => "API metadata",
                "Estado atual da KB indisponivel. Ajuste os campos obrigatorios do contrato para consultar a geracao." => "Current KB state unavailable. Adjust the contract's required fields to inspect generation.",
                "Estado atual da KB" => "Current KB state",
                "Confirmado para escrita" => "Confirmed for writing",
                "Sincronizar API com a Transaction" => "Synchronize API with the Transaction",
                "Campos adicionados — marque onde incluir" => "Added fields — select where to include them",
                "Conflitos de SDT editado manualmente" => "Manually edited SDT conflicts",
                "Nenhum conflito de SDT detectado." => "No SDT conflicts detected.",
                "Avisos: remocoes e mudancas de tipo podem quebrar clientes; novo campo obrigatorio via BC pode quebrar Create." => "Warnings: removals and type changes can break clients; a new required field through BC can break Create.",
                "Servicos REST do MVP. Todos iniciam habilitados." => "MVP REST services. All start enabled.",
                "Campos devolvidos no response principal." => "Fields returned in the main response.",
                "Incluir este subnível" => "Include this sublevel",
                "Incluir contador no List" => "Include List counter",
                "Subníveis selecionados" => "Selected sublevels",
                "Atributo inferido" => "Inferred attribute",
                "Atributo redundante" => "Redundant attribute",
                "Chave autonumerada" => "Autonumber key",
                "Chave herdada do nível pai" => "Key inherited from the parent level",
                "Campo tecnicamente inadequado" => "Technically unsuitable field",
                "Profundidade não validada: a evidência da sprint cobre até 4 níveis. A geração não é bloqueada; desmarque os níveis mais profundos se não quiser incluí-los." => "Unvalidated depth: sprint evidence covers up to 4 levels. Generation is not blocked; clear the deeper levels if you do not want to include them.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0). Chave primária não autonumerada inicia opcional no Create; marque aqui se quiser exigir o valor no payload. Em subnível, a marcação fica só na UI nesta frente: o writer ainda valida Required apenas no cabeçalho." => "Required marks a member as mandatory in the payload: Create/Update return 400 when it is absent or has the type default value (empty, false, or 0). A non-autonumbered primary key starts optional in Create; select it here to require it in the payload. On a sublevel, the mark is UI-only in this phase: the writer still validates Required only on the header.",
                "Filtros candidatos para o servico List." => "Candidate filters for the List service.",
                "Filtros candidatos para o serviço List." => "Candidate filters for the List service.",
                "Paths dos servicos" => "Service paths",
                "Nome API" => "API name",
                "Services base path" => "Services base path",
                "Security Level unico aplicado aos servicos gerados no MVP." => "Single security level applied to services generated in the MVP.",
                "Security Level único aplicado aos serviços gerados no MVP." => "Single security level applied to services generated in the MVP.",
                "Authentication inicia selecionado por seguranca. None permanece apenas como decisao prototipica nesta etapa." => "Authentication starts selected for security. None remains only as a prototype decision at this stage.",
                "Security Level do Delete (somente quando o serviço Delete estiver marcado). Pode ser mais restritivo que o dos demais serviços." => "Delete Security Level (only when the Delete service is checked). It may be more restrictive than the other services.",
                "Security Level do Delete" => "Delete Security Level",
                "Delete com Security Level = None deixa a exclusao publica. Confirme com consciencia." => "Delete with Security Level = None leaves deletion public. Confirm deliberately.",
                "Delete com Security Level = None deixa a exclusao publica." => "Delete with Security Level = None leaves deletion public.",
                "Marcar Delete gera exclusao de registro via Business Component. Apagar o cabecalho apaga as linhas filhas na mesma transacao atomica. Continuar?" => "Checking Delete generates record deletion via Business Component. Deleting the header deletes child rows in the same atomic transaction. Continue?",
                "Delete exige Completar REST via Business Component no mesmo Apply." => "Delete requires Completing REST via Business Component in the same Apply.",
                "Delete exige Completar REST via Business Component. Desmarcar essa etapa também desmarca Delete. Continuar?" => "Delete requires Completing REST via Business Component. Clearing that step also clears Delete. Continue?",
                "Existe na KB" => "Exists in the KB",
                "Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. Os objetos continuam na KB. Continuar?" => "Clearing Complete REST via Business Component reverts Get, Create and Update to skeletons on finish, and the API Object loses the REST parameters. The objects stay in the KB. Continue?",
                "para remover, use Remover API gerada" => "to remove it, use Remove generated API",
                "Travado: listagem divergente da geração; nada será rebaixado" => "Locked: listing diverges from the generation; nothing will be reverted",
                "Travado: REST divergente da geração; nada será rebaixado" => "Locked: REST diverges from the generation; nothing will be reverted",
                "Desmarcar Completar listagem rebaixa a Procedure do List a esqueleto ao concluir: o endpoint List perde filtros, paginação e ordenação. Os objetos continuam na KB. Continuar?" => "Clearing Complete listing reverts the List Procedure to a skeleton on finish: the List endpoint loses filters, pagination and ordering. The objects stay in the KB. Continue?",
                "Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. O endpoint Delete também sai, e a Procedure do Delete vira esqueleto. Os objetos continuam na KB. Continuar?" => "Clearing Complete REST via Business Component reverts Get, Create and Update to skeletons on finish, and the API Object loses the REST parameters. The Delete endpoint is removed too, and the Delete Procedure becomes a skeleton. The objects stay in the KB. Continue?",
                "Desmarcar Delete tira o endpoint Delete do API Object ao concluir, e a Procedure do Delete vira esqueleto. A Procedure continua na KB e na metadata. Continuar?" => "Clearing Delete removes the Delete endpoint from the API Object on finish, and the Delete Procedure becomes a skeleton. The Procedure stays in the KB and in the metadata. Continue?",
                "*** REBAIXAMENTO CONFIRMADO *** Ao concluir, estas etapas voltam a esqueleto; nenhum objeto é apagado:" => "*** REVERSION CONFIRMED *** On finish, these steps go back to skeletons; no object is deleted:",
                "Completar REST via Business Component: Get, Create e Update viram esqueleto e o API Object perde os parâmetros REST." => "Complete REST via Business Component: Get, Create and Update become skeletons and the API Object loses the REST parameters.",
                "Completar listagem: a Procedure do List vira esqueleto." => "Complete listing: the List Procedure becomes a skeleton.",
                "Delete: o endpoint sai do API Object e a Procedure do Delete vira esqueleto, sem sair da metadata." => "Delete: the endpoint leaves the API Object and the Delete Procedure becomes a skeleton, without leaving the metadata.",
                "O serviço Delete exige Completar REST via Business Component no mesmo Apply. Não gera skeleton nem rota sem 200/404/422. Marque a etapa ou desmarque Delete. Nenhuma alteração foi feita." => "The Delete service requires Completing REST via Business Component in the same Apply. It does not generate a skeleton or a route without 200/404/422. Check that step or clear Delete. No changes were made.",
                "Delete marcado sem Completar REST via Business Component não gera o endpoint." => "Delete checked without Completing REST via Business Component does not generate the endpoint.",
                "*** DESISTÊNCIA DO DELETE *** A confirmação foi recusada nesta sessão. O serviço Delete foi desmarcado e não será gerado." => "*** DELETE WITHDRAWN *** Confirmation was declined in this session. The Delete service was unchecked and will not be generated.",
                "Ordenacao estatica inicial. A chave primaria completa e acrescentada como desempate ascendente." => "Initial static ordering. The complete primary key is added as an ascending tiebreaker.",
                "Ordenação estática inicial. A chave primária completa é acrescentada como desempate ascendente." => "Initial static ordering. The complete primary key is added as an ascending tiebreaker.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0). Chave primária não autonumerada inicia opcional no Create; marque aqui se quiser exigir o valor no payload." => "Required marks a member as mandatory in the payload: Create/Update return 400 when it is absent or has the type default value (empty, false, or 0). A non-autonumbered primary key starts optional in Create; select it here to require it in the payload.",
                "Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0)." => "Required marks a member as mandatory in the payload: Create/Update return 400 when it is absent or has the type default value (empty, false, or 0).",
                "Business Component preserva as regras da Transaction. A confirmação abaixo completa Get, Create e Update nas Procedures já geradas e, se Delete estiver marcado, também o Delete; sincroniza o API Object; não cria novos objetos." => "Business Component preserves the Transaction rules. The confirmation completes Get, Create, and Update in the generated Procedures and, if Delete is marked, also Delete; it synchronizes the API Object; it does not create new objects.",
                "SDTs planejados" => "Planned SDTs",
                "Procedures planejadas" => "Planned Procedures",
                "API Object planejado" => "Planned API Object",
                "File de metadata planejado" => "Planned metadata file",
                "List planejado" => "Planned List",
                "Resumo das decisões acumuladas para montagem do ApiPlan em memória." => "Summary of accumulated decisions for building the ApiPlan in memory.",
                "AVISO DE ESCALA: esta Transaction planeja {0} objetos (SDTs + Procedures). O Apply pode levar vários minutos. Abortar só para depois do objeto atual; um Save() longo pode congelar a IDE." => "SCALE WARNING: this Transaction plans {0} objects (SDTs + Procedures). Apply may take several minutes. Abort only stops after the current object; a long Save() may freeze the IDE.",
                "Selecione ao menos um serviço." => "Select at least one service.",
                "Informe Nome API, Services base path e RestPath." => "Enter the API name, services base path, and RestPath.",
                "RestPath deve iniciar com '/'." => "RestPath must start with '/'.",
                "Default Page Size deve ser menor ou igual a Maximum Page Size." => "Default page size must be less than or equal to maximum page size.",
                "Estado atual indisponivel" => "Current state unavailable",
                "Bloqueado: Business Component desabilitado" => "Blocked: Business Component disabled",
                "Confirmar: Completar listagem ao concluir" => "Confirm: complete the List endpoint on finish",
                "Período" => "Period",
                "Sensível" => "Sensitive",
                "Fórmula" => "Formula",
                "Reencontrar e validar" => "Re-encounter and validate",
                "Criar" => "Create",
                "Completar" => "Complete",
                "Contem" => "Contains",
                "Igual" => "Equals",
                "ComecaCom" => "Starts with",
                "Começa com" => "Starts with",
                "Bloqueado - Motivo: " => "Blocked - Reason: ",
                "Desabilitado em request: regra NoAccept torna o atributo somente leitura via BC" => "Disabled in request: NoAccept rule makes the attribute read-only via BC",
                "Desabilitado no CreateRequest: chave primaria autonumerada pelo BC" => "Disabled in CreateRequest: primary key autonumbered by the BC",
                "Desabilitado em request: auditoria operacional" => "Disabled in request: operational audit",
                "Desabilitado no UpdateRequest: chave primaria fica no RestPath" => "Disabled in UpdateRequest: primary key stays in the RestPath",
                "Desabilitado: atributo redundante" => "Disabled: redundant attribute",
                "Desabilitado: formula nao atribuivel via BC" => "Disabled: formula not assignable via BC",
                "Desabilitado: tipo tecnico inadequado" => "Disabled: inadequate technical type",
                "campo(s)" => "field(s)",
                "filtro(s)" => "filter(s)",
                "obrigatório(s) no payload" => "required in payload",
                "obrigatório no payload; 400 quando ausente ou com o valor default do tipo (vazio, false ou 0)" => "required in payload; 400 when missing or set to the type default (empty, false, or 0)",
                "Campos bloqueados visíveis" => "Blocked fields visible",
                "Criar ou validar estruturas de dados" => "Create or validate data structures",
                "Criar ou validar Procedures" => "Create or validate Procedures",
                "Criar ou validar API Object" => "Create or validate API Object",
                "Completar listagem" => "Complete listing",
                "Gravar metadata da API" => "Save API metadata",
                "Completar REST via Business Component" => "Complete REST via Business Component",
                "Estado da geracao" => "Generation state",
                "Campos bloqueados ficam visíveis com motivo no fluxo do wizard." => "Blocked fields remain visible with a reason in the wizard flow.",
                "ApiPlan sera montado em memoria ao concluir o wizard." => "The ApiPlan will be built in memory when the wizard finishes.",
                "Estruturas de dados, Procedures, API Object, listagem e metadata so serao escritos se as respectivas abas estiverem confirmadas e o preflight tecnico estiver OK." => "Data structures, Procedures, API Object, listing, and metadata are written only if the respective tabs are confirmed and the technical preflight succeeds.",
                "A opção de Business Component completa Get, Create, Update e, se marcado, Delete, com status HTTP nas Procedures já geradas." => "The Business Component option completes Get, Create, Update, and Delete when marked, with HTTP status in the already generated Procedures.",
                "A listagem completa a primeira versão paginada do endpoint; a metadata grava o File JSON inicial." => "Listing completes the first paginated version of the endpoint; metadata writes the initial JSON File.",
                "Apta via Business Component" => "Ready via Business Component",
                "Sem Business Component, a habilitação e a aplicação REST via Business Component ficam bloqueadas. O wizard pode continuar para etapas que não exigem habilitar essa propriedade. A habilitação exige confirmação explícita e altera a Transaction na KB; cancelar o wizard depois disso não reverte automaticamente a propriedade." => "Without Business Component, enabling and applying REST via Business Component remain blocked. The wizard can continue with stages that do not require enabling that property. Enabling requires explicit confirmation and changes the Transaction in the KB; canceling the wizard afterwards does not automatically revert the property.",
                "Filtros planejados" => "Planned filters",
                "Campo marcado como obrigatório no payload; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400." => "Field marked as required in the payload; missing or set to the type default (empty, false, or 0) returns 400.",
                "Campo sensível selecionado permanece opcional no protótipo; se enviado, o valor é validado pelo BC." => "The selected sensitive field remains optional in the prototype; if sent, the value is validated by the BC.",
                "Chave primária não autonumerada inicia opcional no CreateRequest; omitida ou com default do tipo fica a cargo do BC/rules. Marque para exigir no payload." => "A non-autonumbered primary key starts optional in CreateRequest; omitted or with the type default is left to the BC/rules. Select it to require it in the payload.",
                "Campo nullable pode ser omitido; valor vazio presente continua valor enviado e sujeito ao BC." => "A nullable field may be omitted; an empty value that is present remains a sent value and is subject to the BC.",
                "Campo opcional no CreateRequest; omitido ou com default do tipo fica a cargo do BC/rules." => "Optional field in CreateRequest; omitted or with the type default is left to the BC/rules.",
                "Update via PUT exige todo membro selecionado preenchido; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400." => "Update via PUT requires every selected member to be filled; missing or set to the type default (empty, false, or 0) returns 400.",
                _ => source,
            };
    }
}

internal static class ExtensionLocalization
{
    public static ExtensionTexts For(KnowledgeBase? knowledgeBase)
    {
        return new ExtensionTexts(Resolve(knowledgeBase));
    }

    public static ExtensionLanguage Resolve(KnowledgeBase? knowledgeBase)
    {
        if (knowledgeBase is null)
        {
            return ExtensionLanguage.English;
        }

        foreach (var rawValue in ReadLanguageValues(knowledgeBase))
        {
            Language? language = null;
            try
            {
                language = FindLanguage(knowledgeBase.DesignModel, rawValue);
            }
            catch
            {
                // O valor bruto ainda pode ser uma tag/nome diretamente reconhecível.
            }

            if (language is not null)
            {
                // Se a KB expõe um idioma conhecido, o IETF tag tem precedência
                // sobre o texto de apresentação (por exemplo, pt-PT).
                return ExtensionLanguageResolver.Resolve(
                    language.Name,
                    language.IETFLanguageTag,
                    Convert.ToString(rawValue, CultureInfo.InvariantCulture));
            }

            var resolvedFromRawValue = ExtensionLanguageResolver.Resolve(
                languageName: null,
                ietfLanguageTag: null,
                rawValue: Convert.ToString(rawValue, CultureInfo.InvariantCulture));
            if (resolvedFromRawValue != ExtensionLanguage.English)
            {
                return resolvedFromRawValue;
            }
        }

        return ExtensionLanguage.English;
    }

    public static bool IsCurrentKnowledgeBase(ExtensionLanguage expected)
    {
        var knowledgeBase = UIServices.IsKBAvailable ? UIServices.KB.CurrentKB : null;
        return Resolve(knowledgeBase) == expected;
    }

    private static Language? FindLanguage(KBModel designModel, object? rawValue)
    {
        if (rawValue is Language languageValue)
        {
            return languageValue;
        }

        var rawText = Convert.ToString(rawValue, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return null;
        }

        if (int.TryParse(rawText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var languageId))
        {
            try
            {
                var byId = Language.Get(designModel, languageId);
                if (byId is not null)
                {
                    return byId;
                }
            }
            catch
            {
                // Continua com a busca por nome ou tag.
            }
        }

        try
        {
            var direct = Language.Get(designModel, rawText);
            if (direct is not null)
            {
                return direct;
            }
        }
        catch
        {
            // Continua com a busca por ID, nome ou tag entre os idiomas carregados.
        }

        IEnumerable<Language> languages;
        try
        {
            languages = Language.GetAll(designModel);
        }
        catch
        {
            return null;
        }

        foreach (var language in languages)
        {
            if (string.Equals(language.Id.ToString(CultureInfo.InvariantCulture), rawText, StringComparison.OrdinalIgnoreCase)
                || string.Equals(language.Name, rawText, StringComparison.OrdinalIgnoreCase)
                || string.Equals(language.IETFLanguageTag, rawText, StringComparison.OrdinalIgnoreCase))
            {
                return language;
            }
        }

        return null;
    }

    private static IEnumerable<object?> ReadLanguageValues(KnowledgeBase knowledgeBase)
    {
        var values = new List<object?>();
        var properties = knowledgeBase.Properties;
        var propertyName = Artech.Genexus.Common.Properties.KB.KbLanguage;

        TryAddPropertyValue(values, () => properties.GetPropertyValue(propertyName));
        TryAddPropertyValue(values, () => properties[propertyName]);
        TryAddPropertyValue(values, () => properties.GetStoredPropertyValue(propertyName));
        TryAddPropertyValue(values, () => properties.GetPropertyValueString(propertyName));

        return values;
    }

    private static void TryAddPropertyValue(ICollection<object?> values, Func<object?> readValue)
    {
        try
        {
            var value = readValue();
            if (value is not null)
            {
                values.Add(value);
            }
        }
        catch
        {
            // Uma forma de leitura pode não estar disponível em todas as versões da IDE.
        }
    }
}
