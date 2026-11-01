using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Artech.Architecture.Common.Objects;
using Artech.Genexus.Common.Objects;
using GenexusOpenApiBuilder.Extension.Domain;
using GenexusOpenApiBuilder.Extension.Diagnostics;

namespace GenexusOpenApiBuilder.Extension;

internal sealed class PrototypeWizardDialog : Form
{
    private readonly ExtensionTexts _texts;
    private readonly KBModel _designModel;
    private readonly Transaction _transaction;
    private readonly bool _transactionHasSublevels;
    private readonly PrototypeWizardContractSnapshot _snapshot;
    private readonly PrototypeBusinessComponentSnapshot _businessComponentSnapshot;
    private readonly PrototypeWizardPreferences _preferences;
    private readonly Action<string> _writeBusinessComponentOutput;
    private readonly FlowLayoutPanel _servicesList = CreateChoicePanel();
    private readonly FlowLayoutPanel _createFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _updateFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _responseFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _filtersList = CreateChoicePanel();
    private readonly TextBox _apiNameText = CreateSingleLineTextBox();
    private readonly CheckBox _reconstructedContractConfirm = new() { AutoSize = true, Dock = DockStyle.Top };
    private readonly TextBox _reconstructedContractText = CreateReadOnlyTextBox();
    private readonly Label _reconstructedContractNotice = new() { AutoSize = true, Dock = DockStyle.Top, MaximumSize = new Size(1500, 0) };
    private IReadOnlyDictionary<string, string>? _initialReconstructedValues;
    private readonly TextBox _servicesBasePathText = CreateSingleLineTextBox();
    private readonly TextBox _restPathText = CreateSingleLineTextBox();
    private readonly TextBox _endpointsText = CreateReadOnlyTextBox();
    private readonly RadioButton _securityAuthenticationRadio = new() { AutoSize = true, Text = "Authentication", Checked = true, Margin = new Padding(0, 2, 18, 2) };
    private readonly RadioButton _securityAuthorizationRadio = new() { AutoSize = true, Text = "Authorization", Margin = new Padding(0, 2, 18, 2) };
    private readonly RadioButton _securityNoneRadio = new() { AutoSize = true, Text = "None", Margin = new Padding(0, 2, 18, 2) };
    private readonly CheckBox _includeBcErrorMessagesCheck = new() { AutoSize = true, Checked = true, Margin = new Padding(0, 8, 0, 2) };
    private readonly Label _bcErrorMessagesWarningLabel = new() { AutoSize = true, ForeColor = Color.DarkGoldenrod, MaximumSize = new Size(780, 0), Margin = new Padding(0, 4, 0, 0) };
    private readonly ComboBox _deleteSecurityCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly Label _deleteSecurityWarningLabel = new() { AutoSize = true, ForeColor = Color.DarkGoldenrod, MaximumSize = new Size(780, 0), Margin = new Padding(0, 4, 0, 0) };
    private bool _deleteConfirmedThisSession;
    private bool _deleteDeclinedThisSession;
    private bool _deleteSecurityEditedManually;
    private readonly NumericUpDown _defaultPageSize = CreateNumericInput();
    private readonly NumericUpDown _maximumPageSize = CreateNumericInput();
    private readonly ListBox _staticOrderList = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true, IntegralHeight = false };
    private readonly FlowLayoutPanel _createRequiredList = CreateChoicePanel();
    private readonly TextBox _updateRequiredText = CreateReadOnlyTextBox();
    private readonly TextBox _businessComponentText = CreateReadOnlyTextBox();
    private readonly CheckBox _enableBusinessComponentCheck = new() { AutoSize = true, Text = "Habilitar Business Component agora", Dock = DockStyle.Top };
    private readonly TextBox _summaryDecisionText = CreateReadOnlyTextBox();
    private readonly TextBox _summaryEndpointText = CreateReadOnlyTextBox();
    private readonly CheckBox _generateSdtsCheck = new() { AutoSize = true, Text = "Confirmar: Criar ou validar estruturas de dados ao concluir", Dock = DockStyle.Top };
    private readonly CheckBox _generateProceduresCheck = new() { AutoSize = true, Text = "Confirmar: Criar ou validar Procedures ao concluir", Dock = DockStyle.Top };
    private readonly CheckBox _generateApiObjectCheck = new() { AutoSize = true, Text = "Confirmar: Criar ou validar API Object ao concluir", Dock = DockStyle.Top };
    private readonly CheckBox _generateMetadataCheck = new() { AutoSize = true, Text = "Confirmar: Gravar metadata da API ao concluir", Dock = DockStyle.Top };
    private readonly CheckBox _applyBusinessComponentCheck = new() { AutoSize = true, Text = "Completar REST via Business Component ao concluir", Dock = DockStyle.Top };
    private readonly CheckBox _applyListCheck = new() { AutoSize = true, Text = "Completar listagem ao concluir", Dock = DockStyle.Top };
    private readonly TextBox _sdtGenerationText = CreateReadOnlyTextBox();
    private readonly TextBox _procedureGenerationText = CreateReadOnlyTextBox();
    private readonly TextBox _apiObjectGenerationText = CreateReadOnlyTextBox();
    private readonly TextBox _listGenerationText = CreateReadOnlyTextBox();
    private readonly TextBox _metadataGenerationText = CreateReadOnlyTextBox();
    private readonly Label _headerLabel = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold),
        Padding = new Padding(0, 0, 0, 8),
        TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Multiline = true };

    private Button? _nextButton;
    private Button? _backButton;
    private bool _showingSummary;
    private bool _suppressTabChanged;
    private int _lastWorkingTabIndex;
    private bool _loadingSnapshot;
    private bool _servicesBasePathEditedManually;
    private bool _businessComponentEnabledDuringWizard;
    private bool _suppressGenerationPreviewRefresh;
    private bool _refreshGenerationPreviewRunning;
    private ApiPlanGenerationState? _cachedGenerationState;
    private string? _cachedGenerationFingerprint;
    private bool _apiObjectOwnershipDiagnosticWritten;
    private bool _applyBusinessComponentWhenReady;
    private bool _suppressDeleteBcCoupling;
    // B108: estado das etapas na abertura (espelho) e rebaixamentos confirmados nesta execução.
    private ApiPlanAppliedStages _appliedStages = ApiPlanAppliedStages.Absent;
    private bool _suppressRetractionPrompt;
    private bool _retractBusinessComponentConfirmed;
    private bool _retractListConfirmed;
    private bool _retractDeleteConfirmed;
    private string _generationContext = "Plano da Transaction ainda nao consultado na KB.";
    private readonly ComboBox _requestLevelSelector = CreateLevelComboBox();
    private readonly ComboBox _responseLevelSelector = CreateLevelComboBox();
    private readonly ComboBox _requiredLevelSelector = CreateLevelComboBox();
    private readonly CheckBox _includeLevelCheckRequests = new() { AutoSize = true };
    private readonly CheckBox _includeLevelCheckResponse = new() { AutoSize = true };
    private readonly CheckBox _includeLevelCheckRequired = new() { AutoSize = true };
    private readonly CheckBox _listCountCheckRequests = new() { AutoSize = true };
    private readonly CheckBox _listCountCheckResponse = new() { AutoSize = true };
    private readonly CheckBox _listCountCheckRequired = new() { AutoSize = true };
    private readonly Label _depthWarningRequests = CreateDepthWarningLabel();
    private readonly Label _depthWarningResponse = CreateDepthWarningLabel();
    private readonly Label _depthWarningRequired = CreateDepthWarningLabel();
    private readonly FlowLayoutPanel _levelCreateFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _levelUpdateFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _levelResponseFieldsList = CreateChoicePanel();
    private readonly FlowLayoutPanel _levelCreateRequiredList = CreateChoicePanel();
    private readonly Panel _requestHeaderBody = new() { Dock = DockStyle.Fill };
    private readonly Panel _requestLevelBody = new() { Dock = DockStyle.Fill };
    private readonly Panel _responseHeaderBody = new() { Dock = DockStyle.Fill };
    private readonly Panel _responseLevelBody = new() { Dock = DockStyle.Fill };
    private readonly Panel _requiredHeaderBody = new() { Dock = DockStyle.Fill };
    private readonly Panel _requiredLevelBody = new() { Dock = DockStyle.Fill };
    private readonly List<Control> _levelBars = new();
    private ApiPlanHierarchicalWizardSelection? _hierarchicalSelection;
    private string _currentLevelPathKey = string.Empty;
    private bool _syncingLevelUi;

    public PrototypeWizardDialog(KBModel designModel, Transaction transaction, PrototypeWizardContractSnapshot snapshot, PrototypeBusinessComponentSnapshot businessComponentSnapshot, PrototypeWizardPreferences preferences, Action<string> writeBusinessComponentOutput, ExtensionTexts texts)
    {
        _texts = texts ?? throw new ArgumentNullException(nameof(texts));
        _designModel = designModel ?? throw new ArgumentNullException(nameof(designModel));
        _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
        _transactionHasSublevels = transaction.Structure.Root.Levels.Any();
        _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        _businessComponentSnapshot = businessComponentSnapshot ?? throw new ArgumentNullException(nameof(businessComponentSnapshot));
        _preferences = preferences?.Clone() ?? throw new ArgumentNullException(nameof(preferences));
        _writeBusinessComponentOutput = writeBusinessComponentOutput ?? throw new ArgumentNullException(nameof(writeBusinessComponentOutput));

        Text = _texts.WizardTitle;
        // CenterParent com HWND da IDE (não Form) cai no monitor primário.
        StartPosition = FormStartPosition.Manual;
        // 1800 em vez de 1500 (2026-09-14): o resumo e os avisos de escala quebravam linha
        // cedo demais e ficavam ilegíveis. `CenterOnIdeScreen` reduz a janela quando o
        // monitor for menor que isso.
        Width = 1800;
        Height = 1004;
        MinimumSize = new Size(900, 640);
        ShowIcon = false;
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.Sizable;

        ApplyLocalizedText();
        _generationContext = _texts.Translate("Plano da Transaction ainda nao consultado na KB.");
        BuildLayout();
        WirePathSynchronization();
        LoadSnapshot();
        WireGenerationConfirmation();
        WireServiceSelectionRefresh();
        WireBusinessComponentErrorMessageWarning();
        _appliedStages = ReadAppliedStagesAtOpen();
        ApplyWizardPreferences();
        _initialReconstructedValues = ReadReconstructedValues();
        _reconstructedContractConfirm.CheckedChanged += (_, _) => RefreshGenerationPreviewUnlessSuppressed();
        RefreshGenerationPreview(forceRefresh: false);
    }

    public PrototypeWizardFlowSelection? Selection { get; private set; }

    public bool BusinessComponentEnabledDuringWizard => _businessComponentEnabledDuringWizard;

    private void ApplyLocalizedText()
    {
        _securityAuthenticationRadio.Text = _texts.Translate("Authentication");
        _securityAuthorizationRadio.Text = _texts.Translate("Authorization");
        _securityNoneRadio.Text = _texts.Translate("None");
        _includeBcErrorMessagesCheck.Text = _texts.Translate("Incluir mensagens de erro do Business Component no corpo HTTP 422");
        _bcErrorMessagesWarningLabel.Text = _texts.Translate("Com Security Level = None a API e publica: as mensagens de regra de negocio da KB ficam visiveis no JSON de erro.");
        _deleteSecurityWarningLabel.Text = _texts.Translate("Delete com Security Level = None deixa a exclusao publica. Confirme com consciencia.");
        _enableBusinessComponentCheck.Text = _texts.Translate("Habilitar Business Component agora");
        _generateSdtsCheck.Text = _texts.Translate("Confirmar: Criar ou validar estruturas de dados ao concluir");
        _generateProceduresCheck.Text = _texts.Translate("Confirmar: Criar ou validar Procedures ao concluir");
        _generateApiObjectCheck.Text = _texts.Translate("Confirmar: Criar ou validar API Object ao concluir");
        _generateMetadataCheck.Text = _texts.Translate("Confirmar: Gravar metadata da API ao concluir");
        _applyBusinessComponentCheck.Text = _texts.Translate("Completar REST via Business Component ao concluir");
        _applyListCheck.Text = _texts.Translate("Completar listagem ao concluir");
        _includeLevelCheckRequests.Text = _texts.Translate("Incluir este subnível");
        _includeLevelCheckResponse.Text = _texts.Translate("Incluir este subnível");
        _includeLevelCheckRequired.Text = _texts.Translate("Incluir este subnível");
        _listCountCheckRequests.Text = _texts.Translate("Incluir contador no List");
        _listCountCheckResponse.Text = _texts.Translate("Incluir contador no List");
        _listCountCheckRequired.Text = _texts.Translate("Incluir contador no List");
        var depthWarning = _texts.Translate(ApiPlanHierarchicalWizardSelection.DepthWarningText);
        _depthWarningRequests.Text = depthWarning;
        _depthWarningResponse.Text = depthWarning;
        _depthWarningRequired.Text = depthWarning;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.None)
        {
            Selection = null;
            DialogResult = DialogResult.Cancel;
        }

        base.OnFormClosing(e);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        root.Controls.Add(_headerLabel, 0, 0);

        if (_snapshot.ExistingApiContract.Provenance.Imported)
            _tabs.TabPages.Add(CreateReconstructedContractTab());
        _tabs.TabPages.Add(CreateListTab(_texts.Translate("Serviços"), _servicesList, _texts.Translate("Serviços REST. List, Get, Create e Update iniciam habilitados. Delete é opcional e inicia desmarcado.")));
        _tabs.TabPages.Add(CreateRequestTab());
        _tabs.TabPages.Add(CreateResponseTab());
        _tabs.TabPages.Add(CreateFilterTab());
        _tabs.TabPages.Add(CreateListGenerationTab());
        _tabs.TabPages.Add(CreatePathsTab());
        _tabs.TabPages.Add(CreateSecurityTab());
        _tabs.TabPages.Add(CreatePaginationTab());
        _tabs.TabPages.Add(CreateOrderTab());
        _tabs.TabPages.Add(CreateRequiredTab());
        _tabs.TabPages.Add(CreateSdtGenerationTab());
        _tabs.TabPages.Add(CreateProcedureGenerationTab());
        _tabs.TabPages.Add(CreateApiObjectGenerationTab());
        _tabs.TabPages.Add(CreateBusinessComponentTab());
        _tabs.TabPages.Add(CreateMetadataGenerationTab());
        _tabs.TabPages.Add(CreateSummaryTab());
        _tabs.SelectedIndexChanged += (_, _) => HandleSelectedTabChanged();
        RefreshCurrentTabLabel();
        root.Controls.Add(_tabs, 0, 1);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 10, 4, 12),
        };

        var next = CreateButton(_texts.Next);
        _nextButton = next;
        next.Click += (_, _) => AcceptSelection();
        var cancel = CreateButton(_texts.Cancel);
        cancel.Click += (_, _) => CancelWizard();
        var back = CreateButton(_texts.Back);
        _backButton = back;
        back.Click += (_, _) => GoBack();

        buttons.Controls.Add(next);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(back);
        root.Controls.Add(buttons, 0, 2);
        RefreshBackButton();

        AcceptButton = next;
        CancelButton = cancel;
    }

    private void RefreshCurrentTabLabel()
    {
        var selectedPage = _tabs.SelectedTab;
        if (selectedPage is null && _tabs.SelectedIndex >= 0 && _tabs.SelectedIndex < _tabs.TabPages.Count)
        {
            selectedPage = _tabs.TabPages[_tabs.SelectedIndex];
        }

        if (selectedPage is null && _tabs.TabPages.Count > 0)
        {
            selectedPage = _tabs.TabPages[0];
        }

        var tabName = selectedPage?.Text;
        var currentTab = string.IsNullOrWhiteSpace(tabName) ? _texts.Translate("<nenhuma>") : tabName;
        _headerLabel.Text = $"{_texts.Translate("Wizard")}: Module '{_snapshot.ModuleName}' | Transaction '{_snapshot.TransactionName}' | {_generationContext} | {_texts.Translate("Aba atual")}: {currentTab}";
        RefreshBackButton();
    }

    private void RefreshBackButton()
    {
        if (_backButton is null)
        {
            return;
        }

        _backButton.Visible = _tabs.SelectedIndex > 0;
    }
    private static Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(96, 32),
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(6, 4, 0, 8),
        };
    }

    private static FlowLayoutPanel CreateChoicePanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        panel.Resize += (_, _) => ResizeChoicePanelItems(panel);
        return panel;
    }

    private static void AddChoice(FlowLayoutPanel panel, ChoiceItem item, bool selected)
    {
        var check = new CheckBox
        {
            AutoSize = false,
            AutoEllipsis = false,
            CheckAlign = ContentAlignment.TopLeft,
            TextAlign = ContentAlignment.TopLeft,
            Text = item.ToString(),
            Tag = item,
            AutoCheck = item.Enabled,
            Checked = item.Enabled && selected,
            ForeColor = item.Enabled ? SystemColors.ControlText : SystemColors.ControlDarkDark,
            TabStop = item.Enabled,
            Margin = new Padding(0, 2, 0, 2),
        };
        panel.Controls.Add(check);
        ResizeChoice(check, panel);
    }

    private static void ResizeChoicePanelItems(FlowLayoutPanel panel)
    {
        foreach (var check in panel.Controls.OfType<CheckBox>())
        {
            ResizeChoice(check, panel);
        }
    }

    private static void ResizeChoice(CheckBox check, FlowLayoutPanel panel)
    {
        var width = Math.Max(80, panel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
        var textWidth = Math.Max(40, width - 22);
        var measured = TextRenderer.MeasureText(
            check.Text,
            check.Font,
            new Size(textWidth, int.MaxValue),
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        check.Width = width;
        check.Height = Math.Max(22, measured.Height + 8);
    }
    private static TextBox CreateSingleLineTextBox()
    {
        return new TextBox { Dock = DockStyle.Top };
    }

    private static TextBox CreateReadOnlyTextBox()
    {
        return new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
        };
    }

    private static Label CreateWrappingLabel(string text, int minimumHeight = 32, int topPadding = 0, int bottomPadding = 8)
    {
        return new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, minimumHeight),
            Text = text,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(0, topPadding, 0, bottomPadding),
        };
    }

    private static NumericUpDown CreateNumericInput()
    {
        return new NumericUpDown
        {
            Anchor = AnchorStyles.Left,
            Width = 120,
            Minimum = 1,
            Maximum = 100000,
        };
    }

    private static TabPage CreateListTab(string title, Control list, string description)
    {
        var tab = new TabPage(title);
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(description), 0, 0);
        panel.Controls.Add(list, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private static ComboBox CreateLevelComboBox()
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            // DropDownHeight é recalculado em BindLevelSelector / AdjustLevelComboDropDownHeight
            // para aproveitar o espaço vertical do diálogo (ex.: Empresa com 13+ níveis).
            IntegralHeight = false,
        };
    }

    /// <summary>
    /// Expande a lista do seletor de nível até caber todos os itens ou ~55% da altura do diálogo.
    /// </summary>
    private void AdjustLevelComboDropDownHeight(ComboBox selector)
    {
        if (selector is null || selector.Items.Count == 0)
        {
            return;
        }

        var itemHeight = selector.ItemHeight > 0
            ? selector.ItemHeight
            : Math.Max(16, selector.Font.Height + 2);
        var needed = (selector.Items.Count * itemHeight) + 4;
        var maxByDialog = Math.Max(itemHeight * 6, (int)(ClientSize.Height * 0.55));
        selector.DropDownHeight = Math.Min(needed, maxByDialog);
    }

    private static Label CreateDepthWarningLabel()
    {
        return new Label
        {
            AutoSize = true,
            ForeColor = Color.DarkGoldenrod,
            MaximumSize = new Size(1100, 0),
            Padding = new Padding(0, 4, 0, 4),
            Visible = false,
        };
    }

    private Control CreateLevelBar(ComboBox selector, CheckBox includeLevel, CheckBox includeCount, Label warning)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 0, 8),
            Visible = false,
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var row = new TableLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            ColumnCount = 3,
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.Controls.Add(selector, 0, 0);
        row.Controls.Add(includeLevel, 1, 0);
        row.Controls.Add(includeCount, 2, 0);
        panel.Controls.Add(row, 0, 0);
        panel.Controls.Add(warning, 0, 1);
        selector.SelectedIndexChanged += (_, _) => HandleLevelSelectorChanged(selector);
        selector.DropDown += (_, _) => AdjustLevelComboDropDownHeight(selector);
        includeLevel.CheckedChanged += (_, _) => HandleIncludeLevelChanged(includeLevel);
        includeCount.CheckedChanged += (_, _) => HandleIncludeListCountChanged(includeCount);
        _levelBars.Add(panel);
        return panel;
    }

    private TabPage CreateRequestTab()
    {
        var tab = new TabPage(_texts.Translate("Requests"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateLevelBar(_requestLevelSelector, _includeLevelCheckRequests, _listCountCheckRequests, _depthWarningRequests), 0, 0);

        var headerSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        headerSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerSplit.Controls.Add(CreateGroup(_texts.RoleLabel("CreateRequest"), _createFieldsList), 0, 0);
        headerSplit.Controls.Add(CreateGroup(_texts.RoleLabel("UpdateRequest"), _updateFieldsList), 1, 0);
        _requestHeaderBody.Controls.Add(headerSplit);

        var levelSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        levelSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        levelSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        levelSplit.Controls.Add(CreateGroup(_texts.RoleLabel("CreateRequest"), _levelCreateFieldsList), 0, 0);
        levelSplit.Controls.Add(CreateGroup(_texts.RoleLabel("UpdateRequest"), _levelUpdateFieldsList), 1, 0);
        _requestLevelBody.Controls.Add(levelSplit);
        _requestLevelBody.Visible = false;

        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(_requestLevelBody);
        body.Controls.Add(_requestHeaderBody);
        panel.Controls.Add(body, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateResponseTab()
    {
        var tab = new TabPage(_texts.RoleLabel("Response"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateLevelBar(_responseLevelSelector, _includeLevelCheckResponse, _listCountCheckResponse, _depthWarningResponse), 0, 0);
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Campos devolvidos no response principal.")), 0, 1);

        _responseHeaderBody.Controls.Add(_responseFieldsList);
        _responseLevelBody.Controls.Add(_levelResponseFieldsList);
        _responseLevelBody.Visible = false;

        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(_responseLevelBody);
        body.Controls.Add(_responseHeaderBody);
        panel.Controls.Add(body, 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateFilterTab()
    {
        var tab = new TabPage(_texts.Translate("Filtros List"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Filtros candidatos para o serviço List.")), 0, 0);
        panel.Controls.Add(_filtersList, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreatePathsTab()
    {
        var tab = new TabPage(_texts.Translate("Paths"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(0, 0, 0, 10),
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(fields, 0, _texts.Translate("Nome API"), _apiNameText);
        AddField(fields, 1, _texts.Translate("Services base path"), _servicesBasePathText);
        AddField(fields, 2, "RestPath", _restPathText);

        panel.Controls.Add(fields, 0, 0);
        var pathsBody = new Panel { Dock = DockStyle.Fill };
        pathsBody.Controls.Add(CreateGroup(_texts.Translate("Paths dos serviços"), _endpointsText));
        if (_snapshot.ExistingApiContract.ApiGuid.HasValue)
            pathsBody.Controls.Add(new Label { Dock = DockStyle.Top, AutoSize = true,
                Text = TranslateB110("Nome da API existente somente leitura: renomear API gerada não é suportado.") });
        panel.Controls.Add(pathsBody, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateSecurityTab()
    {
        var tab = new TabPage(_texts.Translate("Segurança"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var options = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
        };
        options.Controls.Add(_securityAuthenticationRadio);
        options.Controls.Add(_securityAuthorizationRadio);
        options.Controls.Add(_securityNoneRadio);

        _deleteSecurityCombo.Items.Add(PrototypeWizardPreferences.SecurityLevelAuthentication);
        _deleteSecurityCombo.Items.Add(PrototypeWizardPreferences.SecurityLevelAuthorization);
        _deleteSecurityCombo.Items.Add(PrototypeWizardPreferences.SecurityLevelNone);
        _deleteSecurityCombo.SelectedItem = PrototypeWizardPreferences.SecurityLevelAuthentication;

        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Security Level único aplicado aos serviços gerados no MVP.")), 0, 0);
        panel.Controls.Add(options, 0, 1);
        panel.Controls.Add(CreateWrappingLabel(
            _texts.Translate("Authentication inicia selecionado por segurança. Authorization exige permissões GAM coerentes. None deixa a API pública e exigirá confirmação antes da geração."),
            44,
            12,
            0), 0, 2);
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Security Level do Delete (somente quando o serviço Delete estiver marcado). Pode ser mais restritivo que o dos demais serviços.")), 0, 3);
        panel.Controls.Add(_deleteSecurityCombo, 0, 4);
        panel.Controls.Add(_deleteSecurityWarningLabel, 0, 5);
        panel.Controls.Add(_includeBcErrorMessagesCheck, 0, 6);
        panel.Controls.Add(_bcErrorMessagesWarningLabel, 0, 7);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreatePaginationTab()
    {
        var tab = new TabPage(_texts.Translate("Paginação"));
        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8),
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        AddField(fields, 0, _texts.Translate("Default Page Size"), _defaultPageSize);
        AddField(fields, 1, _texts.Translate("Maximum Page Size"), _maximumPageSize);
        tab.Controls.Add(fields);
        return tab;
    }

    private TabPage CreateOrderTab()
    {
        var tab = new TabPage(_texts.Translate("Ordenação"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Ordenação estática inicial. A chave primária completa é acrescentada como desempate ascendente.")), 0, 0);
        panel.Controls.Add(_staticOrderList, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateRequiredTab()
    {
        var tab = new TabPage(_texts.Translate("Obrigatórios"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateLevelBar(_requiredLevelSelector, _includeLevelCheckRequired, _listCountCheckRequired, _depthWarningRequired), 0, 0);
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0). Chave primária não autonumerada inicia opcional no Create; marque aqui se quiser exigir o valor no payload. Em subnível, a marcação fica só na UI nesta frente: o writer ainda valida Required apenas no cabeçalho."), 64), 0, 1);

        var headerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        headerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        headerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var createGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = $"{_texts.RoleLabel("CreateRequest")} - {_texts.Translate("Obrigatório no payload (editável)")}",
            Padding = new Padding(8),
        };
        createGroup.Controls.Add(_createRequiredList);

        var updateGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = $"{_texts.RoleLabel("UpdateRequest")} - {_texts.Translate("Obrigatório no payload")}",
            Padding = new Padding(8),
        };
        updateGroup.Controls.Add(_updateRequiredText);
        headerPanel.Controls.Add(createGroup, 0, 0);
        headerPanel.Controls.Add(updateGroup, 0, 1);
        _requiredHeaderBody.Controls.Add(headerPanel);

        var levelCreateGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = $"{_texts.RoleLabel("CreateRequest")} - {_texts.Translate("Obrigatório no payload (editável)")}",
            Padding = new Padding(8),
        };
        levelCreateGroup.Controls.Add(_levelCreateRequiredList);
        _requiredLevelBody.Controls.Add(levelCreateGroup);
        _requiredLevelBody.Visible = false;

        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.Add(_requiredLevelBody);
        body.Controls.Add(_requiredHeaderBody);
        panel.Controls.Add(body, 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private string FormatRequiredDecision(PrototypeWizardRequiredFieldDecision item)
    {
        return $"{item.FieldName}: Required={item.IsRequired} | {_texts.Translate(item.Reason)}";
    }

    private TabPage CreateBusinessComponentTab()
    {
        var tab = new TabPage(_texts.Translate("Business Component"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Business Component preserva as regras da Transaction. A confirmação abaixo completa Get, Create e Update nas Procedures já geradas e, se Delete estiver marcado, também o Delete; sincroniza o API Object; não cria novos objetos."), 52), 0, 0);
        panel.Controls.Add(_enableBusinessComponentCheck, 0, 1);
        panel.Controls.Add(_applyBusinessComponentCheck, 0, 2);
        panel.Controls.Add(_businessComponentText, 0, 3);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateSdtGenerationTab()
    {
        var tab = new TabPage(_texts.Translate("SDTs"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Revise os SDTs planejados. A escrita so sera executada ao concluir o wizard se esta confirmacao estiver marcada e o preflight tecnico estiver OK."), 44), 0, 0);
        panel.Controls.Add(_generateSdtsCheck, 0, 1);
        panel.Controls.Add(CreateGroup(_texts.Translate("SDTs planejados"), _sdtGenerationText), 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateProcedureGenerationTab()
    {
        var tab = new TabPage(_texts.Translate("Procedures"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Revise as Procedures planejadas. Esta etapa depende das estruturas de dados ja confirmadas ou reencontraveis na KB ativa."), 44), 0, 0);
        panel.Controls.Add(_generateProceduresCheck, 0, 1);
        panel.Controls.Add(CreateGroup(_texts.Translate("Procedures planejadas"), _procedureGenerationText), 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateApiObjectGenerationTab()
    {
        var tab = new TabPage(_texts.Translate("API Object"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Revise o API Object planejado. Esta etapa depende das estruturas de dados e das Procedures ja confirmadas ou reencontraveis na KB ativa."), 44), 0, 0);
        panel.Controls.Add(_generateApiObjectCheck, 0, 1);
        panel.Controls.Add(CreateGroup(_texts.Translate("API Object planejado"), _apiObjectGenerationText), 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }
    private TabPage CreateMetadataGenerationTab()
    {
        var tab = new TabPage(_texts.Translate("Metadata"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Revise o File JSON de metadata. A gravação depende do API Object próprio já confirmado ou reencontrado."), 44), 0, 0);
        panel.Controls.Add(_generateMetadataCheck, 0, 1);
        panel.Controls.Add(CreateGroup(_texts.Translate("File de metadata planejado"), _metadataGenerationText), 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateListGenerationTab()
    {
        var tab = new TabPage(_texts.Translate("List"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Revise a listagem da API. A conclusão atualiza a Procedure de listagem e sincroniza o API Object com parâmetros de página, filtros e retorno paginado."), 44), 0, 0);
        panel.Controls.Add(_applyListCheck, 0, 1);
        panel.Controls.Add(CreateGroup(_texts.Translate("List planejado"), _listGenerationText), 0, 2);
        tab.Controls.Add(panel);
        return tab;
    }

    private TabPage CreateSummaryTab()
    {
        var tab = new TabPage(_texts.Translate("Resumo"));
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8),
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(CreateWrappingLabel(_texts.Translate("Resumo das decisões acumuladas para montagem do ApiPlan em memória.")), 0, 0);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.Controls.Add(CreateGroup(_texts.Translate("Decisões"), _summaryDecisionText), 0, 0);
        split.Controls.Add(CreateGroup(_texts.Translate("Endpoints e garantias"), _summaryEndpointText), 1, 0);

        panel.Controls.Add(split, 0, 1);
        tab.Controls.Add(panel);
        return tab;
    }

    private static GroupBox CreateGroup(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
        };
        group.Controls.Add(content);
        return group;
    }

    private static void AddField(TableLayoutPanel panel, int row, string label, Control control)
    {
        panel.Controls.Add(new Label { AutoSize = true, Dock = DockStyle.Fill, Text = label, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private void LoadSnapshot()
    {
        foreach (var service in _snapshot.Services)
        {
            AddChoice(_servicesList, new ChoiceItem(service.Name, true, service.Name), service.DefaultSelected);
        }

        foreach (var attribute in _snapshot.Attributes)
        {
            var label = FormatAttribute(attribute);
            AddChoice(_createFieldsList, new ChoiceItem(attribute.Name, attribute.IsPayloadEligible, label, _texts.Translate(attribute.PayloadDisabledReason), _texts.Translate("Bloqueado - Motivo: ")), attribute.DefaultCreateSelected);
            AddChoice(_updateFieldsList, new ChoiceItem(attribute.Name, attribute.IsUpdatePayloadEligible, label, _texts.Translate(attribute.UpdatePayloadDisabledReason), _texts.Translate("Bloqueado - Motivo: ")), attribute.DefaultUpdateSelected);
            AddChoice(_responseFieldsList, new ChoiceItem(attribute.Name, true, label), attribute.DefaultResponseSelected);
            AddChoice(_filtersList, new ChoiceItem(attribute.Name, attribute.IsFilterEligible, FormatFilter(attribute), _texts.Translate(attribute.FilterDisabledReason), _texts.Translate("Bloqueado - Motivo: ")), attribute.DefaultFilterSelected);
        }

        _loadingSnapshot = true;
        var existingApi = _snapshot.ExistingApiContract;
        var apiName = existingApi.ApiName ?? "api" + _snapshot.TransactionName;
        var servicesBasePath = existingApi.ServicesBasePath ?? apiName;
        _apiNameText.Text = apiName;
        if (existingApi.ApiGuid.HasValue)
        {
            _apiNameText.Text = existingApi.ResolvedApiName ?? apiName;
            _apiNameText.ReadOnly = true;
        }
        _servicesBasePathText.Text = servicesBasePath;
        _restPathText.Text = existingApi.RestPath ?? "/" + ToKebabCase(_snapshot.TransactionName);
        _servicesBasePathEditedManually = !string.Equals(apiName, servicesBasePath, StringComparison.Ordinal);
        _loadingSnapshot = false;

        _defaultPageSize.Value = ClampNumeric(_defaultPageSize, existingApi.DefaultPageSize ?? 50);
        _maximumPageSize.Value = ClampNumeric(_maximumPageSize, existingApi.MaximumPageSize ?? 200);
        if (!string.IsNullOrWhiteSpace(existingApi.SecurityLevel))
        {
            ApplySecurityPreference(existingApi.SecurityLevel ?? "Authentication");
        }

        if (existingApi.TryGetService("Delete", out var existingDelete) && !string.IsNullOrWhiteSpace(existingDelete.SecurityLevel))
        {
            _deleteSecurityCombo.SelectedItem = PrototypeWizardPreferences.NormalizeSecurityLevel(existingDelete.SecurityLevel);
            _deleteSecurityEditedManually = true;
        }

        _includeBcErrorMessagesCheck.Checked = existingApi.IncludeBusinessComponentErrorMessages;

        foreach (var item in GetStaticOrder())
        {
            _staticOrderList.Items.Add($"{item.Order}. {item.AttributeName} {item.Direction}");
        }

        RefreshEndpointsText();
        RefreshRequiredText();
        RefreshBusinessComponentText();
        TryLoadHierarchicalSelection();
    }

    private void WireGenerationConfirmation()
    {
        _generateSdtsCheck.CheckedChanged += (_, _) =>
        {
            if (!_generateSdtsCheck.Checked)
            {
                _generateProceduresCheck.Checked = false;
            }

            RefreshGenerationPreviewUnlessSuppressed();
        };
        _generateProceduresCheck.Enabled = false;
        _generateProceduresCheck.CheckedChanged += (_, _) => RefreshGenerationPreviewUnlessSuppressed();
        _generateApiObjectCheck.Enabled = false;
        _generateApiObjectCheck.CheckedChanged += (_, _) => RefreshGenerationPreviewUnlessSuppressed();
        _applyListCheck.Enabled = false;
        _applyListCheck.CheckedChanged += (_, _) =>
        {
            if (!_suppressRetractionPrompt
                && _applyListCheck.Enabled
                && _appliedStages.List == ApiPlanAppliedStage.Applied)
            {
                if (_applyListCheck.Checked)
                {
                    _retractListConfirmed = false;
                }
                else if (!ConfirmRetraction(_texts.Translate("Desmarcar Completar listagem rebaixa a Procedure do List a esqueleto ao concluir: o endpoint List perde filtros, paginação e ordenação. Os objetos continuam na KB. Continuar?")))
                {
                    RestoreChecked(_applyListCheck);
                }
                else
                {
                    _retractListConfirmed = true;
                }
            }

            RefreshGenerationPreviewUnlessSuppressed();
        };
        _generateMetadataCheck.Enabled = false;
        _generateMetadataCheck.CheckedChanged += (_, _) => RefreshGenerationPreviewUnlessSuppressed();
        _enableBusinessComponentCheck.CheckedChanged += (_, _) => RefreshGenerationPreviewUnlessSuppressed();
        _applyBusinessComponentCheck.CheckedChanged += (_, _) =>
        {
            if (!_suppressDeleteBcCoupling
                && !_suppressRetractionPrompt
                && _applyBusinessComponentCheck.Enabled
                && _appliedStages.BusinessComponent == ApiPlanAppliedStage.Applied)
            {
                if (_applyBusinessComponentCheck.Checked)
                {
                    _retractBusinessComponentConfirmed = false;
                }
                else if (!ConfirmRetraction(_appliedStages.DeleteEndpoint
                    ? _texts.Translate("Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. O endpoint Delete também sai, e a Procedure do Delete vira esqueleto. Os objetos continuam na KB. Continuar?")
                    : _texts.Translate("Desmarcar Completar REST via Business Component rebaixa Get, Create e Update a esqueleto ao concluir, e o API Object perde os parâmetros REST. Os objetos continuam na KB. Continuar?")))
                {
                    _suppressDeleteBcCoupling = true;
                    try
                    {
                        RestoreChecked(_applyBusinessComponentCheck);
                    }
                    finally
                    {
                        _suppressDeleteBcCoupling = false;
                    }

                    RefreshGenerationPreviewUnlessSuppressed();
                    return;
                }
                else
                {
                    _retractBusinessComponentConfirmed = true;
                    // Antes de desmarcar o Delete: a troca de serviço refaz o estado das caixas, e
                    // com a memória ainda ligada o BC voltava marcado (smoke de 2026-11-01).
                    _applyBusinessComponentWhenReady = false;
                    if (IsDeleteServiceChecked())
                    {
                        // A confirmação acima já cobre o Delete: sem segundo diálogo.
                        _suppressRetractionPrompt = true;
                        try
                        {
                            UncheckDeleteService();
                        }
                        finally
                        {
                            _suppressRetractionPrompt = false;
                        }

                        _retractDeleteConfirmed = _appliedStages.DeleteEndpoint;
                    }
                }
            }

            if (_applyBusinessComponentCheck.Enabled)
            {
                _applyBusinessComponentWhenReady = _applyBusinessComponentCheck.Checked;
            }

            if (!_suppressDeleteBcCoupling
                && _applyBusinessComponentCheck.Enabled
                && !_applyBusinessComponentCheck.Checked
                && IsDeleteServiceChecked())
            {
                var uncheckDelete = MessageBox.Show(
                    this,
                    _texts.Translate("Delete exige Completar REST via Business Component. Desmarcar essa etapa também desmarca Delete. Continuar?"),
                    Text,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (uncheckDelete == DialogResult.Yes)
                {
                    UncheckDeleteService();
                }
                else
                {
                    _suppressDeleteBcCoupling = true;
                    try
                    {
                        _applyBusinessComponentWhenReady = true;
                        _applyBusinessComponentCheck.Checked = true;
                    }
                    finally
                    {
                        _suppressDeleteBcCoupling = false;
                    }
                }
            }

            RefreshGenerationPreviewUnlessSuppressed();
        };
    }

    private void WireServiceSelectionRefresh()
    {
        foreach (var check in _servicesList.Controls.OfType<CheckBox>())
        {
            check.CheckedChanged += (_, _) =>
            {
                if (check.Tag is ChoiceItem item && string.Equals(item.Value, "Delete", StringComparison.OrdinalIgnoreCase))
                {
                    if (check.Checked)
                    {
                        _deleteDeclinedThisSession = false;
                        _retractDeleteConfirmed = false;
                        RequestApplyBusinessComponentForDelete();
                    }
                    else if (!_suppressRetractionPrompt
                        && _appliedStages.DeleteEndpoint
                        && !_retractDeleteConfirmed
                        && !ConfirmRetraction(_texts.Translate("Desmarcar Delete tira o endpoint Delete do API Object ao concluir, e a Procedure do Delete vira esqueleto. A Procedure continua na KB e na metadata. Continuar?")))
                    {
                        RestoreChecked(check);
                        return;
                    }
                    else
                    {
                        _deleteConfirmedThisSession = false;
                        if (!_suppressRetractionPrompt && _appliedStages.DeleteEndpoint)
                        {
                            _retractDeleteConfirmed = true;
                        }
                    }
                }

                RefreshDeleteSecurityControls();
                RefreshEndpointsText();
                RefreshGenerationPreviewUnlessSuppressed();
            };
        }
    }

    private void ApplyWizardPreferences()
    {
        _suppressGenerationPreviewRefresh = true;
        try
        {
        if (!_snapshot.ExistingApiContract.HasExistingApi)
        {
            ApplyServicePreference("List", _preferences.ListServiceByDefault);
            ApplyServicePreference("Get", _preferences.GetServiceByDefault);
            ApplyServicePreference("Create", _preferences.CreateServiceByDefault);
            ApplyServicePreference("Update", _preferences.UpdateServiceByDefault);
            ApplyServicePreference("Delete", _preferences.DeleteServiceByDefault);
            ApplySecurityPreference(_preferences.SecurityLevelByDefault);
            _defaultPageSize.Value = ClampNumeric(_defaultPageSize, _preferences.DefaultPageSizeByDefault);
            _maximumPageSize.Value = ClampNumeric(_maximumPageSize, _preferences.MaximumPageSizeByDefault);
            _includeBcErrorMessagesCheck.Checked = _preferences.IncludeBusinessComponentErrorMessagesByDefault;
        }
            RefreshEndpointsText();
            RefreshRequiredText();
            if (!_snapshot.ExistingApiContract.HasExistingApi)
            {
                ApplyPreference(_generateSdtsCheck, _preferences.GenerateSdtsByDefault);
                ApplyPreference(_generateProceduresCheck, _preferences.GenerateProceduresByDefault);
                ApplyPreference(_generateApiObjectCheck, _preferences.GenerateApiObjectByDefault);
                _applyBusinessComponentWhenReady = _preferences.ApplyBusinessComponentByDefault;
                ApplyPreference(_applyBusinessComponentCheck, _preferences.ApplyBusinessComponentByDefault);
                ApplyPreference(_applyListCheck, _preferences.ApplyListByDefault);
                ApplyPreference(_generateMetadataCheck, _preferences.GenerateMetadataByDefault);
            }
            else
            {
                // B108: no reencontro as caixas espelham a KB, não o File de preferências. Os
                // objetos existentes ficam marcados (e travados pelo estado de geração); List e
                // BC seguem o que o Source do API Object diz que está aplicado.
                _generateSdtsCheck.Checked = true;
                _generateProceduresCheck.Checked = true;
                _generateApiObjectCheck.Checked = true;
                _generateMetadataCheck.Checked = true;
                var businessComponentApplied = _appliedStages.BusinessComponent == ApiPlanAppliedStage.Applied;
                _applyBusinessComponentWhenReady = businessComponentApplied;
                _suppressRetractionPrompt = true;
                try
                {
                    _applyBusinessComponentCheck.Checked = businessComponentApplied;
                    _applyListCheck.Checked = _appliedStages.List == ApiPlanAppliedStage.Applied;
                }
                finally
                {
                    _suppressRetractionPrompt = false;
                }
            }

            if (IsDeleteServiceChecked())
            {
                RequestApplyBusinessComponentForDelete();
            }
        }
        finally
        {
            _suppressGenerationPreviewRefresh = false;
        }

        RefreshGenerationPreview(forceRefresh: true);
        RefreshDeleteSecurityControls();
    }

    private void ApplyServicePreference(string serviceName, bool preferredChecked)
    {
        foreach (var check in _servicesList.Controls.OfType<CheckBox>())
        {
            if (check.Tag is ChoiceItem item && string.Equals(item.Value, serviceName, StringComparison.OrdinalIgnoreCase) && item.Enabled)
            {
                check.Checked = preferredChecked;
                return;
            }
        }
    }

    private void ApplySecurityPreference(string securityLevel)
    {
        var normalized = PrototypeWizardPreferences.NormalizeSecurityLevel(securityLevel);
        _securityAuthorizationRadio.Checked = string.Equals(normalized, PrototypeWizardPreferences.SecurityLevelAuthorization, StringComparison.Ordinal);
        _securityNoneRadio.Checked = string.Equals(normalized, PrototypeWizardPreferences.SecurityLevelNone, StringComparison.Ordinal);
        _securityAuthenticationRadio.Checked = string.Equals(normalized, PrototypeWizardPreferences.SecurityLevelAuthentication, StringComparison.Ordinal);
        RefreshBusinessComponentErrorMessageWarning();
    }

    private void WireBusinessComponentErrorMessageWarning()
    {
        _includeBcErrorMessagesCheck.CheckedChanged += (_, _) =>
        {
            RefreshBusinessComponentErrorMessageWarning();
            RefreshGenerationPreviewUnlessSuppressed();
        };
        _securityAuthenticationRadio.CheckedChanged += (_, _) =>
        {
            SyncDeleteSecurityFromApiUnlessEdited();
            RefreshBusinessComponentErrorMessageWarning();
            RefreshDeleteSecurityControls();
        };
        _securityAuthorizationRadio.CheckedChanged += (_, _) =>
        {
            SyncDeleteSecurityFromApiUnlessEdited();
            RefreshBusinessComponentErrorMessageWarning();
            RefreshDeleteSecurityControls();
        };
        _securityNoneRadio.CheckedChanged += (_, _) =>
        {
            SyncDeleteSecurityFromApiUnlessEdited();
            RefreshBusinessComponentErrorMessageWarning();
            RefreshDeleteSecurityControls();
        };
        _deleteSecurityCombo.SelectedIndexChanged += (_, _) =>
        {
            if (IsDeleteServiceChecked())
            {
                _deleteSecurityEditedManually = true;
            }

            RefreshDeleteSecurityControls();
            RefreshGenerationPreviewUnlessSuppressed();
        };
        RefreshBusinessComponentErrorMessageWarning();
        RefreshDeleteSecurityControls();
    }

    private void SyncDeleteSecurityFromApiUnlessEdited()
    {
        if (_deleteSecurityEditedManually || !IsDeleteServiceChecked())
        {
            return;
        }

        _deleteSecurityCombo.SelectedItem = GetSelectedSecurityLevel();
    }

    private bool IsDeleteServiceChecked()
    {
        return GetCheckedValues(_servicesList).Any(name => string.Equals(name, "Delete", StringComparison.OrdinalIgnoreCase));
    }

    private void UncheckDeleteService()
    {
        foreach (var check in _servicesList.Controls.OfType<CheckBox>())
        {
            if (check.Tag is ChoiceItem item
                && string.Equals(item.Value, "Delete", StringComparison.OrdinalIgnoreCase)
                && check.Checked)
            {
                check.Checked = false;
                return;
            }
        }
    }

    private void RequestApplyBusinessComponentForDelete()
    {
        _applyBusinessComponentWhenReady = true;
        if (_applyBusinessComponentCheck.Enabled && !_applyBusinessComponentCheck.Checked)
        {
            _suppressDeleteBcCoupling = true;
            try
            {
                _applyBusinessComponentCheck.Checked = true;
            }
            finally
            {
                _suppressDeleteBcCoupling = false;
            }
        }
    }

    private void RefreshDeleteSecurityControls()
    {
        var deleteSelected = IsDeleteServiceChecked();
        _deleteSecurityCombo.Enabled = deleteSelected;
        if (!deleteSelected)
        {
            _deleteSecurityWarningLabel.Visible = false;
            if (!_deleteSecurityEditedManually)
            {
                _deleteSecurityCombo.SelectedItem = GetSelectedSecurityLevel();
            }

            return;
        }

        if (_deleteSecurityCombo.SelectedItem is null)
        {
            _deleteSecurityCombo.SelectedItem = GetSelectedSecurityLevel();
        }

        _deleteSecurityWarningLabel.Visible = string.Equals(
            GetSelectedDeleteSecurityLevel(),
            PrototypeWizardPreferences.SecurityLevelNone,
            StringComparison.Ordinal);
    }

    private string GetSelectedDeleteSecurityLevel()
    {
        return PrototypeWizardPreferences.NormalizeSecurityLevel(_deleteSecurityCombo.SelectedItem as string ?? GetSelectedSecurityLevel());
    }

    private bool ConfirmDeleteServiceIfSelected(IReadOnlyList<string> selectedServices)
    {
        var deleteSelected = selectedServices.Any(name => string.Equals(name, "Delete", StringComparison.OrdinalIgnoreCase));
        if (!deleteSelected)
        {
            return true;
        }

        if (_snapshot.ExistingApiContract.TryGetServiceSelection("Delete", out var existingDeleteSelected) && existingDeleteSelected)
        {
            _deleteConfirmedThisSession = true;
        }

        if (_deleteConfirmedThisSession)
        {
            return true;
        }

        var message = _texts.Translate("Marcar Delete gera exclusao de registro via Business Component. Apagar o cabecalho apaga as linhas filhas na mesma transacao atomica. Continuar?")
            + Environment.NewLine + Environment.NewLine
            + _texts.Translate("Delete exige Completar REST via Business Component no mesmo Apply.");
        if (string.Equals(GetSelectedDeleteSecurityLevel(), PrototypeWizardPreferences.SecurityLevelNone, StringComparison.Ordinal))
        {
            message += Environment.NewLine + Environment.NewLine + _texts.Translate("Delete com Security Level = None deixa a exclusao publica.");
        }

        var answer = MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            _deleteDeclinedThisSession = true;
            UncheckDeleteService();
            return true;
        }

        _deleteDeclinedThisSession = false;
        _deleteConfirmedThisSession = true;
        return true;
    }

    private void RefreshBusinessComponentErrorMessageWarning()
    {
        _bcErrorMessagesWarningLabel.Visible = _includeBcErrorMessagesCheck.Checked
            && string.Equals(GetSelectedSecurityLevel(), PrototypeWizardPreferences.SecurityLevelNone, StringComparison.Ordinal);
    }

    private static decimal ClampNumeric(NumericUpDown input, int value)
    {
        return Math.Max(input.Minimum, Math.Min(input.Maximum, value));
    }

    /// <summary>B108, seção 2.4: Sim / Não, com Não como padrão visível.</summary>
    private bool ConfirmRetraction(string message)
    {
        return ExtensionRecoveryDialog.Confirm(this, _texts, Text, message);
    }

    private void RestoreChecked(CheckBox checkBox)
    {
        _suppressRetractionPrompt = true;
        try
        {
            checkBox.Checked = true;
        }
        finally
        {
            _suppressRetractionPrompt = false;
        }
    }

    /// <summary>
    /// B108: só vira intenção o que foi confirmado e continua desmarcado no momento de concluir.
    /// </summary>
    private ApiPlanRetraction CreateRetraction(bool applyBusinessComponent, IReadOnlyList<string> selectedServices)
    {
        var deleteSelected = selectedServices.Any(name => string.Equals(name, "Delete", StringComparison.OrdinalIgnoreCase));
        return new ApiPlanRetraction(
            _retractBusinessComponentConfirmed && !applyBusinessComponent && _appliedStages.BusinessComponent == ApiPlanAppliedStage.Applied,
            _retractListConfirmed && !_applyListCheck.Checked && _appliedStages.List == ApiPlanAppliedStage.Applied,
            _retractDeleteConfirmed && !deleteSelected && _appliedStages.DeleteEndpoint);
    }

    private static void ApplyPreference(CheckBox checkBox, bool preferredChecked)
    {
        if (preferredChecked)
        {
            checkBox.Checked = true;
        }
    }

    private void WirePathSynchronization()
    {
        _apiNameText.TextChanged += (_, _) =>
        {
            if (!_loadingSnapshot && !_servicesBasePathEditedManually)
            {
                _servicesBasePathText.Text = _apiNameText.Text;
            }
        };

        _servicesBasePathText.TextChanged += (_, _) =>
        {
            if (!_loadingSnapshot && !string.Equals(_servicesBasePathText.Text, _apiNameText.Text, StringComparison.Ordinal))
            {
                _servicesBasePathEditedManually = true;
            }
        };
    }

    private void TryLoadHierarchicalSelection()
    {
        try
        {
            var snapshot = TransactionStructureReader.Read(_transaction);
            if (snapshot.RootLevel.ChildLevels.Count == 0)
            {
                return;
            }

            _hierarchicalSelection = ApiPlanHierarchicalWizardSelection.CreateDefault(snapshot.RootLevel);
            var persistedRoot = _snapshot.ExistingApiContract.PersistedHierarchicalRoot;
            if (persistedRoot is not null)
            {
                _hierarchicalSelection.ApplyPersistedPrune(persistedRoot);
            }
            foreach (var bar in _levelBars)
            {
                bar.Visible = true;
            }

            _syncingLevelUi = true;
            try
            {
                BindLevelSelector(_requestLevelSelector);
                BindLevelSelector(_responseLevelSelector);
                BindLevelSelector(_requiredLevelSelector);
            }
            finally
            {
                _syncingLevelUi = false;
            }

            SelectLevel(_hierarchicalSelection.RootPathKey);
        }
        catch (Exception ex)
        {
            _hierarchicalSelection = null;
            foreach (var bar in _levelBars)
            {
                bar.Visible = false;
            }

            var detail = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
            var message =
                "[Genexus Open API Builder][Wizard] Falha ao ler a estrutura hierárquica da Transaction '" +
                _transaction.Name +
                "'. O Wizard segue no caminho de nível único (sem subníveis). Detalhe: " +
                detail;
            _writeBusinessComponentOutput(message);
            MessageBox.Show(
                this,
                _texts.Translate(
                    "Não foi possível ler os subníveis desta Transaction. O Wizard continua só com o cabeçalho. Detalhe: ") +
                detail,
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void BindLevelSelector(ComboBox selector)
    {
        selector.Items.Clear();
        if (_hierarchicalSelection is null)
        {
            return;
        }

        foreach (var option in _hierarchicalSelection.Options)
        {
            selector.Items.Add(option);
        }

        AdjustLevelComboDropDownHeight(selector);
    }

    private void HandleLevelSelectorChanged(ComboBox sender)
    {
        if (_syncingLevelUi ||
            _hierarchicalSelection is null ||
            sender.SelectedItem is not ApiPlanHierarchicalWizardSelection.LevelNode node)
        {
            return;
        }

        FlushCurrentSublevelFromUi();
        SelectLevel(node.PathKey);
        RefreshGenerationPreviewUnlessSuppressed();
    }

    private void HandleIncludeLevelChanged(CheckBox sender)
    {
        if (_syncingLevelUi || _hierarchicalSelection is null || string.IsNullOrEmpty(_currentLevelPathKey))
        {
            return;
        }

        FlushCurrentSublevelFromUi();
        _hierarchicalSelection.SetLevelIncluded(_currentLevelPathKey, sender.Checked);
        _syncingLevelUi = true;
        try
        {
            _includeLevelCheckRequests.Checked = sender.Checked;
            _includeLevelCheckResponse.Checked = sender.Checked;
            _includeLevelCheckRequired.Checked = sender.Checked;
        }
        finally
        {
            _syncingLevelUi = false;
        }

        SelectLevel(_currentLevelPathKey);
        RefreshGenerationPreviewUnlessSuppressed();
    }

    private void HandleIncludeListCountChanged(CheckBox sender)
    {
        if (_syncingLevelUi || _hierarchicalSelection is null || string.IsNullOrEmpty(_currentLevelPathKey))
        {
            return;
        }

        _hierarchicalSelection.SetIncludeListCount(_currentLevelPathKey, sender.Checked);
        _syncingLevelUi = true;
        try
        {
            _listCountCheckRequests.Checked = sender.Checked;
            _listCountCheckResponse.Checked = sender.Checked;
            _listCountCheckRequired.Checked = sender.Checked;
        }
        finally
        {
            _syncingLevelUi = false;
        }

        RefreshGenerationPreviewUnlessSuppressed();
    }

    private void FlushCurrentSublevelFromUi()
    {
        if (_hierarchicalSelection is null || string.IsNullOrEmpty(_currentLevelPathKey))
        {
            return;
        }

        var node = _hierarchicalSelection.GetNode(_currentLevelPathKey);
        if (node.IsRoot)
        {
            return;
        }

        _hierarchicalSelection.ReplaceSelectedFields(_currentLevelPathKey, "CreateRequest", GetCheckedValues(_levelCreateFieldsList));
        _hierarchicalSelection.ReplaceSelectedFields(_currentLevelPathKey, "UpdateRequest", GetCheckedValues(_levelUpdateFieldsList));
        _hierarchicalSelection.ReplaceSelectedFields(_currentLevelPathKey, "Response", GetCheckedValues(_levelResponseFieldsList));
        if (node.CanIncludeListCount)
        {
            _hierarchicalSelection.SetIncludeListCount(_currentLevelPathKey, _listCountCheckRequests.Checked);
        }
    }

    private void SelectLevel(string pathKey)
    {
        if (_hierarchicalSelection is null)
        {
            return;
        }

        _currentLevelPathKey = pathKey;
        var node = _hierarchicalSelection.GetNode(pathKey);
        var included = _hierarchicalSelection.IsLevelIncluded(pathKey);
        var showHeader = node.IsRoot;
        _syncingLevelUi = true;
        try
        {
            SyncSelector(_requestLevelSelector, pathKey);
            SyncSelector(_responseLevelSelector, pathKey);
            SyncSelector(_requiredLevelSelector, pathKey);
            _includeLevelCheckRequests.Visible = !showHeader;
            _includeLevelCheckResponse.Visible = !showHeader;
            _includeLevelCheckRequired.Visible = !showHeader;
            _includeLevelCheckRequests.Checked = included;
            _includeLevelCheckResponse.Checked = included;
            _includeLevelCheckRequired.Checked = included;
            _listCountCheckRequests.Visible = node.CanIncludeListCount;
            _listCountCheckResponse.Visible = node.CanIncludeListCount;
            _listCountCheckRequired.Visible = node.CanIncludeListCount;
            if (node.CanIncludeListCount)
            {
                var includeCount = _hierarchicalSelection.GetIncludeListCount(pathKey);
                _listCountCheckRequests.Checked = includeCount;
                _listCountCheckResponse.Checked = includeCount;
                _listCountCheckRequired.Checked = includeCount;
            }

            var warn = _hierarchicalSelection.WarnUnvalidatedDepth;
            _depthWarningRequests.Visible = warn;
            _depthWarningResponse.Visible = warn;
            _depthWarningRequired.Visible = warn;
            _requestHeaderBody.Visible = showHeader;
            _requestLevelBody.Visible = !showHeader;
            _responseHeaderBody.Visible = showHeader;
            _responseLevelBody.Visible = !showHeader;
            _requiredHeaderBody.Visible = showHeader;
            _requiredLevelBody.Visible = !showHeader;
        }
        finally
        {
            _syncingLevelUi = false;
        }

        if (!showHeader)
        {
            PopulateLevelFieldLists(node, included);
            RefreshLevelRequiredText();
        }
    }

    private static void SyncSelector(ComboBox selector, string pathKey)
    {
        for (var index = 0; index < selector.Items.Count; index++)
        {
            if (selector.Items[index] is ApiPlanHierarchicalWizardSelection.LevelNode node &&
                string.Equals(node.PathKey, pathKey, StringComparison.Ordinal))
            {
                selector.SelectedIndex = index;
                return;
            }
        }
    }

    private void PopulateLevelFieldLists(ApiPlanHierarchicalWizardSelection.LevelNode node, bool included)
    {
        var selection = _hierarchicalSelection;
        if (selection is null)
        {
            return;
        }

        _levelCreateFieldsList.SuspendLayout();
        _levelUpdateFieldsList.SuspendLayout();
        _levelResponseFieldsList.SuspendLayout();
        _levelCreateFieldsList.Controls.Clear();
        _levelUpdateFieldsList.Controls.Clear();
        _levelResponseFieldsList.Controls.Clear();
        foreach (var field in node.Level.Fields)
        {
            var label = FormatLevelField(field);
            var createReason = ApiPlanHierarchicalWizardSelection.FieldDisabledReason(field, "CreateRequest");
            var updateReason = ApiPlanHierarchicalWizardSelection.FieldDisabledReason(field, "UpdateRequest");
            var createEnabled = included && createReason is null;
            var updateEnabled = included && updateReason is null;
            AddChoice(
                _levelCreateFieldsList,
                new ChoiceItem(field.Name, createEnabled, label, createReason is null ? null : _texts.Translate(createReason), _texts.Translate("Bloqueado - Motivo: ")),
                included && selection.IsFieldSelected(node.PathKey, "CreateRequest", field.Name) && createReason is null);
            AddChoice(
                _levelUpdateFieldsList,
                new ChoiceItem(field.Name, updateEnabled, label, updateReason is null ? null : _texts.Translate(updateReason), _texts.Translate("Bloqueado - Motivo: ")),
                included && selection.IsFieldSelected(node.PathKey, "UpdateRequest", field.Name) && updateReason is null);
            AddChoice(
                _levelResponseFieldsList,
                new ChoiceItem(field.Name, included, label),
                included && selection.IsFieldSelected(node.PathKey, "Response", field.Name));
        }

        _levelCreateFieldsList.ResumeLayout();
        _levelUpdateFieldsList.ResumeLayout();
        _levelResponseFieldsList.ResumeLayout();
    }

    private void RefreshLevelRequiredText()
    {
        if (_hierarchicalSelection is null || string.IsNullOrEmpty(_currentLevelPathKey))
        {
            return;
        }

        var node = _hierarchicalSelection.GetNode(_currentLevelPathKey);
        if (node.IsRoot)
        {
            return;
        }

        _levelCreateRequiredList.SuspendLayout();
        _levelCreateRequiredList.Controls.Clear();
        foreach (var fieldName in _hierarchicalSelection.GetSelectedFields(_currentLevelPathKey, "CreateRequest"))
        {
            AddChoice(_levelCreateRequiredList, new ChoiceItem(fieldName, true, fieldName), false);
        }

        _levelCreateRequiredList.ResumeLayout();
    }

    private string FormatLevelField(ApiPlanLevelField field)
    {
        var markers = new List<string>();
        if (field.IsPrimaryKey)
        {
            markers.Add("PK");
        }

        if (field.IsFormula)
        {
            markers.Add(_texts.Translate("Fórmula"));
        }

        if (field.IsNoAccept)
        {
            markers.Add("NoAccept");
        }

        if (field.IsAutonumber)
        {
            markers.Add("Autonumber");
        }

        var suffix = markers.Count == 0 ? string.Empty : " [" + string.Join(", ", markers) + "]";
        return $"{field.Name} ({field.DataType}, {field.Length}.{field.Decimals}){suffix}";
    }

    private string FormatHierarchicalSummary()
    {
        if (_hierarchicalSelection is null || !_hierarchicalSelection.HasSublevels)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        builder.Append(Environment.NewLine);
        builder.Append(_texts.Translate("Subníveis selecionados"));
        builder.Append(": ");
        builder.Append(_hierarchicalSelection.CountSelectedSublevels());
        builder.Append(Environment.NewLine);
        if (_cachedGenerationState is not null)
        {
            builder.Append(_texts.Translate("SDTs planejados"));
            builder.Append(": ");
            builder.Append(_cachedGenerationState.Sdts.Detail);
            builder.Append(Environment.NewLine);
        }

        if (_hierarchicalSelection.WarnUnvalidatedDepth)
        {
            builder.Append(_texts.Translate(ApiPlanHierarchicalWizardSelection.DepthWarningText));
            builder.Append(Environment.NewLine);
        }

        return builder.ToString().TrimEnd();
    }

    private string FormatHierarchicalGuarantee()
    {
        return string.Empty;
    }

    private string FormatAttribute(PrototypeWizardAttributeDecision attribute)
    {
        var markers = new List<string>();
        if (attribute.IsPrimaryKey)
        {
            markers.Add("PK");
        }

        if (attribute.IsDescription)
        {
            markers.Add(_texts.Translate("Description"));
        }

        if (attribute.IsSensitive)
        {
            markers.Add(_texts.Translate("Sensível"));
        }

        if (attribute.IsFormula)
        {
            markers.Add(_texts.Translate("Fórmula"));
        }

        if (attribute.IsNoAccept)
        {
            markers.Add("NoAccept");
        }

        if (attribute.IsAudit)
        {
            markers.Add(_texts.Translate("Auditoria"));
        }

        var suffix = markers.Count == 0 ? string.Empty : " [" + string.Join(", ", markers) + "]";
        return $"{attribute.Name} ({attribute.DataType}, {attribute.Length}.{attribute.Decimals}){suffix}";
    }

    private string FormatFilter(PrototypeWizardAttributeDecision attribute)
    {
        var baseText = FormatAttribute(attribute);
        if (!attribute.IsFilterEligible)
        {
            return baseText;
        }

        var options = new List<string> { _texts.Translate(attribute.FilterOperator) };
        if (attribute.UsesPeriod)
        {
            options.Add(_texts.Translate("Período"));
        }

        if (attribute.UsesRange)
        {
            options.Add(_texts.Translate("Intervalo"));
        }

        return baseText + " -> " + string.Join(" / ", options);
    }

    private void AcceptSelection()
    {
        if (_showingSummary)
        {
            if (!CompletePendingExplicitActions())
            {
                return;
            }

            if (!TryCreateSelection())
            {
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        if (_tabs.SelectedTab?.Text == _texts.Translate("Paths"))
        {
            RefreshEndpointsText();
        }

        if (_tabs.SelectedTab?.Text == _texts.Translate("Obrigatórios"))
        {
            RefreshRequiredText();
        }

        // Preview de geracao: so na troca de aba (HandleSelectedTabChanged) ou ao montar o Resumo.
        // Evita ReadGenerationState duplicado no Próximo entre abas SDTs..Metadata.

        if (_tabs.SelectedTab?.Text == _texts.Translate("Business Component") &&
            !CompletePendingExplicitActions())
        {
            return;
        }

        if (_tabs.SelectedIndex < _tabs.TabPages.Count - 2)
        {
            _tabs.SelectedIndex++;
            if (_tabs.SelectedTab?.Text == _texts.Translate("Obrigatórios"))
            {
                RefreshRequiredText();
            }

            return;
        }

        // Ultimo "Próximo" antes do Resumo (ex.: saindo de Metadata sem clicar na aba):
        // força preview fresco — mesmo contrato do clique direto em Resumo.
        RefreshGenerationPreview(forceRefresh: true);
        if (!CompletePendingExplicitActions() || !TryCreateSelection())
        {
            return;
        }

        ShowSummary();
    }

    private void HandleSelectedTabChanged()
    {
        if (_suppressTabChanged)
        {
            RefreshCurrentTabLabel();
            return;
        }

        var tabName = _tabs.SelectedTab?.Text ?? "<null>";
        if (string.Equals(tabName, _texts.Translate("Resumo"), StringComparison.Ordinal))
        {
            // Clique direto (ou navegacao) em Resumo: sempre recalcula estado de geracao
            // e monta o resumo com as selecoes atuais, sem exigir percorrer aba a aba.
            RefreshGenerationPreview(forceRefresh: true);
            if (!_showingSummary && CompletePendingExplicitActions() && TryCreateSelection())
            {
                ShowSummary();
            }
            else if (!_showingSummary)
            {
                RestoreWorkingTabAfterRejectedSummary();
            }

            RefreshCurrentTabLabel();
            return;
        }

        _lastWorkingTabIndex = _tabs.SelectedIndex;

        if (ShouldRefreshGenerationPreviewOnTab(tabName))
        {
            RefreshGenerationPreview(forceRefresh: false);
        }

        if (string.Equals(tabName, _texts.Translate("Obrigatórios"), StringComparison.Ordinal))
        {
            if (_hierarchicalSelection is not null &&
                !string.IsNullOrEmpty(_currentLevelPathKey) &&
                !_hierarchicalSelection.GetNode(_currentLevelPathKey).IsRoot)
            {
                RefreshLevelRequiredText();
            }
            else
            {
                RefreshRequiredText();
            }
        }

        if (_showingSummary)
        {
            _showingSummary = false;
            if (_nextButton is not null)
            {
                _nextButton.Text = _texts.Next;
            }
        }

        RefreshCurrentTabLabel();
    }

    private void RestoreWorkingTabAfterRejectedSummary()
    {
        var lastWorking = Math.Max(0, _tabs.TabPages.Count - 2);
        var target = _lastWorkingTabIndex;
        if (target < 0 || target > lastWorking)
        {
            target = lastWorking;
        }

        _showingSummary = false;
        _summaryDecisionText.Text = string.Empty;
        _summaryEndpointText.Text = string.Empty;
        if (_nextButton is not null)
        {
            _nextButton.Text = _texts.Next;
        }

        if (target == _tabs.SelectedIndex)
        {
            return;
        }

        _suppressTabChanged = true;
        try
        {
            _tabs.SelectedIndex = target;
        }
        finally
        {
            _suppressTabChanged = false;
        }
    }

    private bool ShouldRefreshGenerationPreviewOnTab(string tabName)
    {
        return string.Equals(tabName, _texts.Translate("SDTs"), StringComparison.Ordinal)
            || string.Equals(tabName, _texts.Translate("Procedures"), StringComparison.Ordinal)
            || string.Equals(tabName, _texts.Translate("API Object"), StringComparison.Ordinal)
            || string.Equals(tabName, _texts.Translate("Business Component"), StringComparison.Ordinal)
            || string.Equals(tabName, _texts.Translate("List"), StringComparison.Ordinal)
            || string.Equals(tabName, _texts.Translate("Metadata"), StringComparison.Ordinal)
            || string.Equals(tabName, TranslateB110("Contrato reconstruído"), StringComparison.Ordinal);
    }

    private bool CompletePendingExplicitActions()
    {
        if (PrototypeWizardBusinessComponentNavigationPolicy.ShouldRequestEnableBeforeLeavingWizard(IsBusinessComponentReady(), _enableBusinessComponentCheck.Checked))
        {
            if (!EnsureBusinessComponentReady())
            {
                return false;
            }

            RefreshGenerationPreview(forceRefresh: true);
        }

        return true;
    }

    private string GetSelectedSecurityLevel()
    {
        if (_securityAuthorizationRadio.Checked)
        {
            return "Authorization";
        }

        return _securityNoneRadio.Checked ? "None" : "Authentication";
    }
    private bool TryCreateSelection()
    {
        FlushCurrentSublevelFromUi();
        var selectedServices = GetCheckedValues(_servicesList);
        if (selectedServices.Count == 0)
        {
            MessageBox.Show(this, _texts.Translate("Selecione ao menos um serviço."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        var apiName = _apiNameText.Text.Trim();
        var servicesBasePath = _servicesBasePathText.Text.Trim();
        var restPath = _restPathText.Text.Trim();
        if (apiName.Length == 0 || servicesBasePath.Length == 0 || restPath.Length == 0)
        {
            MessageBox.Show(this, _texts.Translate("Informe Nome API, Services base path e RestPath."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (!restPath.StartsWith("/", StringComparison.Ordinal))
        {
            MessageBox.Show(this, _texts.Translate("RestPath deve iniciar com '/'."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (_defaultPageSize.Value > _maximumPageSize.Value)
        {
            MessageBox.Show(this, _texts.Translate("Default Page Size deve ser menor ou igual a Maximum Page Size."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (!ConfirmDeleteServiceIfSelected(selectedServices))
        {
            return false;
        }

        selectedServices = GetCheckedValues(_servicesList);
        var applyBusinessComponent = _applyBusinessComponentCheck.Checked && IsBusinessComponentReady();
        if (!PrototypeWizardBusinessComponentNavigationPolicy.IsDeleteAllowed(selectedServices, applyBusinessComponent))
        {
            MessageBox.Show(
                this,
                _texts.Translate(PrototypeWizardBusinessComponentNavigationPolicy.DeleteRequiresBusinessComponentRefusal),
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        var contractSelection = new PrototypeWizardContractSelection(
            _snapshot.TransactionName,
            selectedServices,
            GetCheckedValues(_createFieldsList),
            GetCheckedValues(_updateFieldsList),
            GetCheckedValues(_responseFieldsList),
            GetCheckedValues(_filtersList));
        var reviewSelection = new PrototypeWizardReviewSelection(
            _snapshot.TransactionName,
            apiName,
            servicesBasePath,
            restPath,
            GetSelectedSecurityLevel(),
            (int)_defaultPageSize.Value,
            (int)_maximumPageSize.Value,
            GetStaticOrder(),
            _includeBcErrorMessagesCheck.Checked,
            GetSelectedDeleteSecurityLevel());
        Selection = new PrototypeWizardFlowSelection(
            contractSelection,
            reviewSelection,
            GetRequiredDecisions(contractSelection),
            CreateBusinessComponentSelection(),
            _generateSdtsCheck.Checked,
            _generateProceduresCheck.Checked,
            _generateApiObjectCheck.Checked,
            _generateMetadataCheck.Checked,
            _applyListCheck.Checked,
            applyBusinessComponent,
            _hierarchicalSelection,
            _reconstructedContractConfirm.Checked
                ? new ReconstructedContractAcknowledgement(_snapshot.ExistingApiContract.Provenance.ReconstructedSections,
                    GetEditedReconstructedSections()) : null,
            CreateRetraction(applyBusinessComponent, selectedServices));
        return true;
    }
    private void ShowSummary()
    {
        if (Selection is null)
        {
            return;
        }
        var contract = Selection.ContractSelection;
        var review = Selection.ReviewSelection;
        var createRequired = Selection.RequiredFields.Count(item => item.RequestName == "CreateRequest" && item.IsRequired);
        var updateRequired = Selection.RequiredFields.Count(item => item.RequestName == "UpdateRequest" && item.IsRequired);
        var businessComponent = Selection.BusinessComponentSelection;
        var createBlocked = CountBlocked(_createFieldsList);
        var updateBlocked = CountBlocked(_updateFieldsList);
        var filterBlocked = CountBlocked(_filtersList);
        var deleteSelected = contract.SelectedServices.Any(name => string.Equals(name, "Delete", StringComparison.OrdinalIgnoreCase));
        var deleteSecurityLine = deleteSelected
            ? $"{_texts.Translate("Security Level do Delete")}: {(review.DeleteSecurityLevel ?? review.SecurityLevel)}{Environment.NewLine}"
            : string.Empty;
        var deleteWithdrawalNotice = FormatDeleteWithdrawalNotice();
        var scaleWarning = FormatScaleWarning();
        _summaryDecisionText.Text =
            scaleWarning +
            deleteWithdrawalNotice +
            FormatRetractionNotice(Selection.Retraction) +
            $"Transaction: {contract.TransactionName}{Environment.NewLine}" +
            $"{_texts.Translate("Serviços")}: {string.Join(", ", contract.SelectedServices)}{Environment.NewLine}" +
            $"{_texts.RoleLabel("CreateRequest")}: {contract.CreateFields.Count} {_texts.Translate("campo(s)")}, {createRequired} {_texts.Translate("obrigatório(s) no payload")}{Environment.NewLine}" +
            $"{_texts.RoleLabel("UpdateRequest")}: {contract.UpdateFields.Count} {_texts.Translate("campo(s)")}, {updateRequired} {_texts.Translate("obrigatório(s) no payload")}{Environment.NewLine}" +
            $"Required: {_texts.Translate("obrigatório no payload; 400 quando ausente ou com o valor default do tipo (vazio, false ou 0)")}{Environment.NewLine}" +
            $"{_texts.RoleLabel("Response")}: {contract.ResponseFields.Count} {_texts.Translate("campo(s)")}{Environment.NewLine}" +
            $"{_texts.RoleLabel("ListFilters")}: {contract.ListFilters.Count} {_texts.Translate("filtro(s)")}{Environment.NewLine}" +
            $"ApiName: {review.ApiName}{Environment.NewLine}" +
            $"Services base path: {review.ServicesBasePath}{Environment.NewLine}" +
            $"RestPath: {review.RestPath}{Environment.NewLine}" +
            $"{_texts.Translate("Security Level")}: {review.SecurityLevel}{Environment.NewLine}" +
            deleteSecurityLine +
            $"{_texts.Translate("Incluir mensagens de erro do Business Component no corpo HTTP 422")}: {review.IncludeBusinessComponentErrorMessages}{Environment.NewLine}" +
            $"{_texts.Translate("Paginação")}: Default={review.DefaultPageSize}, Maximum={review.MaximumPageSize}{Environment.NewLine}" +
            $"{_texts.Translate("Ordenação")}: {string.Join(", ", review.StaticOrder.Select(item => item.AttributeName + " " + item.Direction))}{Environment.NewLine}" +
            $"{_texts.Translate("Campos bloqueados visíveis")}: CreateRequest={createBlocked}, UpdateRequest={updateBlocked}, ListFilters={filterBlocked}{Environment.NewLine}" +
            $"Business Component: IsBusinessComponent={businessComponent.IsBusinessComponent}, Status='{_texts.Translate(businessComponent.Status)}', EnabledDuringWizard={businessComponent.EnabledDuringWizard}{Environment.NewLine}" +
            $"{_texts.Translate("Criar ou validar estruturas de dados")}: {Selection.GenerateSdts}{Environment.NewLine}" +
            $"{_texts.Translate("Criar ou validar Procedures")}: {Selection.GenerateProcedures}{Environment.NewLine}" +
            $"{_texts.Translate("Criar ou validar API Object")}: {Selection.GenerateApiObject}{Environment.NewLine}" +
            $"{_texts.Translate("Completar listagem")}: {Selection.ApplyList}{Environment.NewLine}" +
            $"{_texts.Translate("Gravar metadata da API")}: {Selection.GenerateMetadata}{Environment.NewLine}" +
            $"{_texts.Translate("Completar REST via Business Component")}: {Selection.ApplyBusinessComponent}{Environment.NewLine}" +
            $"{_texts.Translate("Estado da geracao")}: {_generationContext}" +
            FormatHierarchicalSummary();
        _summaryEndpointText.Text =
            scaleWarning +
            deleteWithdrawalNotice +
            FormatEndpoints(review.RestPath, contract.SelectedServices) + Environment.NewLine + Environment.NewLine +
            _texts.Translate("Campos bloqueados ficam visíveis com motivo no fluxo do wizard.") + Environment.NewLine +
            _texts.Translate("Required marca membro obrigatório no payload: Create/Update respondem 400 quando ele chega ausente ou com o valor default do tipo (vazio, false ou 0).") + Environment.NewLine +
            _texts.Translate("ApiPlan sera montado em memoria ao concluir o wizard.") + Environment.NewLine +
            _texts.Translate("Estruturas de dados, Procedures, API Object, listagem e metadata so serao escritos se as respectivas abas estiverem confirmadas e o preflight tecnico estiver OK.") + Environment.NewLine +
            _texts.Translate("A opção de Business Component completa Get, Create, Update e, se marcado, Delete, com status HTTP nas Procedures já geradas.") + Environment.NewLine +
            _texts.Translate("Delete marcado sem Completar REST via Business Component não gera o endpoint.") + Environment.NewLine +
            _texts.Translate("A listagem completa a primeira versão paginada do endpoint; a metadata grava o File JSON inicial.") +
            FormatHierarchicalGuarantee();
        _showingSummary = true;
        _tabs.SelectedIndex = _tabs.TabPages.Count - 1;
        RefreshCompletionCaption();
    }

    private string FormatRetractionNotice(ApiPlanRetraction retraction)
    {
        if (!retraction.Any)
        {
            return string.Empty;
        }

        var lines = new List<string> { _texts.Translate("*** REBAIXAMENTO CONFIRMADO *** Ao concluir, estas etapas voltam a esqueleto; nenhum objeto é apagado:") };
        if (retraction.BusinessComponent)
        {
            lines.Add("- " + _texts.Translate("Completar REST via Business Component: Get, Create e Update viram esqueleto e o API Object perde os parâmetros REST."));
        }

        if (retraction.List)
        {
            lines.Add("- " + _texts.Translate("Completar listagem: a Procedure do List vira esqueleto."));
        }

        if (retraction.DeleteEndpoint && _appliedStages.DeleteEndpoint)
        {
            lines.Add("- " + _texts.Translate("Delete: o endpoint sai do API Object e a Procedure do Delete vira esqueleto, sem sair da metadata."));
        }

        return string.Join(Environment.NewLine, lines) + Environment.NewLine + Environment.NewLine;
    }

    private string FormatDeleteWithdrawalNotice()
    {
        if (!_deleteDeclinedThisSession)
        {
            return string.Empty;
        }

        return _texts.Translate("*** DESISTÊNCIA DO DELETE *** A confirmação foi recusada nesta sessão. O serviço Delete foi desmarcado e não será gerado.")
            + Environment.NewLine
            + Environment.NewLine;
    }

    private const int PlannedWriteWarningThreshold = 25;

    private string FormatScaleWarning()
    {
        var planned = 0;
        if (_generateSdtsCheck.Checked)
        {
            planned += TryReadPlannedCount(_cachedGenerationState?.Sdts.Detail);
        }

        if (_generateProceduresCheck.Checked)
        {
            planned += TryReadPlannedCount(_cachedGenerationState?.Procedures.Detail);
        }

        if (planned < PlannedWriteWarningThreshold)
        {
            return string.Empty;
        }

        return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                _texts.Translate("AVISO DE ESCALA: esta Transaction planeja {0} objetos (SDTs + Procedures). O Apply pode levar vários minutos. Abortar só para depois do objeto atual; um Save() longo pode congelar a IDE."),
                planned)
            + Environment.NewLine
            + Environment.NewLine;
    }

    private static int TryReadPlannedCount(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return 0;
        }

        var text = detail!;
        const string marker = "planejados=";
        var start = text.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return 0;
        }

        start += marker.Length;
        var end = start;
        while (end < text.Length && char.IsDigit(text[end]))
        {
            end++;
        }

        return int.TryParse(text.Substring(start, end - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;
    }
    private void RefreshCompletionCaption()
    {
        if (_nextButton is null)
        {
            return;
        }

        _nextButton.Text = _generateSdtsCheck.Checked || _generateProceduresCheck.Checked || _generateApiObjectCheck.Checked || _generateMetadataCheck.Checked || _applyListCheck.Checked || _applyBusinessComponentCheck.Checked
            ? _texts.CompleteAndApply
            : _texts.CompleteTest;
    }
    private void GoBack()
    {
        if (_showingSummary)
        {
            _showingSummary = false;
            _tabs.SelectedIndex = _tabs.TabPages.Count - 2;
            if (_nextButton is not null)
            {
                _nextButton.Text = _texts.Next;
            }

            return;
        }

        if (_tabs.SelectedIndex <= 0)
        {
            return;
        }

        _tabs.SelectedIndex--;
    }
    private void CancelWizard()
    {
        Selection = null;
        DialogResult = DialogResult.Cancel;
        Close();
    }
    private void RefreshEndpointsText()
    {
        _endpointsText.Text = FormatEndpoints(_restPathText.Text.Trim(), GetCheckedValues(_servicesList));
    }
    private string FormatEndpoints(string restPath, IReadOnlyList<string> selectedServices)
    {
        var keyPath = restPath + FormatKeySuffix();
        var lines = new List<string>();
        foreach (var service in selectedServices)
        {
            var upperService = service.ToUpperInvariant();
            if (upperService == "LIST")
            {
                lines.Add("List   GET  " + restPath);
            }
            else if (upperService == "GET")
            {
                lines.Add("Get    GET  " + keyPath);
            }
            else if (upperService == "CREATE")
            {
                lines.Add("Create POST " + restPath);
            }
            else if (upperService == "UPDATE")
            {
                lines.Add("Update PUT  " + keyPath);
            }
            else if (upperService == "DELETE")
            {
                lines.Add("Delete DELETE " + keyPath);
            }
            else
            {
                lines.Add(service + " " + _texts.Translate("<não definido>") + " " + restPath);
            }
        }
        return string.Join(Environment.NewLine, lines);
    }

    private void RefreshGenerationPreviewUnlessSuppressed()
    {
        if (!_suppressGenerationPreviewRefresh)
        {
            RefreshGenerationPreview(forceRefresh: false);
        }
    }

    private void RefreshGenerationPreview(bool forceRefresh)
    {
        if (_refreshGenerationPreviewRunning)
        {
            return;
        }

        _refreshGenerationPreviewRunning = true;
        try
        {
            var fingerprint = BuildGenerationPreviewFingerprint();
            if (!forceRefresh &&
                _cachedGenerationState is not null &&
                string.Equals(_cachedGenerationFingerprint, fingerprint, StringComparison.Ordinal))
            {
                ApplyGenerationPreviewState(_cachedGenerationState);
                WriteApiObjectOwnershipDiagnosticOnce(_cachedGenerationState);
                return;
            }

            var state = ReadGenerationState();
            _cachedGenerationState = state;
            _cachedGenerationFingerprint = fingerprint;
            ApplyGenerationPreviewState(state);
            WriteApiObjectOwnershipDiagnosticOnce(state);
        }
        finally
        {
            _refreshGenerationPreviewRunning = false;
        }
    }

    private string BuildGenerationPreviewFingerprint()
    {
        return string.Join(
            "|",
            string.Join(",", GetCheckedValues(_servicesList)),
            string.Join(",", GetCheckedValues(_createFieldsList)),
            string.Join(",", GetCheckedValues(_updateFieldsList)),
            string.Join(",", GetCheckedValues(_responseFieldsList)),
            string.Join(",", GetCheckedValues(_filtersList)),
            string.Join(",", GetCheckedValues(_createRequiredList)),
            _apiNameText.Text.Trim(),
            _servicesBasePathText.Text.Trim(),
            _restPathText.Text.Trim(),
            GetSelectedSecurityLevel(),
            GetSelectedDeleteSecurityLevel(),
            _includeBcErrorMessagesCheck.Checked ? "1" : "0",
            _defaultPageSize.Value.ToString(),
            _maximumPageSize.Value.ToString(),
            _generateSdtsCheck.Checked ? "1" : "0",
            _generateProceduresCheck.Checked ? "1" : "0",
            _generateApiObjectCheck.Checked ? "1" : "0",
            _generateMetadataCheck.Checked ? "1" : "0",
            _applyListCheck.Checked ? "1" : "0",
            _applyBusinessComponentCheck.Checked ? "1" : "0",
            _enableBusinessComponentCheck.Checked ? "1" : "0",
            IsBusinessComponentReady() ? "1" : "0",
            _hierarchicalSelection?.Fingerprint() ?? string.Empty);
    }

    private string TranslateB110(string text) => ExtensionOutputLocalization.Translate(text, _texts.Language);

    private TabPage CreateReconstructedContractTab()
    {
        var tab = new TabPage(TranslateB110("Contrato reconstruído"));
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(CreateWrappingLabel(TranslateB110("Revise as seções reconstruídas antes de confirmar qualquer escrita. As edições não retiram seções desta lista.")), 0, 0);
        panel.Controls.Add(_reconstructedContractText, 0, 1);
        _reconstructedContractConfirm.Text = TranslateB110("Confirmo o contrato reconstruído listado, incluindo minhas alterações nesta execução.");
        panel.Controls.Add(_reconstructedContractConfirm, 0, 2);
        panel.Controls.Add(_reconstructedContractNotice, 0, 3);
        tab.Controls.Add(panel);
        return tab;
    }

    private IReadOnlyDictionary<string, string> ReadReconstructedValues()
    {
        string Fields(FlowLayoutPanel panel) => string.Join(", ", GetCheckedValues(panel).OrderBy(name => name, StringComparer.Ordinal));
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["services"] = Fields(_servicesList),
            ["descriptions.services"] = string.Join("; ", _snapshot.ExistingApiContract.ServiceDescriptions.OrderBy(pair => pair.Key).Select(pair => pair.Key + ": " + pair.Value)),
            ["security.level"] = GetSelectedSecurityLevel(),
            ["api.restPath"] = _restPathText.Text.Trim(),
            ["fields.createRequest"] = Fields(_createFieldsList),
            ["fields.updateRequest"] = Fields(_updateFieldsList),
            ["fields.response"] = Fields(_responseFieldsList),
            ["fields.listFilters"] = GetCheckedValues(_filtersList).Count + " — " + Fields(_filtersList),
            ["fields.required"] = Fields(_createRequiredList),
            ["pagination.defaultPageSize"] = _defaultPageSize.Value.ToString(CultureInfo.InvariantCulture),
            ["pagination.maximumPageSize"] = _maximumPageSize.Value.ToString(CultureInfo.InvariantCulture),
            ["order"] = string.Join(", ", GetStaticOrder().Select(item => item.AttributeName + " " + item.Direction)),
            ["api.servicesBasePath"] = _servicesBasePathText.Text.Trim(),
            ["levels"] = _hierarchicalSelection?.Fingerprint() ?? string.Empty,
            ["errorDetail.includeBusinessComponentMessages"] = _includeBcErrorMessagesCheck.Checked.ToString(),
        };
    }

    private string[] GetEditedReconstructedSections()
    {
        if (_initialReconstructedValues is null) return Array.Empty<string>();
        var current = ReadReconstructedValues();
        return _snapshot.ExistingApiContract.Provenance.ReconstructedSections
            .Where(key => !string.Equals(_initialReconstructedValues[key], current[key], StringComparison.Ordinal)).ToArray();
    }

    private string ReconstructedSectionLabel(string section) => section switch
    {
        "services" => _texts.Translate("Serviços"),
        "descriptions.services" => TranslateB110("Descrições dos serviços"),
        "security.level" => _texts.Translate("Security Level"),
        "api.restPath" => "RestPath",
        "fields.createRequest" => _texts.RoleLabel("CreateRequest"),
        "fields.updateRequest" => _texts.RoleLabel("UpdateRequest"),
        "fields.response" => _texts.RoleLabel("Response"),
        "fields.listFilters" => _texts.Translate("Filtros List"),
        "fields.required" => _texts.Translate("Obrigatório no payload (editável)"),
        "pagination.defaultPageSize" => "Default Page Size",
        "pagination.maximumPageSize" => "Maximum Page Size",
        "order" => _texts.Translate("Ordenação"),
        "api.servicesBasePath" => _texts.Translate("Services base path"),
        "levels" => TranslateB110("Hierarquia"),
        _ => _texts.Translate("Incluir mensagens de erro do Business Component no corpo HTTP 422"),
    };

    private void RefreshReconstructedContractPanel()
    {
        var provenance = _snapshot.ExistingApiContract.Provenance;
        if (!provenance.Imported) return;
        var values = ReadReconstructedValues();
        var edited = GetEditedReconstructedSections();
        _reconstructedContractText.Text = string.Join(Environment.NewLine + Environment.NewLine,
            provenance.ReconstructedSections.Select(section =>
            {
                var value = values[section];
                if (section == "levels")
                    value = _hierarchicalSelection?.HasSublevels == true
                        ? string.Join(", ", _hierarchicalSelection.Options.Where(node => !node.IsRoot).Select(node => node.DisplayPath))
                        : TranslateB110("sem subníveis");
                if (string.IsNullOrEmpty(value))
                    value = section == "order" ? TranslateB110("chave primária em ordem ascendente") : TranslateB110("nenhum valor selecionado");
                var origin = provenance.Sections[section] == ApiPlanContractOrigin.Default
                    ? TranslateB110("padrão fixo do Wizard — suas preferências não se aplicam a API existente")
                    : TranslateB110("reconstruído do Source do API ou dos SDTs próprios");
                return ReconstructedSectionLabel(section) + ": " + value + " — " + origin
                    + (edited.Contains(section, StringComparer.Ordinal) ? " — " + TranslateB110("alterado nesta execução") : string.Empty);
            }));
        var hierarchyBlocked = ReconstructedContractAcknowledgement.IsHierarchyBlocked(provenance.Imported,
            provenance.HasLevelsKey, _transactionHasSublevels);
        _reconstructedContractConfirm.Visible = !hierarchyBlocked;
        _reconstructedContractConfirm.Enabled = !hierarchyBlocked;
        if (hierarchyBlocked) _reconstructedContractConfirm.Checked = false;
        _reconstructedContractNotice.Text = TranslateB110(hierarchyBlocked
            ? ReconstructedContractAcknowledgement.HierarchyBlocked
            : _generateMetadataCheck.Checked
                ? "Ao concluir com Gerar metadata, os valores serão gravados, a marca de recuperação desaparecerá e o contrato será a referência do Sincronizar."
                : "Sem Gerar metadata, a marca de recuperação permanece e este painel reaparecerá na próxima abertura do Wizard.");
    }

    private void ApplyGenerationPreviewState(ApiPlanGenerationState? state)
    {
        _generationContext = FormatGenerationContext(state);
        RefreshCurrentTabLabel();
        var sdtState = state?.Sdts;
        var procedureState = state?.Procedures;
        var apiState = state?.ApiObject;
        var metadataState = state?.MetadataFile;
        var existing = _snapshot.ExistingApiContract;
        var provenance = existing.Provenance;
        var recoveryAccepted = ReconstructedContractAcknowledgement.IsAccepted(provenance.Imported,
            provenance.HasLevelsKey, _transactionHasSublevels,
            provenance.ReconstructedSections,
            _reconstructedContractConfirm.Checked ? new ReconstructedContractAcknowledgement(provenance.ReconstructedSections) : null);
        var healthy = apiState is not null && !apiState.IsBlocked && recoveryAccepted
            && !ApiPlanExistingNamePolicy.IsRenameBlocked(existing.HasExistingApi, existing.ApiGuid,
                existing.ResolvedApiName, _apiNameText.Text.Trim());
        // B110: desmarcar as confirmações antes de calcular dependências, BC e List.
        ApplyGenerationControlState(_generateSdtsCheck, sdtState, healthy);
        var sdtsAvailable = IsDependencyAvailable(sdtState, _generateSdtsCheck.Checked);
        ApplyGenerationControlState(_generateProceduresCheck, procedureState, healthy && sdtsAvailable);
        var proceduresAvailable = IsDependencyAvailable(procedureState, _generateProceduresCheck.Checked);
        ApplyGenerationControlState(_generateApiObjectCheck, apiState, healthy && proceduresAvailable);
        var baseApiObjectAvailable = IsDependencyAvailable(apiState, _generateApiObjectCheck.Checked);
        ApplyBusinessComponentControlState(healthy && sdtsAvailable, healthy && proceduresAvailable, healthy && baseApiObjectAvailable);
        var businessComponentConfirmed = _applyBusinessComponentCheck.Checked && IsBusinessComponentReady();
        var apiObjectAvailable = baseApiObjectAvailable || businessComponentConfirmed;
        ApplyListControlState(apiState, healthy && apiObjectAvailable);
        ApplyGenerationControlState(_generateMetadataCheck, metadataState, healthy && apiObjectAvailable);
        _enableBusinessComponentCheck.Enabled = healthy && !_businessComponentSnapshot.IsBusinessComponent && !_businessComponentEnabledDuringWizard;
        if (!healthy) _enableBusinessComponentCheck.Checked = false;

        _sdtGenerationText.Text = FormatGenerationState(sdtState, _generateSdtsCheck.Checked);
        _procedureGenerationText.Text = FormatGenerationState(procedureState, _generateProceduresCheck.Checked) + Environment.NewLine + Environment.NewLine +
            $"{_texts.Translate("Dependencia")} SDTs: {FormatDependencyState(sdtState, _generateSdtsCheck.Checked)}";
        _apiObjectGenerationText.Text = FormatGenerationState(apiState, _generateApiObjectCheck.Checked) + Environment.NewLine + Environment.NewLine +
            $"{_texts.Translate("Dependencia")} Procedures: {FormatDependencyState(procedureState, _generateProceduresCheck.Checked)}";
        _listGenerationText.Text = FormatGenerationState(apiState, _applyListCheck.Checked) + Environment.NewLine + Environment.NewLine +
            $"{_texts.Translate("Dependencia")} API Object: {FormatDependencyState(apiState, _generateApiObjectCheck.Checked || businessComponentConfirmed)}" + Environment.NewLine +
            $"{_texts.Translate("Filtros planejados")}: {GetCheckedValues(_filtersList).Count}; {_texts.Translate("Paginacao")} Default={_defaultPageSize.Value}, Maximum={_maximumPageSize.Value}.";
        _metadataGenerationText.Text = FormatGenerationState(metadataState, _generateMetadataCheck.Checked) + Environment.NewLine + Environment.NewLine +
            $"{_texts.Translate("Dependencia")} List/API Object: {FormatDependencyState(apiState, _generateApiObjectCheck.Checked || businessComponentConfirmed || _applyListCheck.Checked)}";
        if (!healthy)
        {
            var cause = !recoveryAccepted
                ? TranslateB110(ReconstructedContractAcknowledgement.IsHierarchyBlocked(provenance.Imported,
                    provenance.HasLevelsKey, _transactionHasSublevels)
                    ? ReconstructedContractAcknowledgement.HierarchyBlocked : ReconstructedContractAcknowledgement.ConfirmationRequired)
                : FormatGenerationState(apiState, false);
            var collisions = state?.CollectCollisionConflicts(true, true, true, false);
            if (collisions is not null && collisions.Count > 0)
                cause += Environment.NewLine + ExtensionOutputLocalization.Translate(ApiPlanCollisionConflict.FormatList(collisions), _texts.Language);
            _sdtGenerationText.Text += Environment.NewLine + cause;
            _procedureGenerationText.Text += Environment.NewLine + cause;
        }
        RefreshReconstructedContractPanel();
    }

    private void ApplyBusinessComponentControlState(bool sdtsAvailable, bool proceduresAvailable, bool apiObjectAvailable)
    {
        var hasGetCreateUpdateServices = PrototypeWizardBusinessComponentNavigationPolicy.HasGetCreateUpdateServices(
            GetCheckedValues(_servicesList));
        var shouldApplyWhenAllowed = PrototypeWizardBusinessComponentNavigationPolicy.ResolveApplyBusinessComponentAfterGenerationRefresh(
            IsBusinessComponentReady(),
            _enableBusinessComponentCheck.Checked,
            sdtsAvailable,
            proceduresAvailable,
            apiObjectAvailable,
            hasGetCreateUpdateServices,
            _applyBusinessComponentCheck.Checked,
            _applyBusinessComponentWhenReady);
        var canApplyBusinessComponent = PrototypeWizardBusinessComponentNavigationPolicy.ShouldAllowApplyBusinessComponent(
            IsBusinessComponentReady(),
            _enableBusinessComponentCheck.Checked,
            sdtsAvailable,
            proceduresAvailable,
            apiObjectAvailable,
            hasGetCreateUpdateServices);
        if (!hasGetCreateUpdateServices)
        {
            _applyBusinessComponentCheck.Text = _texts.Translate("Bloqueado: marque Get, Create e Update nos Serviços");
        }
        else if (IsBusinessComponentReady())
        {
            _applyBusinessComponentCheck.Text = canApplyBusinessComponent
                ? _texts.Translate("Confirmar: Completar REST via Business Component ao concluir")
                : _texts.Translate("Bloqueado: confirme SDTs, Procedures e API Object");
        }
        else if (_enableBusinessComponentCheck.Checked)
        {
            _applyBusinessComponentCheck.Text = canApplyBusinessComponent
                ? _texts.Translate("Confirmar: Completar REST via Business Component após habilitar")
                : _texts.Translate("Bloqueado: confirme SDTs, Procedures e API Object antes de aplicar BC");
        }
        else
        {
            _applyBusinessComponentCheck.Text = _texts.Translate("Bloqueado: Business Component desabilitado");
        }

        _applyBusinessComponentCheck.Enabled = canApplyBusinessComponent;
        if (canApplyBusinessComponent && _appliedStages.BusinessComponent == ApiPlanAppliedStage.Divergent)
        {
            // B108, decisão 4: Source REST não reconhecido fica como está; o Apply segue as
            // recusas de sempre.
            _applyBusinessComponentCheck.Text = _texts.Translate("Travado: REST divergente da geração; nada será rebaixado");
            _applyBusinessComponentCheck.Enabled = false;
            shouldApplyWhenAllowed = false;
        }

        _suppressDeleteBcCoupling = true;
        try
        {
            _applyBusinessComponentCheck.Checked = shouldApplyWhenAllowed;
        }
        finally
        {
            _suppressDeleteBcCoupling = false;
        }
    }

    private void ApplyBusinessComponentControlState()
    {
        ApplyBusinessComponentControlState(false, false, false);
    }

    private void ApplyListControlState(ApiPlanGenerationStageState? apiState, bool apiObjectAvailable)
    {
        _applyListCheck.Text = _texts.Translate("Confirmar: Completar listagem ao concluir");
        _applyListCheck.Enabled = apiState is not null && !apiState.IsBlocked && apiObjectAvailable;
        if (_applyListCheck.Enabled && _appliedStages.List == ApiPlanAppliedStage.Divergent)
        {
            // B108, decisão 4: Source que a extensão não reconhece não é rebaixado nem regravado.
            _applyListCheck.Text = _texts.Translate("Travado: listagem divergente da geração; nada será rebaixado");
            _applyListCheck.Enabled = false;
        }

        if (!_applyListCheck.Enabled)
        {
            _suppressRetractionPrompt = true;
            try
            {
                _applyListCheck.Checked = false;
            }
            finally
            {
                _suppressRetractionPrompt = false;
            }
        }
    }

    private static bool IsDependencyAvailable(ApiPlanGenerationStageState? state, bool confirmed)
    {
        return state is not null && !state.IsBlocked
            && (confirmed || string.Equals(state.Action, "Reencontrar e validar", StringComparison.Ordinal));
    }

    private string FormatDependencyState(ApiPlanGenerationStageState? state, bool confirmed)
    {
        if (confirmed)
        {
            return _texts.Translate("confirmada nesta execucao");
        }

        return string.Equals(state?.Action, "Reencontrar e validar", StringComparison.Ordinal)
            ? _texts.Translate("ja reencontrada na KB ativa")
            : _texts.Translate("nao confirmada");
    }
    private string FormatGenerationContext(ApiPlanGenerationState? state)
    {
        if (state is null)
        {
            return _texts.Translate("Estado: plano em memoria");
        }

        var stages = new[] { state.Sdts, state.Procedures, state.ApiObject, state.MetadataFile };
        if (stages.Any(stage => stage.IsBlocked))
        {
            var conflictCount = stages.SelectMany(stage => stage.CollisionConflicts).Count();
            return conflictCount > 0
                ? $"{_texts.Translate("Estado: teste bloqueado")} ({conflictCount} {_texts.Translate("conflito(s)")})"
                : _texts.Translate("Estado: teste bloqueado");
        }

        if (stages.All(stage => string.Equals(stage.Action, "Reencontrar e validar", StringComparison.Ordinal)))
        {
            return _texts.Translate("Estado: teste de reencontro");
        }

        if (stages.All(stage => string.Equals(stage.Action, "Criar", StringComparison.Ordinal)))
        {
            return _texts.Translate("Estado: teste de criacao");
        }

        return _texts.Translate("Estado: teste de complementacao");
    }
    private void ApplyGenerationControlState(CheckBox checkBox, ApiPlanGenerationStageState? state, bool dependencyConfirmed)
    {
        if (state is null)
        {
            checkBox.Text = _texts.Translate("Estado atual indisponivel");
            checkBox.Enabled = false;
            checkBox.Checked = false;
            return;
        }

        checkBox.Text = $"{_texts.Translate("Confirmar")}: {_texts.Translate(state.Action)} {FormatGenerationStageName(state.StageName)} {_texts.Translate("ao concluir")}";
        checkBox.Enabled = !state.IsBlocked && dependencyConfirmed;
        if (!checkBox.Enabled)
        {
            checkBox.Checked = false;
            return;
        }

        // B108, decisão 1: objeto que já existe na KB fica marcado e travado; quem remove
        // objetos é o Remover API gerada, não o Wizard.
        if (_snapshot.ExistingApiContract.HasExistingApi
            && string.Equals(state.Action, "Reencontrar e validar", StringComparison.Ordinal))
        {
            checkBox.Checked = true;
            checkBox.Enabled = false;
            checkBox.Text = $"{_texts.Translate("Existe na KB")}: {_texts.Translate(state.Action)} {FormatGenerationStageName(state.StageName)} {_texts.Translate("ao concluir")} ({_texts.Translate("para remover, use Remover API gerada")})";
        }
    }

    private string FormatGenerationStageName(string stageName)
    {
        if (string.Equals(stageName, "SDTs", StringComparison.Ordinal))
        {
            return _texts.Translate("estruturas de dados");
        }

        if (string.Equals(stageName, "Metadata File", StringComparison.Ordinal))
        {
            return _texts.Translate("metadata da API");
        }

        return stageName;
    }

    private string FormatGenerationState(ApiPlanGenerationStageState? state, bool confirmed)
    {
        if (state is null)
        {
            return _texts.Translate("Estado atual da KB indisponivel. Ajuste os campos obrigatorios do contrato para consultar a geracao.");
        }

        var localizedDetail = ExtensionOutputLocalization.Translate(state.Detail, _texts.Language);
        return $"{_texts.Translate("Estado atual da KB")}: {_texts.Translate(state.Action)}{Environment.NewLine}{localizedDetail}{Environment.NewLine}{Environment.NewLine}{_texts.Translate("Confirmado para escrita")}: {confirmed}";
    }

    private void WriteApiObjectOwnershipDiagnosticOnce(ApiPlanGenerationState? state)
    {
        if (_apiObjectOwnershipDiagnosticWritten || state is null || !state.ApiObject.IsBlocked)
        {
            return;
        }

        _apiObjectOwnershipDiagnosticWritten = true;
        Package.WriteApiObjectBaselineDiagnostic(_writeBusinessComponentOutput, state);
    }

    private ApiPlanGenerationState? ReadGenerationState()
    {
        try
        {
            var apiPlan = BuildPreviewPlan();
            return apiPlan is null ? null : ApiPlanGenerationStateReader.ReadForIntentionalChange(_designModel, _transaction, apiPlan);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// B108: lê, uma vez, na abertura, se List e BC estão aplicados no API Object existente.
    /// Falha de leitura conta como API ausente — o Wizard volta ao comportamento sem espelho.
    /// </summary>
    private ApiPlanAppliedStages ReadAppliedStagesAtOpen()
    {
        if (!_snapshot.ExistingApiContract.HasExistingApi)
        {
            return ApiPlanAppliedStages.Absent;
        }

        try
        {
            var apiPlan = BuildPreviewPlan();
            if (apiPlan is null)
            {
                return ApiPlanAppliedStages.Absent;
            }

            var (_, kbIndex) = ApiPlanGenerationStateReader.ReadForIntentionalChangeWithIndex(_designModel, _transaction, apiPlan);
            return ApiPlanRetractionWriter.ReadAppliedStages(_designModel, apiPlan, kbIndex);
        }
        catch
        {
            return ApiPlanAppliedStages.Absent;
        }
    }

    private ApiPlan? BuildPreviewPlan()
    {
        FlushCurrentSublevelFromUi();
        var selectedServices = GetCheckedValues(_servicesList);
        if (selectedServices.Count == 0)
        {
            return null;
        }

        var contract = new PrototypeWizardContractSelection(
            _snapshot.TransactionName,
            selectedServices,
            GetCheckedValues(_createFieldsList),
            GetCheckedValues(_updateFieldsList),
            GetCheckedValues(_responseFieldsList),
            GetCheckedValues(_filtersList));
        var apiName = string.IsNullOrWhiteSpace(_apiNameText.Text) ? "api" + _snapshot.TransactionName : _apiNameText.Text.Trim();
        var review = new PrototypeWizardReviewSelection(
            _snapshot.TransactionName,
            apiName,
            string.IsNullOrWhiteSpace(_servicesBasePathText.Text) ? apiName : _servicesBasePathText.Text.Trim(),
            string.IsNullOrWhiteSpace(_restPathText.Text) ? "/" + ToKebabCase(_snapshot.TransactionName) : _restPathText.Text.Trim(),
            GetSelectedSecurityLevel(),
            (int)_defaultPageSize.Value,
            (int)_maximumPageSize.Value,
            GetStaticOrder(),
            _includeBcErrorMessagesCheck.Checked,
            GetSelectedDeleteSecurityLevel());
        var selection = new PrototypeWizardFlowSelection(
            contract,
            review,
            GetRequiredDecisions(contract),
            CreateBusinessComponentSelection(),
            false,
            false,
            false,
            false,
            false,
            false,
            _hierarchicalSelection);
        return ApiPlanBuilder.Build(_designModel, _transaction, selection);
    }
    private static string ResolveProcedureBacklogId(string serviceName)
    {
        if (string.Equals(serviceName, "List", StringComparison.OrdinalIgnoreCase))
        {
            return "B050";
        }

        if (string.Equals(serviceName, "Get", StringComparison.OrdinalIgnoreCase))
        {
            return "B051";
        }

        if (string.Equals(serviceName, "Create", StringComparison.OrdinalIgnoreCase))
        {
            return "B052";
        }

        if (string.Equals(serviceName, "Update", StringComparison.OrdinalIgnoreCase))
        {
            return "B053";
        }

        return string.Equals(serviceName, "Delete", StringComparison.OrdinalIgnoreCase) ? "B100" : "B050-B053";
    }

    private string FormatKeySuffix()
    {
        var primaryKeyParts = _snapshot.Attributes
            .Where(attribute => attribute.IsPrimaryKey)
            .OrderBy(attribute => attribute.Order)
            .Select(attribute => attribute.Name)
            .ToArray();
        if (primaryKeyParts.Length == 0)
        {
            return string.Empty;
        }
        return "/" + string.Join("/", primaryKeyParts.Select(part => "{" + part + "}"));
    }
    private IReadOnlyList<PrototypeWizardStaticOrderPart> GetStaticOrder()
    {
        if (_snapshot.ExistingApiContract.StaticOrder.Count > 0)
        {
            return _snapshot.ExistingApiContract.StaticOrder
                .Select(item => new PrototypeWizardStaticOrderPart(item.Order, item.AttributeName, item.Direction))
                .ToArray();
        }

        return _snapshot.Attributes
            .Where(attribute => attribute.IsPrimaryKey)
            .OrderBy(attribute => attribute.Order)
            .Select((attribute, index) => new PrototypeWizardStaticOrderPart(index + 1, attribute.Name, "ASC"))
            .ToArray();
    }
    private void RefreshBusinessComponentText()
    {
        var effectiveStatus = IsBusinessComponentReady()
            ? _texts.Translate("Apta via Business Component")
            : _texts.Translate(_businessComponentSnapshot.Status);
        _businessComponentText.Text =
            $"Transaction: {_businessComponentSnapshot.TransactionName}{Environment.NewLine}" +
            $"IsBusinessComponent: {IsBusinessComponentReady()}{Environment.NewLine}" +
            $"Status: {effectiveStatus}{Environment.NewLine}{Environment.NewLine}" +
            _texts.Translate("Sem Business Component, a habilitação e a aplicação REST via Business Component ficam bloqueadas. O wizard pode continuar para etapas que não exigem habilitar essa propriedade. A habilitação exige confirmação explícita e altera a Transaction na KB; cancelar o wizard depois disso não reverte automaticamente a propriedade.");
        _enableBusinessComponentCheck.Enabled = !_businessComponentSnapshot.IsBusinessComponent && !_businessComponentEnabledDuringWizard;
        _enableBusinessComponentCheck.Visible = !_businessComponentSnapshot.IsBusinessComponent;
        ApplyBusinessComponentControlState();
    }

    private bool EnsureBusinessComponentReady()
    {
        if (IsBusinessComponentReady())
        {
            return true;
        }

        if (!_enableBusinessComponentCheck.Checked)
        {
            _writeBusinessComponentOutput($"[Genexus Open API Builder][B035] Transaction='{_businessComponentSnapshot.TransactionName}' bloqueada: Business Component desabilitado e habilitacao explicita nao confirmada. Nenhum ApiPlan foi criado e nenhuma alteracao foi feita na KB.");
                MessageBox.Show(this, _texts.Translate("Business Component está desabilitado. Marque a habilitação explícita para continuar ou cancele o wizard."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshBusinessComponentText();
            return false;
        }

        var confirmation = MessageBox.Show(
            this,
            string.Format(
                _texts.Translate("Habilitar Business Component altera a Transaction '{0}' na KB. A alteração não será revertida automaticamente ao cancelar o wizard ou remover a extensão. Deseja habilitar agora?"),
                _businessComponentSnapshot.TransactionName),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirmation != DialogResult.Yes)
        {
            _writeBusinessComponentOutput($"[Genexus Open API Builder][B035] Habilitacao de Business Component cancelada para Transaction='{_businessComponentSnapshot.TransactionName}'. Nenhuma alteracao foi feita na KB.");
            _enableBusinessComponentCheck.Checked = false;
            RefreshBusinessComponentText();
            return false;
        }

        _businessComponentEnabledDuringWizard = true;
        _writeBusinessComponentOutput($"[Genexus Open API Builder][B035] Habilitacao de Business Component confirmada em memoria para Transaction='{_businessComponentSnapshot.TransactionName}'. A alteracao sera gravada depois do preflight agregado, antes dos objetos dependentes.");
        _enableBusinessComponentCheck.Checked = false;
        RefreshBusinessComponentText();
        return true;
    }

    private bool IsBusinessComponentReady()
    {
        return _businessComponentSnapshot.IsBusinessComponent || _businessComponentEnabledDuringWizard;
    }

    private PrototypeWizardBusinessComponentSelection CreateBusinessComponentSelection()
    {
        return new PrototypeWizardBusinessComponentSelection(
            _businessComponentSnapshot.TransactionName,
            IsBusinessComponentReady(),
            _businessComponentEnabledDuringWizard,
            IsBusinessComponentReady() ? "Apta via Business Component" : _businessComponentSnapshot.Status);
    }

    private void RefreshRequiredText()
    {
        var selection = new PrototypeWizardContractSelection(
            _snapshot.TransactionName,
            GetCheckedValues(_servicesList),
            GetCheckedValues(_createFieldsList),
            GetCheckedValues(_updateFieldsList),
            GetCheckedValues(_responseFieldsList),
            GetCheckedValues(_filtersList));

        var previousRequired = new HashSet<string>(GetCheckedValues(_createRequiredList), StringComparer.OrdinalIgnoreCase);
        var hadPreviousChoices = _createRequiredList.Controls.Count > 0;

        _createRequiredList.SuspendLayout();
        _createRequiredList.Controls.Clear();
        foreach (var fieldName in selection.CreateFields)
        {
            var defaultRequired = DefaultCreateRequired(fieldName);
            var selected = hadPreviousChoices
                ? previousRequired.Contains(fieldName)
                : defaultRequired;
            AddChoice(
                _createRequiredList,
                new ChoiceItem(fieldName, true, FormatCreateRequiredChoiceLabel(fieldName, selected)),
                selected);
        }

        foreach (var check in _createRequiredList.Controls.OfType<CheckBox>())
        {
            check.CheckedChanged += CreateRequiredCheckChanged;
        }

        _createRequiredList.ResumeLayout();

        var decisions = GetRequiredDecisions(selection);
        _updateRequiredText.Text = string.Join(Environment.NewLine, decisions
            .Where(item => item.RequestName == "UpdateRequest")
            .Select(FormatRequiredDecision));
    }

    private void CreateRequiredCheckChanged(object? sender, EventArgs e)
    {
        if (sender is not CheckBox check || check.Tag is not ChoiceItem item)
        {
            return;
        }

        check.Text = FormatCreateRequiredChoiceLabel(item.Value, check.Checked);
        ResizeChoice(check, _createRequiredList);
    }

    private string FormatCreateRequiredChoiceLabel(string fieldName, bool isRequired)
    {
        var decision = BuildCreateRequiredDecision(fieldName, isRequired);
        return $"{fieldName}: Required={decision.IsRequired} | {_texts.Translate(decision.Reason)}";
    }

    private IReadOnlyList<PrototypeWizardRequiredFieldDecision> GetRequiredDecisions(PrototypeWizardContractSelection selection)
    {
        var requiredChecked = new HashSet<string>(GetCheckedValues(_createRequiredList), StringComparer.OrdinalIgnoreCase);
        var createRequiredListInitialized = _createRequiredList.Controls.Count > 0;
        var create = selection.CreateFields
            .Select(name =>
            {
                var isRequired = createRequiredListInitialized
                    ? requiredChecked.Contains(name)
                    : DefaultCreateRequired(name);
                return BuildCreateRequiredDecision(name, isRequired);
            })
            .ToArray();
        var update = selection.UpdateFields
            .Select(name => new PrototypeWizardRequiredFieldDecision("UpdateRequest", name, true, "Update via PUT exige todo membro selecionado preenchido; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400."))
            .ToArray();
        return create.Concat(update).ToArray();
    }

    private bool DefaultCreateRequired(string fieldName)
    {
        if (_snapshot.ExistingApiContract.TryGetCreateRequired(fieldName, out var existingRequired))
        {
            return existingRequired;
        }

        var attribute = _snapshot.Attributes.Single(item => string.Equals(item.Name, fieldName, StringComparison.Ordinal));
        if (attribute.IsSensitive)
        {
            return false;
        }

        // Opcao 2 (2026-08-06): PK nao autonumerada entra no Create selecionada, porem opcional
        // por padrao, para permitir rules/BC preencherem chave omitida ou com default do tipo.
        if (attribute.IsPrimaryKey)
        {
            return false;
        }

        if (attribute.IsNullable)
        {
            return false;
        }

        return true;
    }

    private PrototypeWizardRequiredFieldDecision BuildCreateRequiredDecision(string fieldName, bool isRequired)
    {
        var attribute = _snapshot.Attributes.Single(item => string.Equals(item.Name, fieldName, StringComparison.Ordinal));
        if (isRequired)
        {
            return new PrototypeWizardRequiredFieldDecision(
                "CreateRequest",
                fieldName,
                true,
                "Campo marcado como obrigatório no payload; ausente ou com o valor default do tipo (vazio, false ou 0) devolve 400.");
        }

        if (attribute.IsSensitive)
        {
            return new PrototypeWizardRequiredFieldDecision("CreateRequest", fieldName, false, "Campo sensível selecionado permanece opcional no protótipo; se enviado, o valor é validado pelo BC.");
        }

        if (attribute.IsPrimaryKey)
        {
            return new PrototypeWizardRequiredFieldDecision(
                "CreateRequest",
                fieldName,
                false,
                "Chave primária não autonumerada inicia opcional no CreateRequest; omitida ou com default do tipo fica a cargo do BC/rules. Marque para exigir no payload.");
        }

        if (attribute.IsNullable)
        {
            return new PrototypeWizardRequiredFieldDecision("CreateRequest", fieldName, false, "Campo nullable pode ser omitido; valor vazio presente continua valor enviado e sujeito ao BC.");
        }

        return new PrototypeWizardRequiredFieldDecision(
            "CreateRequest",
            fieldName,
            false,
            "Campo opcional no CreateRequest; omitido ou com default do tipo fica a cargo do BC/rules.");
    }

    private static IReadOnlyList<string> GetCheckedValues(FlowLayoutPanel panel)
    {
        return panel.Controls
            .OfType<CheckBox>()
            .Where(control => control.Checked && control.Tag is ChoiceItem)
            .Select(control => ((ChoiceItem)control.Tag).Value)
            .ToArray();
    }
    private static int CountBlocked(FlowLayoutPanel panel)
    {
        return panel.Controls
            .OfType<CheckBox>()
            .Select(control => control.Tag as ChoiceItem)
            .Count(item => item is not null && !item.Enabled);
    }

    private static string ToKebabCase(string value)
    {
        var builder = new StringBuilder(value.Length);
        var previousWasSeparator = false;
        foreach (var character in value.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                previousWasSeparator = false;
            }
            else if (!previousWasSeparator && builder.Length > 0)
            {
                builder.Append('-');
                previousWasSeparator = true;
            }
        }

        if (builder.Length > 0 && builder[builder.Length - 1] == '-')
        {
            builder.Length--;
        }

        return builder.Length == 0 ? "transacao" : builder.ToString();
    }

    private sealed class ChoiceItem
    {
        public ChoiceItem(string value, bool enabled, string label, string? disabledReason = null, string blockedPrefix = "Bloqueado - Motivo: ")
        {
            Value = value;
            Enabled = enabled;
            Label = label;
            DisabledReason = disabledReason;
            BlockedPrefix = blockedPrefix;
        }

        public string Value { get; }

        public bool Enabled { get; }

        public string Label { get; }

        public string? DisabledReason { get; }

        public string BlockedPrefix { get; }

        public override string ToString()
        {
            if (Enabled || string.IsNullOrWhiteSpace(DisabledReason))
            {
                return Label;
            }

            return Label + " [" + BlockedPrefix + DisabledReason + "]";
        }
    }
}

internal sealed class PrototypeWizardFlowSelection
{
    public PrototypeWizardFlowSelection(
        PrototypeWizardContractSelection contractSelection,
        PrototypeWizardReviewSelection reviewSelection,
        IReadOnlyList<PrototypeWizardRequiredFieldDecision> requiredFields,
        PrototypeWizardBusinessComponentSelection businessComponentSelection,
        bool generateSdts,
        bool generateProcedures,
        bool generateApiObject,
        bool generateMetadata,
        bool applyList,
        bool applyBusinessComponent,
        ApiPlanHierarchicalWizardSelection? hierarchicalSelection = null,
        ReconstructedContractAcknowledgement? reconstructedContractAcknowledgement = null,
        ApiPlanRetraction? retraction = null)
    {
        ContractSelection = contractSelection ?? throw new ArgumentNullException(nameof(contractSelection));
        ReviewSelection = reviewSelection ?? throw new ArgumentNullException(nameof(reviewSelection));
        RequiredFields = requiredFields ?? throw new ArgumentNullException(nameof(requiredFields));
        BusinessComponentSelection = businessComponentSelection ?? throw new ArgumentNullException(nameof(businessComponentSelection));
        GenerateSdts = generateSdts;
        GenerateProcedures = generateProcedures;
        GenerateApiObject = generateApiObject;
        GenerateMetadata = generateMetadata;
        ApplyList = applyList;
        ApplyBusinessComponent = applyBusinessComponent;
        HierarchicalSelection = hierarchicalSelection;
        ReconstructedContractAcknowledgement = reconstructedContractAcknowledgement;
        Retraction = retraction ?? ApiPlanRetraction.None;
    }

    public PrototypeWizardContractSelection ContractSelection { get; }

    public PrototypeWizardReviewSelection ReviewSelection { get; }

    public IReadOnlyList<PrototypeWizardRequiredFieldDecision> RequiredFields { get; }

    public PrototypeWizardBusinessComponentSelection BusinessComponentSelection { get; }

    public bool GenerateSdts { get; }

    public bool GenerateProcedures { get; }

    public bool GenerateApiObject { get; }

    public bool GenerateMetadata { get; }

    public bool ApplyList { get; }

    public bool ApplyBusinessComponent { get; }

    public ApiPlanHierarchicalWizardSelection? HierarchicalSelection { get; }
    public ReconstructedContractAcknowledgement? ReconstructedContractAcknowledgement { get; }

    /// <summary>B108: rebaixamentos confirmados pelo usuário nesta execução.</summary>
    public ApiPlanRetraction Retraction { get; }
}

internal sealed class PrototypeWizardBusinessComponentSelection
{
    public PrototypeWizardBusinessComponentSelection(string transactionName, bool isBusinessComponent, bool enabledDuringWizard, string status)
    {
        TransactionName = transactionName ?? throw new ArgumentNullException(nameof(transactionName));
        IsBusinessComponent = isBusinessComponent;
        EnabledDuringWizard = enabledDuringWizard;
        Status = status ?? throw new ArgumentNullException(nameof(status));
    }

    public string TransactionName { get; }

    public bool IsBusinessComponent { get; }

    public bool EnabledDuringWizard { get; }

    public string Status { get; }
}

internal sealed class PrototypeWizardRequiredFieldDecision
{
    public PrototypeWizardRequiredFieldDecision(string requestName, string fieldName, bool isRequired, string reason)
    {
        RequestName = requestName;
        FieldName = fieldName;
        IsRequired = isRequired;
        Reason = reason;
    }

    public string RequestName { get; }

    public string FieldName { get; }

    public bool IsRequired { get; }

    public string Reason { get; }
}

internal static class PrototypeWizardFlowSessionState
{
    private static PrototypeWizardFlowSelection? _selection;

    public static PrototypeWizardFlowSelection? Selection => _selection;

    public static void Store(PrototypeWizardFlowSelection selection)
    {
        _selection = selection ?? throw new ArgumentNullException(nameof(selection));
    }

    public static void Clear()
    {
        _selection = null;
    }

    public static void ClearIfTransactionChanged(string transactionName)
    {
        if (_selection is null)
        {
            return;
        }

        if (!string.Equals(_selection.ContractSelection.TransactionName, transactionName, StringComparison.Ordinal))
        {
            _selection = null;
        }
    }
}
