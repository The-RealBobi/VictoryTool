using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using Avalonia.Media.Imaging;
using VictoryTool.Application.Assets;
using VictoryTool.Application.Characters;
using VictoryTool.Application.Diagnostics;
using VictoryTool.Application.Exporting;
using VictoryTool.Application.Profiles;
using VictoryTool.Application.Projects;
using VictoryTool.Application.Packages;
using VictoryTool.Application.Workspaces;
using VictoryTool.Application.Settings;
using VictoryTool.Application.Statistics;
using VictoryTool.Application.Text;
using VictoryTool.Desktop.Localization;
using VictoryTool.Desktop.Assets;
using VictoryTool.Desktop.Storage;

namespace VictoryTool.Desktop.ViewModels;

public enum WorkspaceKind
{
    Project,
    Characters,
    Batch,
    Export,
    Research,
}

public enum WizardStep
{
    Setup,
    Character,
    Details,
    Attributes,
    Skills,
    Appearance,
    Acquisition,
    Review,
}

public enum LayoutDensity
{
    Compact,
    Regular,
    Wide,
}

public enum CharacterEditorSection
{
    Identity,
    Gameplay,
    Statistics,
    Skills,
    Models,
    Assets,
    Localization,
    Acquisition,
    Advanced,
}

public sealed record NavigationItem(WorkspaceKind Workspace, string Label, string Glyph);
public sealed record IdentityChoice(string Value, string Label)
{
    public override string ToString() => Label;
}

public sealed record PlayerCardSkillRow(int Slot, int SkillId, string Name, int UnlockLevel);
public sealed record PlayerCardStatRow(CharacterStatKind Kind, string Name, int Value);
public sealed record BatchAcquisitionChoice(AcquisitionMode Mode, string Label)
{
    public override string ToString() => Label;
}

public sealed record CharacterVariantChoice(CharacterVariantSummary Variant, string Label);

public sealed class CharacterLocalizationEditorRow : ObservableObject
{
    private readonly Action<string, string, string?> _update;
    private string _localizedName;
    private string _description;
    private string _romanizedName;
    private string _japaneseName;
    private string _shortName;
    private string _upperName;
    private string _applicationLocale = "en";

    public CharacterLocalizationEditorRow(
        string locale,
        CharacterDraftLocalizedText text,
        Action<string, string, string?> update)
    {
        Locale = locale;
        _localizedName = text.LocalizedName ?? string.Empty;
        _description = text.Description ?? string.Empty;
        _romanizedName = text.RomanizedName ?? string.Empty;
        _japaneseName = text.JapaneseName ?? string.Empty;
        _shortName = text.ShortName ?? string.Empty;
        _upperName = text.UpperName ?? string.Empty;
        _update = update;
    }

    public string Locale { get; }
    public string Label => LanguageLabel(Locale, _applicationLocale);

    public void SetApplicationLanguage(string locale)
    {
        if (string.Equals(_applicationLocale, locale, StringComparison.OrdinalIgnoreCase)) return;
        _applicationLocale = locale;
        OnPropertyChanged(nameof(Label));
    }

    internal static string LanguageLabel(string locale, string applicationLocale)
    {
        return locale.ToLowerInvariant() switch
        {
            "de" => WorkflowText.ForLocale(applicationLocale, "German"),
            "en" => WorkflowText.ForLocale(applicationLocale, "English"),
            "es" => WorkflowText.ForLocale(applicationLocale, "Spanish"),
            "fr" => WorkflowText.ForLocale(applicationLocale, "French"),
            "it" => WorkflowText.ForLocale(applicationLocale, "Italian"),
            "ja" => WorkflowText.ForLocale(applicationLocale, "Japanese"),
            "pt" => WorkflowText.ForLocale(applicationLocale, "Portuguese"),
            "zh_hans" => WorkflowText.ForLocale(applicationLocale, "Chinese (Simplified)"),
            "zh_hant" => WorkflowText.ForLocale(applicationLocale, "Chinese (Traditional)"),
            _ => locale.Replace('_', '-').ToUpperInvariant(),
        };
    }

    public string LocalizedName
    {
        get => _localizedName;
        set { if (SetProperty(ref _localizedName, value)) _update(Locale, nameof(LocalizedName), value); }
    }

    public string Description
    {
        get => _description;
        set { if (SetProperty(ref _description, value)) _update(Locale, nameof(Description), value); }
    }

    public string RomanizedName
    {
        get => _romanizedName;
        set { if (SetProperty(ref _romanizedName, value)) _update(Locale, nameof(RomanizedName), value); }
    }

    public string JapaneseName
    {
        get => _japaneseName;
        set { if (SetProperty(ref _japaneseName, value)) _update(Locale, nameof(JapaneseName), value); }
    }

    public string ShortName
    {
        get => _shortName;
        set { if (SetProperty(ref _shortName, value)) _update(Locale, nameof(ShortName), value); }
    }

    public string UpperName
    {
        get => _upperName;
        set { if (SetProperty(ref _upperName, value)) _update(Locale, nameof(UpperName), value); }
    }
}

public sealed class CharacterSkillEditorRow : ObservableObject
{
    private readonly Action<int, string, string?> _update;
    private readonly IReadOnlyList<LocalizedSkill> _skillChoices;
    private readonly string _unlockLevelLabel;
    private string _skillId;
    private string _unlockLevel;

    public CharacterSkillEditorRow(
        CharacterDraftSkillSlot slot,
        IReadOnlyList<LocalizedSkill> skillChoices,
        string unlockLevelLabel,
        Action<int, string, string?> update)
    {
        Slot = slot.Slot;
        Path = slot.Path;
        _skillId = slot.SkillId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        _unlockLevel = slot.UnlockLevel?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        _skillChoices = skillChoices;
        _unlockLevelLabel = unlockLevelLabel;
        _update = update;
    }

    public int Slot { get; }
    public CharacterSkillPath Path { get; }
    public string PathLabel => Path.ToString();
    public IReadOnlyList<LocalizedSkill> SkillChoices => _skillChoices;
    public string UnlockLevelLabel => _unlockLevelLabel;

    public string SkillId
    {
        get => _skillId;
        set
        {
            if (!SetProperty(ref _skillId, value)) return;
            OnPropertyChanged(nameof(SelectedSkill));
            _update(Slot, nameof(SkillId), value);
        }
    }

    public LocalizedSkill? SelectedSkill
    {
        get => int.TryParse(_skillId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? _skillChoices.FirstOrDefault(choice => choice.Id == unchecked((uint)id))
            : null;
        set => SkillId = value is null ? string.Empty : unchecked((int)value.Id).ToString(CultureInfo.InvariantCulture);
    }

    public string UnlockLevel
    {
        get => _unlockLevel;
        set { if (SetProperty(ref _unlockLevel, value)) _update(Slot, nameof(UnlockLevel), value); }
    }

    public decimal? UnlockLevelValue
    {
        get => decimal.TryParse(_unlockLevel, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
        set => UnlockLevel = value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }
}

public sealed class CharacterRosterRow : ObservableObject, IDisposable
{
    private Bitmap? _uniformPortrait;
    private CharacterCatalogItem _character;
    private bool _isPortraitLoading;
    private string _locale = "en";

    public string DisplayName => DisplayNameDocument.PlainText;
    public RubyTextDocumentViewModel DisplayNameDocument => RubyTextDocumentViewModel.From(GameTextResolver.Resolve(
        GameTextParser.Parse(CharacterDisplayName.Resolve(Character, _locale)),
        Character.TextReferences ?? CharacterTextReferenceIndex.Empty, _locale));
    public string Position => WorkflowText.ForLocale(_locale, Character.Position);

    public void SetLanguage(string locale)
    {
        _locale = locale;
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(DisplayNameDocument));
        OnPropertyChanged(nameof(Position));
    }

    public CharacterRosterRow(CharacterCatalogItem character) => _character = character;

    public CharacterCatalogItem Character
    {
        get => _character;
        set
        {
            if (SetProperty(ref _character, value)) SetLanguage(_locale);
        }
    }
    public Bitmap? UniformPortrait
    {
        get => _uniformPortrait;
        set
        {
            if (ReferenceEquals(_uniformPortrait, value)) return;
            var previous = _uniformPortrait;
            _uniformPortrait = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasUniformPortrait));
            previous?.Dispose();
        }
    }
    public bool HasUniformPortrait => UniformPortrait is not null;
    public bool IsPortraitLoading
    {
        get => _isPortraitLoading;
        set => SetProperty(ref _isPortraitLoading, value);
    }
    public void Dispose() => UniformPortrait?.Dispose();
}

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private const int RosterPortraitConcurrency = 2;
    private readonly ICharacterCatalogService _catalogService;
    private readonly ICharacterCloneService _cloneService;
    private readonly ICharacterDraftService _draftService;
    private readonly ICharacterPortraitLoader? _portraitLoader;
    private CancellationTokenSource? _rosterPortraitCancellation;
    private readonly IPlayerCardAssetLoader? _playerCardAssetLoader;
    private ICharacterStatCalculator _characterStatCalculator;
    private readonly bool _loadDumpStatistics;
    private readonly Dictionary<string, Guid> _draftIdsByRosterId = new(StringComparer.Ordinal);
    private readonly IExportPlanner _exportPlanner;
    private readonly IExportExecutor _exportExecutor;
    private readonly IApplicationSettingsStore? _settingsStore;
    private readonly IModProjectStore? _projectStore;
    private readonly IVrCharaPackageService? _packageService;
    private readonly string? _recoveryRoot;
    private string _gameDumpInput = string.Empty;
    private string _activeGameDumpPath = string.Empty;
    private string _indexProgressMessage = string.Empty;
    private string _packageInput = string.Empty;
    private string _searchText = string.Empty;
    private CharacterAffinity? _selectedAffinity;
    private CharacterOrigin? _selectedOrigin;
    private string? _selectedSeries;
    private int? _selectedAcademicYear;
    private int? _selectedGender;
    private int? _selectedBodyType;
    private string? _selectedPosition;
    private int? _selectedPlayStyle;
    private int? _selectedRank;
    private int? _selectedSpecialRarity;
    private CharacterSort _selectedCharacterSort = CharacterSort.DisplayName;
    private bool _customUniformSelected;
    private bool _customShoesSelected;
    private string _statusMessage = "Select a game dump to begin.";
    private bool _isWorkspaceReady;
    private bool _isIndexing;
    private CharacterCatalogItem? _selectedCharacter;
    private CharacterRosterRow? _selectedRosterRow;
    private bool _isUpdatingRosterRows;
    private CharacterVariantSummary? _selectedVariant;
    private IReadOnlyList<CharacterVariantChoice> _techniqueVariantChoices = [];
    private CharacterVariantChoice? _selectedTechniqueVariantChoice;
    private int _playerCardLevel = 1;
    private CharacterDraft? _activeDraft;
    private Guid? _activeDraftId;
    private bool _isUpdatingActiveDraftField;
    private bool _isUpdatingBodyTypeChoice;
    private bool _isRemoveDraftConfirmationVisible;
    private WorkspaceKind _activeWorkspace = WorkspaceKind.Project;
    private WizardStep _wizardStep = WizardStep.Setup;
    private ExportPlatform _exportPlatform = ExportPlatform.Pc;
    // Delivery is the safe default for newly imported character packages. Shop
    // remains available as an explicit batch choice with its own requirements.
    private AcquisitionMode _acquisitionMode = AcquisitionMode.Delivery;
    private string _exportOutputPath = string.Empty;
    private bool _exportOutputPathGenerated;
    private bool _generateAnimationsEnabled;
    private bool _generateChrAnimations = true;
    private bool _generateEventAnimations = true;
    private bool _isExporting;
    private string _exportProgressMessage = string.Empty;
    private CancellationTokenSource? _exportCancellation;
    private ExportPlan? _currentExportPlan;
    private UiText _text = UiText.English;
    private WizardText _wizardText = WizardText.English;
    private string _selectedLanguageCode = "en";
    private LayoutDensity _layoutDensity = LayoutDensity.Regular;
    private double _rosterPaneWidth = 350;
    private double _previewPaneWidth = 300;
    private CharacterEditorSection _activeEditorSection = CharacterEditorSection.Identity;
    private CharacterLocalizationEditorRow? _selectedLocalizationEditorRow;
    private BatchEntry? _selectedBatchEntry;
    private string _draftPackagePath = string.Empty;
    private CancellationTokenSource? _indexCancellation;
    private CancellationTokenSource? _searchCancellation;
    private CancellationTokenSource? _portraitCancellation;
    private CharacterPortraitLoadResult? _standardPortraitResult;
    private CharacterPortraitLoadResult? _uniformPortraitResult;
    private Bitmap? _appearancePortrait;
    private GameDumpProfile? _playerCardAssetProfile;
    private readonly IUniformPreviewResolver? _rosterUniformResolver;
    private GameTaxonomyIndex? _gameTaxonomy;
    private readonly Dictionary<(EquipmentCategory Category, string Locale), ObservableCollection<LocalizedEquipment>>
        _appearanceEquipmentOptions = [];
    private readonly Dictionary<string, IReadOnlyList<LocalizedTeam>> _teamAssociationOptions =
        new(StringComparer.OrdinalIgnoreCase);
    private CharacterTextReferenceIndex? _gameTextReferences;
    private CancellationTokenSource? _playerCardAssetCancellation;
    private long _playerCardAssetGeneration;
    private PlayerCardAssetSet? _playerCardAssets;
    private string? _selectedPortraitDiagnosticCode;
    private IReadOnlyList<Diagnostic> _catalogDiagnostics = [];
    private IReadOnlyList<PlayerCardStatRow> _playerCardStatistics = [];
    private string _playerCardStatisticsStatus = "statistics.formula_profile_unavailable";
    private bool _arePlayerCardStatisticsAvailable;
    private bool _isUpdatingLocalizationRow;
    private bool _isUpdatingSkillRow;
    private string? _modificationSourcePath;
    private string? _lastSavedPackagePath;
    private bool _isPostSavePromptVisible;
    private string? _localesJsonPath;

    public MainWindowViewModel()
        : this(new FileSystemCharacterCatalogService(), new CharacterCloneService())
    {
    }

    public static MainWindowViewModel CreateDesktopDefault()
    {
        var previewService = new GameAssetPreviewService(new BcnG4TextureDecoder(), capacity: 2);
        var uniforms = new UniformPreviewResolver(previewService);
        return new MainWindowViewModel(
            new FileSystemCharacterCatalogService(),
            new CharacterCloneService(),
            packageService: new ZipVrCharaPackageService(),
            settingsStore: new JsonApplicationSettingsStore(DesktopStoragePaths.Settings),
            projectStore: new JsonModProjectStore(),
            recoveryRoot: DesktopStoragePaths.Recovery,
            portraitLoader: new CharacterPortraitLoader(previewService),
            playerCardAssetLoader: new PlayerCardAssetLoader(
                previewService,
                uniforms),
            rosterUniformResolver: uniforms);
    }

    public MainWindowViewModel(
        ICharacterCatalogService catalogService,
        ICharacterCloneService cloneService,
        IExportPlanner? exportPlanner = null,
        IVrCharaPackageService? packageService = null,
        IApplicationSettingsStore? settingsStore = null,
        IModProjectStore? projectStore = null,
        string? recoveryRoot = null,
        ICharacterDraftService? draftService = null,
        ICharacterPortraitLoader? portraitLoader = null,
        IPlayerCardAssetLoader? playerCardAssetLoader = null,
        GameDumpProfile? playerCardAssetProfile = null,
        ICharacterStatCalculator? characterStatCalculator = null,
        IExportExecutor? exportExecutor = null,
        IUniformPreviewResolver? rosterUniformResolver = null)
    {
        _catalogService = catalogService;
        _cloneService = cloneService;
        _draftService = draftService ?? new CharacterDraftService(cloneService);
        _portraitLoader = portraitLoader;
        _rosterUniformResolver = rosterUniformResolver;
        _playerCardAssetLoader = playerCardAssetLoader;
        _playerCardAssetProfile = playerCardAssetProfile;
        _loadDumpStatistics = characterStatCalculator is null;
        _characterStatCalculator = characterStatCalculator
            ?? new CharacterStatCalculator(new DocumentedStatFormulaProvider([]));
        _exportPlanner = exportPlanner ?? new ExportPlanner();
        _packageService = packageService;
        _exportExecutor = exportExecutor ?? new ExportExecutor(packageService);
        _settingsStore = settingsStore;
        _projectStore = projectStore;
        _recoveryRoot = recoveryRoot;
        Project = ModProjectDocument.Create("Untitled Mod");
        InitializeBatchPreviews();

        LoadGameDumpCommand = new AsyncCommand(LoadGameDumpAsync);
        AddPackageCommand = new DelegateCommand(AddPackage);
        CloneSelectedCommand = new DelegateCommand(CloneSelectedCharacter);
        CreateBlankDraftCommand = new DelegateCommand(CreateBlankDraft);
        BeginCreateCommand = new DelegateCommand(BeginCreate);
        BeginModifyCommand = new DelegateCommand(() => { });
        BeginIncorporationCommand = new DelegateCommand(BeginIncorporationFlow);
        ReturnToMainMenuCommand = new DelegateCommand(ReturnToMainMenu);
        ConfirmAddSavedPackageCommand = new DelegateCommand(AddLastSavedPackageToBatch);
        RemoveActiveDraftCommand = new DelegateCommand(RequestRemoveActiveDraft);
        ConfirmRemoveActiveDraftCommand = new DelegateCommand(RemoveActiveDraft);
        CancelRemoveActiveDraftCommand = new DelegateCommand(CancelRemoveActiveDraft);
        NavigateCommand = new DelegateCommand(parameter =>
        {
            if (parameter is WorkspaceKind workspace) ActiveWorkspace = workspace;
            else if (parameter is string text && Enum.TryParse<WorkspaceKind>(text, out var parsed))
                ActiveWorkspace = parsed;
        });
        PreviewExportCommand = new AsyncCommand(PreviewExportAsync);
        ExecuteExportCommand = new AsyncCommand(ExecuteExportAsync);
        ToggleLanguageCommand = new DelegateCommand(ToggleLanguage);
        NextWizardStepCommand = new DelegateCommand(NextWizardStep);
        PreviousWizardStepCommand = new DelegateCommand(PreviousWizardStep);
        GoToWizardStepCommand = new DelegateCommand(GoToWizardStep);
        ApplyTechniqueTemplateCommand = new DelegateCommand(ApplyTechniqueTemplateToAllVariants);
        DuplicateBatchEntryCommand = new DelegateCommand(DuplicateSelectedBatchEntry);
        ToggleBatchEntryCommand = new DelegateCommand(ToggleSelectedBatchEntry);
        RemoveBatchEntryCommand = new DelegateCommand(RemoveSelectedBatchEntry);
        MoveBatchEntryUpCommand = new DelegateCommand(() => MoveSelectedBatchEntry(-1));
        MoveBatchEntryDownCommand = new DelegateCommand(() => MoveSelectedBatchEntry(1));
        SaveDraftCommand = new AsyncCommand(SaveDraftAsync);
        OpenLocalesJsonCommand = new AsyncCommand(OpenLocalesJsonAsync);
        OpenLogCommand = new DelegateCommand(OpenLogFile);
        CancelIndexingCommand = new DelegateCommand(CancelIndexing);
        ClearCharacterFiltersCommand = new DelegateCommand(ClearCharacterFilters);
        DuplicateSelectedCharacterCommand = new DelegateCommand(DuplicateSelectedCharacter);
        DeleteSelectedCharacterCommand = new DelegateCommand(RequestDeleteSelectedCharacter);
        NavigateEditorSectionCommand = new DelegateCommand(parameter =>
        {
            if (parameter is CharacterEditorSection section) NavigateEditorSection(section);
            else if (parameter is string text
                     && Enum.TryParse<CharacterEditorSection>(text, out var parsed))
                NavigateEditorSection(parsed);
        });
        SetVerifiedLevelCommand = new DelegateCommand(parameter =>
        {
            if (parameter is string text
                && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var level)
                && level is 1 or 30 or 50 or 99)
            {
                PlayerCardLevel = level;
            }
        });
    }

    public ModProjectDocument Project { get; private set; }

    public IReadOnlyList<NavigationItem> Navigation { get; } =
    [
        new(WorkspaceKind.Project, "Project", "⌂"),
        new(WorkspaceKind.Characters, "Characters", "◉"),
        new(WorkspaceKind.Batch, "Batch", "▤"),
        new(WorkspaceKind.Export, "Export", "⇧"),
    ];

    public IReadOnlyList<ExportPlatform> ExportPlatforms { get; } = Enum.GetValues<ExportPlatform>();
    public IReadOnlyList<AcquisitionMode> AcquisitionModes { get; } =
        [AcquisitionMode.Shop, AcquisitionMode.Delivery];

    public IReadOnlyList<string> DraftAcquisitionMethods { get; } = ["Shop", "Delivery"];
    public IReadOnlyList<CharacterAffinity> CharacterAffinities { get; } =
        Enum.GetValues<CharacterAffinity>().Where(affinity => affinity != CharacterAffinity.Unknown).ToArray();
    public IReadOnlyList<CharacterOrigin> CharacterOrigins { get; } = Enum.GetValues<CharacterOrigin>();
    public IReadOnlyList<CharacterSort> CharacterSorts { get; } = Enum.GetValues<CharacterSort>();
    public IReadOnlyList<CharacterPosition> CharacterPositions { get; } =
        Enum.GetValues<CharacterPosition>().Where(position => position != CharacterPosition.Unknown).ToArray();

    public string GameDumpInput
    {
        get => _gameDumpInput;
        set => SetProperty(ref _gameDumpInput, value);
    }

    public string ActiveGameDumpPath
    {
        get => _activeGameDumpPath;
        private set => SetProperty(ref _activeGameDumpPath, value);
    }

    public string IndexProgressMessage
    {
        get => _indexProgressMessage;
        private set { if (SetProperty(ref _indexProgressMessage, value)) OnPropertyChanged(nameof(BusyMessage)); }
    }

    public string PackageInput
    {
        get => _packageInput;
        set => SetProperty(ref _packageInput, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value)) ScheduleSearch();
        }
    }

    public CharacterAffinity? SelectedAffinity
    {
        get => _selectedAffinity;
        set
        {
            if (SetProperty(ref _selectedAffinity, value))
            {
                OnPropertyChanged(nameof(SelectedAffinityFilterChoice));
                ScheduleSearch();
            }
        }
    }

    public CharacterOrigin? SelectedOrigin
    {
        get => _selectedOrigin;
        set { if (SetProperty(ref _selectedOrigin, value)) ScheduleSearch(); }
    }

    public string? SelectedSeries
    {
        get => _selectedSeries;
        set { if (SetProperty(ref _selectedSeries, value)) ScheduleSearch(); }
    }

    public int? SelectedAcademicYear
    {
        get => _selectedAcademicYear;
        set { if (SetProperty(ref _selectedAcademicYear, value)) ScheduleSearch(); }
    }

    public int? SelectedGender
    {
        get => _selectedGender;
        set { if (SetProperty(ref _selectedGender, value)) ScheduleSearch(); }
    }

    public int? SelectedBodyType
    {
        get => _selectedBodyType;
        set { if (SetProperty(ref _selectedBodyType, value)) ScheduleSearch(); }
    }

    public string? SelectedPosition
    {
        get => _selectedPosition;
        set { if (SetProperty(ref _selectedPosition, value)) ScheduleSearch(); }
    }

    public int? SelectedPlayStyle
    {
        get => _selectedPlayStyle;
        set { if (SetProperty(ref _selectedPlayStyle, value)) ScheduleSearch(); }
    }

    public int? SelectedRank
    {
        get => _selectedRank;
        set { if (SetProperty(ref _selectedRank, value)) ScheduleSearch(); }
    }

    public int? SelectedSpecialRarity
    {
        get => _selectedSpecialRarity;
        set { if (SetProperty(ref _selectedSpecialRarity, value)) ScheduleSearch(); }
    }

    public IReadOnlyList<IdentityChoice> CharacterSortChoices => CharacterSorts.Select(value => new IdentityChoice(value.ToString(),
        Workflow(value switch { CharacterSort.DisplayName => "Name", CharacterSort.Id => "ID", CharacterSort.OriginGame => "Origin game", _ => value.ToString() }))).ToArray();
    public IdentityChoice? SelectedCharacterSortChoice
    {
        get => CharacterSortChoices.FirstOrDefault(choice => choice.Value == SelectedCharacterSort.ToString());
        set { if (value is not null && Enum.TryParse<CharacterSort>(value.Value, out var sort)) SelectedCharacterSort = sort; }
    }
    public IReadOnlyList<IdentityChoice> CharacterAffinityFilterChoices => CharacterAffinities
        .Select(value => new IdentityChoice(value.ToString(), ResolveAffinityName(value))).ToArray();
    public IdentityChoice? SelectedAffinityFilterChoice
    {
        get => CharacterAffinityFilterChoices.FirstOrDefault(choice => choice.Value == SelectedAffinity?.ToString());
        set { if (value is not null && Enum.TryParse<CharacterAffinity>(value.Value, out var affinity)) SelectedAffinity = affinity; }
    }

    public IReadOnlyList<string> SeriesOptions => Characters
        .Select(character => character.Series)
        .Where(value => !string.IsNullOrWhiteSpace(value) && value != "Unknown")
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public IReadOnlyList<int> AcademicYearOptions => DistinctBaseValues(metadata => metadata.AcademicYear);
    private string UnknownAcademicYearLabel => Workflow("Unknown");
    public IReadOnlyList<int> GenderOptions => DistinctBaseValues(metadata => metadata.Gender);
    public IReadOnlyList<int> BodyTypeOptions => CharacterBodyTypeCatalog.Values;
    public IReadOnlyList<IdentityChoice> BodyTypeChoices => BodyTypeOptions
        .Concat(ParseNullableInt(ActiveDraft?.Fields.GetValueOrDefault("Identity.BodyType")) is { } active
            ? [active]
            : [])
        .Distinct()
        .Order()
        .Select((value, index) => new IdentityChoice(
            value.ToString(CultureInfo.InvariantCulture),
            index.ToString(CultureInfo.InvariantCulture)))
        .ToArray();
    public IReadOnlyList<string> PositionOptions => Characters
        .Select(character => character.Position)
        .Where(value => !string.IsNullOrWhiteSpace(value) && value != "Unknown")
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();
    public IReadOnlyList<int> PlayStyleOptions => DistinctVariantValues(variant => variant.PlayStyle);
    public IReadOnlyList<int> GrowthOptions => DistinctVariantValues(variant => variant.Growth);
    public IReadOnlyList<int> RankOptions => DistinctVariantValues(variant => variant.Rank);
    public IReadOnlyList<int> AbilityBoardOptions => DistinctVariantValues(variant => variant.AbilityBoardId);
    public IReadOnlyList<int> SpecialRarityOptions => DistinctVariantValues(variant => variant.SpecialRarity);
    public IReadOnlyList<LocalizedSkill> SkillChoices => BuildSkillChoices();

    public CharacterSort SelectedCharacterSort
    {
        get => _selectedCharacterSort;
        set
        {
            if (SetProperty(ref _selectedCharacterSort, value))
            {
                OnPropertyChanged(nameof(SelectedCharacterSortChoice));
                ScheduleSearch();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _localizedWorkflowStatus = null;
            SetProperty(ref _statusMessage, value);
            _isErrorStatus = false;
            OnPropertyChanged(nameof(ErrorStatusMessage));
        }
    }

    private bool _isErrorStatus;
    public string ErrorStatusMessage => _isErrorStatus ? StatusMessage : string.Empty;

    public void SetUserErrorStatusMessage(string message)
    {
        StatusMessage = message;
        _isErrorStatus = true;
        OnPropertyChanged(nameof(ErrorStatusMessage));
    }

    public bool IsExporting
    {
        get => _isExporting;
        private set { if (SetProperty(ref _isExporting, value)) NotifyOperationStateChanged(); }
    }

    public string ExportProgressMessage
    {
        get => _exportProgressMessage;
        private set { if (SetProperty(ref _exportProgressMessage, value)) OnPropertyChanged(nameof(BusyMessage)); }
    }

    public string CancelExportLabel => Workflow("Cancel");

    public void CancelExport()
    {
        _indexCancellation?.Cancel();
        _planningCancellation?.Cancel();
        _exportCancellation?.Cancel();
        if (IsIndexing) IndexProgressMessage = Workflow("Cancelling…");
        else ExportProgressMessage = Workflow("Cancelling…");
    }

    public string LogButtonLabel => Workflow("Open log");

    public bool IsWorkspaceReady
    {
        get => _isWorkspaceReady;
        private set
        {
            if (SetProperty(ref _isWorkspaceReady, value))
            {
                OnPropertyChanged(nameof(IsOnboardingVisible));
                OnPropertyChanged(nameof(ShowActionChoice));
                OnPropertyChanged(nameof(CanGoNext));
                OnPropertyChanged(nameof(IsCreationChoiceVisible));
                OnPropertyChanged(nameof(IsActionChoiceVisible));
                OnPropertyChanged(nameof(IsMainMenuVisible));
                OnPropertyChanged(nameof(IsIncorporationVisible));
                OnPropertyChanged(nameof(ForwardActionLabel));
                OnPropertyChanged(nameof(CanAdvanceWorkflow));
                OnPropertyChanged(nameof(ShowWorkflowNavigation));
                OnPropertyChanged(nameof(CanGoBack));
            }
        }
    }

    public bool IsOnboardingVisible => !IsWorkspaceReady;
    public bool IsMainMenuVisible => IsWorkspaceReady && ActiveWorkspace == WorkspaceKind.Project && WizardStep == WizardStep.Setup;
    public string ForwardActionLabel => IsIncorporationVisible ? WizardText.Export : WizardText.Next;
    public bool CanAdvanceWorkflow => IsIncorporationVisible ? CanStartExport : CanGoNext;
    public bool ShowWorkflowNavigation => !IsMainMenuVisible;
    public bool IsIncorporationVisible => IsWorkspaceReady && ActiveWorkspace == WorkspaceKind.Batch && WizardStep == WizardStep.Setup;
    public bool IsPostSavePromptVisible { get => _isPostSavePromptVisible; private set { if (SetProperty(ref _isPostSavePromptVisible, value)) NotifyOperationStateChanged(); } }
    public bool HasModificationSource => !string.IsNullOrWhiteSpace(_modificationSourcePath);
    public bool ShowActionChoice => false;
    public bool IsCreationChoiceVisible => false;
    public bool IsActionChoiceVisible => false;

    private void BeginCreate()
    {
        BeginCreateFlow();
    }

    public ICommand BeginModifyCommand { get; }
    public ICommand BeginIncorporationCommand { get; }
    public ICommand ReturnToMainMenuCommand { get; }
    public ICommand ConfirmAddSavedPackageCommand { get; }

    public void BeginCreateFlow()
    {
        if (!CanInteract) return;
        if (!_resumeEditor || ActiveDraft is null)
        {
            SelectedCharacter = null;
            _activeDraftId = null;
            ActiveDraft = null;
            ResetModificationContext();
            ResetCharacterSearch();
        }
        ActiveWorkspace = WorkspaceKind.Characters;
        WizardStep = ActiveDraft is null ? WizardStep.Character : _resumeWizardStep;
        _resumeEditor = true;
    }

    public void BeginIncorporationFlow()
    {
        if (!CanInteract) return;
        AcquisitionMode = AcquisitionMode.Delivery;
        RefreshBatchPreviews();
        ActiveWorkspace = WorkspaceKind.Batch;
        WizardStep = WizardStep.Setup;
    }

    public Task LoadModificationAsync(string path) => LoadModificationWithPickerAsync(() => Task.FromResult<string?>(path));

    public void ReturnToMainMenu()
    {
        if (IsBusy) return;
        if (IsPostSavePromptVisible) _resumeEditor = false;
        else if (WizardStep != WizardStep.Setup) _resumeEditor = ActiveDraft is not null;
        IsPostSavePromptVisible = false;
        if (WizardStep != WizardStep.Setup) _resumeWizardStep = WizardStep;
        ActiveWorkspace = WorkspaceKind.Project;
        WizardStep = WizardStep.Setup;
    }

    public void ConfirmAddSavedPackage() => AddLastSavedPackageToBatch();
    public void AddLastSavedPackageToBatch()
    {
        if (IsBusy) return;
        _resumeEditor = false;
        IsPostSavePromptVisible = false;
        if (!string.IsNullOrWhiteSpace(_lastSavedPackagePath)) { PackageInput = _lastSavedPackagePath; AddPackage(); }
    }

    public bool IsIndexing
    {
        get => _isIndexing;
        private set { if (SetProperty(ref _isIndexing, value)) NotifyOperationStateChanged(); }
    }

    public WorkspaceKind ActiveWorkspace
    {
        get => _activeWorkspace;
        set
        {
            if (SetProperty(ref _activeWorkspace, value))
            {
                OnPropertyChanged(nameof(IsProjectWorkspace));
                OnPropertyChanged(nameof(IsCharactersWorkspace));
                OnPropertyChanged(nameof(IsBatchWorkspace));
                OnPropertyChanged(nameof(IsExportWorkspace));
                OnPropertyChanged(nameof(IsResearchWorkspace));
                OnPropertyChanged(nameof(IsMainMenuVisible));
                OnPropertyChanged(nameof(IsIncorporationVisible));
                OnPropertyChanged(nameof(ForwardActionLabel));
                OnPropertyChanged(nameof(CanAdvanceWorkflow));
                OnPropertyChanged(nameof(ShowWorkflowNavigation));
            }
        }
    }

    public WizardStep WizardStep
    {
        get => _wizardStep;
        private set
        {
            if (!SetProperty(ref _wizardStep, value)) return;
            OnPropertyChanged(nameof(IsSetupStep));
            OnPropertyChanged(nameof(IsCharacterStep));
            OnPropertyChanged(nameof(IsDetailsStep));
            OnPropertyChanged(nameof(IsAttributesStep));
            OnPropertyChanged(nameof(IsSkillsStep));
            OnPropertyChanged(nameof(IsAppearanceStep));
            OnPropertyChanged(nameof(IsAcquisitionStep));
            OnPropertyChanged(nameof(IsReviewStep));
            OnPropertyChanged(nameof(CanGoNext));
            OnPropertyChanged(nameof(CanGoBack));
            OnPropertyChanged(nameof(ShowActionChoice));
            OnPropertyChanged(nameof(IsCreationChoiceVisible));
            OnPropertyChanged(nameof(IsActionChoiceVisible));
            OnPropertyChanged(nameof(IsMainMenuVisible));
            OnPropertyChanged(nameof(IsIncorporationVisible));
            OnPropertyChanged(nameof(ForwardActionLabel));
            OnPropertyChanged(nameof(CanAdvanceWorkflow));
            OnPropertyChanged(nameof(ShowWorkflowNavigation));
        }
    }

    public bool IsSetupStep => WizardStep == WizardStep.Setup;
    public bool IsCharacterStep => WizardStep == WizardStep.Character;
    public bool IsDetailsStep => WizardStep == WizardStep.Details;
    public bool IsAttributesStep => WizardStep == WizardStep.Attributes;
    public bool IsSkillsStep => WizardStep == WizardStep.Skills;
    public bool IsAppearanceStep => WizardStep == WizardStep.Appearance;
    public bool IsAcquisitionStep => WizardStep == WizardStep.Acquisition;
    public bool IsReviewStep => WizardStep == WizardStep.Review;
    public bool CanGoBack => CanInteract && (WizardStep != WizardStep.Setup || (IsWorkspaceReady && ActiveWorkspace == WorkspaceKind.Batch));
    public bool CanGoNext => CanInteract && (WizardStep switch
    {
        WizardStep.Setup => IsWorkspaceReady && ActiveWorkspace != WorkspaceKind.Batch,
        WizardStep.Character => HasSelectedCharacter,
        WizardStep.Review => false,
        _ => HasActiveDraft,
    });

    private static readonly WizardStep[] WizardSteps =
        [WizardStep.Setup, WizardStep.Character, WizardStep.Details, WizardStep.Attributes, WizardStep.Skills, WizardStep.Appearance, WizardStep.Review];

    private void NextWizardStep()
    {
        if (!CanGoNext) return;
        if (WizardStep == WizardStep.Character && ActiveDraft is null)
        {
            CloneSelectedCharacter();
            if (ActiveDraft is null) return;
        }
        var index = Array.IndexOf(WizardSteps, WizardStep);
        if (index < 0 || index >= WizardSteps.Length - 1) return;
        WizardStep = WizardSteps[index + 1];
    }

    private void PreviousWizardStep()
    {
        if (WizardStep == WizardStep.Setup) { if (IsWorkspaceReady) ReturnToMainMenu(); return; }
        if (!CanGoBack) return;
        if (WizardStep == WizardStep.Character || (WizardStep == WizardStep.Details && HasModificationSource))
        {
            ReturnToMainMenu();
            return;
        }
        var index = Array.IndexOf(WizardSteps, WizardStep);
        if (index <= 0) { ReturnToMainMenu(); return; }
        WizardStep = WizardSteps[index - 1];
    }

    private void GoToWizardStep(object? parameter)
    {
        var step = parameter is WizardStep typed
            ? typed
            : parameter is string text && Enum.TryParse<WizardStep>(text, out var parsed) ? parsed : (WizardStep)(-1);
        if (!CanInteract || Array.IndexOf(WizardSteps, step) < 0) return;
        if (step > WizardStep.Character && ActiveDraft is null) return;
        if (step > WizardStep && !IsWorkspaceReady) return;
        if (step == WizardStep.Character)
        {
            OnPropertyChanged(nameof(IsCreationChoiceVisible));
            OnPropertyChanged(nameof(IsActionChoiceVisible));
        }
        WizardStep = step;
    }

    public bool IsProjectWorkspace => ActiveWorkspace == WorkspaceKind.Project;
    public bool IsCharactersWorkspace => ActiveWorkspace == WorkspaceKind.Characters;
    public bool IsBatchWorkspace => ActiveWorkspace == WorkspaceKind.Batch;
    public bool IsExportWorkspace => ActiveWorkspace == WorkspaceKind.Export;
    public bool IsResearchWorkspace => ActiveWorkspace == WorkspaceKind.Research;

    public CharacterCatalogItem? SelectedCharacter
    {
        get => _selectedCharacter;
        set
        {
            if (!ReferenceEquals(value, _selectedCharacter) && !ConfirmEditorReplacement(() => SelectedCharacter = value))
            {
                OnPropertyChanged(nameof(SelectedCharacter));
                OnPropertyChanged(nameof(SelectedRosterRow));
                return;
            }
            if (SetProperty(ref _selectedCharacter, value))
            {
                if (value is not null)
                    GlobalLog.Info("character_selected", new Dictionary<string, object?> { ["id"] = value.Id, ["name"] = value.DisplayName });
                var rosterRow = value is null
                    ? null
                    : RosterRows.FirstOrDefault(row => row.Character.Id == value.Id);
                if (!ReferenceEquals(_selectedRosterRow, rosterRow))
                {
                    _selectedRosterRow = rosterRow;
                    OnPropertyChanged(nameof(SelectedRosterRow));
                }
                if (value?.Variants is { Count: > 0 } variants)
                {
                    SelectedVariant = variants.FirstOrDefault(HasCompletePrimarySkills) ?? variants[0];
                    SetTechniqueVariantChoices(variants);
                }
                else if (ActiveDraft is null)
                {
                    SelectedVariant = null;
                    SetTechniqueVariantChoices([]);
                }
                SelectProjectDraft(value);
                OnPropertyChanged(nameof(HasSelectedCharacter));
                OnPropertyChanged(nameof(CanGoNext));
                OnPropertyChanged(nameof(ShowsOriginalOnly));
                OnPropertyChanged(nameof(ShowsCharacterComparison));
                OnPropertyChanged(nameof(SelectedPortraitSummary));
                OnPropertyChanged(nameof(SelectedVariants));
                OnPropertyChanged(nameof(CanDeleteSelectedCharacter));
                NotifyPlayerCardChanged();
                SchedulePortraitLoad(value);
                SchedulePlayerCardAssetLoad(value, SelectedVariant);
            }
        }
    }

    public CharacterRosterRow? SelectedRosterRow
    {
        get => _selectedRosterRow;
        set
        {
            if (!ReferenceEquals(value, _selectedRosterRow) && !ConfirmEditorReplacement(() => SelectedRosterRow = value))
            {
                OnPropertyChanged(nameof(SelectedRosterRow));
                return;
            }
            // Avalonia can briefly report a null selection while a filtered list is rebuilt.
            // Keep the active character until the replacement rows have been installed.
            if (value is null && _isUpdatingRosterRows) return;
            if (SetProperty(ref _selectedRosterRow, value))
                SelectedCharacter = value?.Character;
        }
    }

    public bool HasSelectedCharacter => SelectedCharacter is not null;
    public bool CanDeleteSelectedCharacter =>
        SelectedCharacter?.Origin is CharacterOrigin.Custom or CharacterOrigin.ImportedPackage
        && _activeDraftId is not null;
    public string SelectedPortraitSummary => SelectedCharacter?.PortraitMetadata is { } metadata
        ? $"{metadata.TextureCount} textures · {metadata.PayloadFormat} · {metadata.Width}×{metadata.Height}"
        : "Unresolved";
    public IReadOnlyList<CharacterVariantSummary> SelectedVariants => SelectedCharacter?.Variants ?? [];
    public IReadOnlyList<CharacterVariantChoice> TechniqueVariantChoices => _techniqueVariantChoices;
    public bool HasMultipleTechniqueVariants => _techniqueVariantChoices.Count > 1;

    public CharacterVariantChoice? SelectedTechniqueVariantChoice
    {
        get => _selectedTechniqueVariantChoice;
        set
        {
            if (!SetProperty(ref _selectedTechniqueVariantChoice, value) || value is null) return;
            var currentVariant = ActiveDraft?.Variants?
                .FirstOrDefault(variant =>
                    variant.SourceParameterId == value.Variant.ParameterId
                    && (variant.Gameplay.SpecialRarity ?? 0) == value.Variant.SpecialRarity);
            var variant = currentVariant is null
                ? value.Variant
                : value.Variant with
                {
                    Affinity = ParseAffinity(currentVariant.Gameplay.Affinity, value.Variant.Affinity),
                    MainPosition = currentVariant.Gameplay.MainPosition ?? value.Variant.MainPosition,
                    SubPosition = currentVariant.Gameplay.SubPosition ?? value.Variant.SubPosition,
                    PlayStyle = currentVariant.Gameplay.PlayStyle ?? value.Variant.PlayStyle,
                    Growth = currentVariant.Gameplay.Growth ?? value.Variant.Growth,
                    Rank = currentVariant.Gameplay.Rank ?? value.Variant.Rank,
                    AbilityBoardId = currentVariant.Gameplay.AbilityBoardId ?? value.Variant.AbilityBoardId,
                    SpecialRarity = currentVariant.Gameplay.SpecialRarity ?? value.Variant.SpecialRarity,
                    SkillSlots = currentVariant.Skills.Slots
                        .Select(slot => new CharacterSkillSlot(slot.SkillId ?? 0, slot.UnlockLevel ?? 0))
                        .ToArray(),
                };
            SelectedVariant = variant;
            ApplyTechniqueVariant(variant);
        }
    }

    private static CharacterAffinity ParseAffinity(string value, CharacterAffinity fallback) =>
        Enum.TryParse<CharacterAffinity>(value, true, out var affinity) ? affinity : fallback;
    public Bitmap? SelectedPortrait => _standardPortraitResult?.Bitmap;

    public Bitmap? PlayerCardBackPortrait => _standardPortraitResult?.Bitmap;
    public Bitmap? PlayerCardFrontPortrait => _uniformPortraitResult?.Bitmap;
    public Bitmap? AppearanceBackPortrait => StandardPortraitPreview ?? PlayerCardBackPortrait;
    public Bitmap? AppearanceFrontPortrait => UniformPortraitPreview ?? PlayerCardFrontPortrait;
    public Bitmap? AppearancePortrait => _appearancePortrait ?? PlayerCardFrontPortrait;
    public bool HasLayeredAppearance => _appearancePortrait is null
        && (AppearanceBackPortrait is not null || AppearanceFrontPortrait is not null);
    public bool ShowAppearancePortrait => !HasLayeredAppearance;
    public Bitmap? PlayerCardPositionIcon => _playerCardAssets?.PositionIcon;
    public Bitmap? PlayerCardGenderIcon => _playerCardAssets?.GenderIcon;
    public Bitmap? PlayerCardBodyTypeIcon => _playerCardAssets?.BodyTypeIcon;
    public Bitmap? PlayerCardUniform => _playerCardAssets?.Uniform;
    public bool HasPlayerCardPositionIcon => PlayerCardPositionIcon is not null;
    public bool HasPlayerCardGenderIcon => PlayerCardGenderIcon is not null;
    public bool HasPlayerCardBodyTypeIcon => PlayerCardBodyTypeIcon is not null;
    public bool ShowPlayerCardPositionId => !HasPlayerCardPositionIcon;
    public bool ShowPlayerCardGenderId => !HasPlayerCardGenderIcon;
    public bool ShowPlayerCardBodyTypeId => !HasPlayerCardBodyTypeIcon;
    public IReadOnlyList<string> PlayerCardAssetDiagnosticCodes =>
        _playerCardAssets?.DiagnosticCodes ?? [];

    public string? SelectedPortraitDiagnosticCode
    {
        get => _selectedPortraitDiagnosticCode;
        private set => SetProperty(ref _selectedPortraitDiagnosticCode, value);
    }

    public CharacterVariantSummary? SelectedVariant
    {
        get => _selectedVariant;
        set
        {
            if (SetProperty(ref _selectedVariant, value))
            {
                NotifyPlayerCardChanged();
                SchedulePlayerCardAssetLoad(SelectedCharacter, value);
            }
        }
    }

    public int PlayerCardLevel
    {
        get => _playerCardLevel;
        set
        {
            var normalized = Math.Max(1, value);
            if (SetProperty(ref _playerCardLevel, normalized))
            {
                OnPropertyChanged(nameof(PlayerCardLearnedSkills));
                RecalculatePlayerCardStatistics();
            }
        }
    }

    public RubyTextDocumentViewModel PlayerCardDisplayNameDocument => BuildGameTextDocument(
        SelectedCharacter is { } character ? CharacterDisplayName.Resolve(character, SelectedLanguageCode) : string.Empty);
    public string PlayerCardDisplayName => PlayerCardDisplayNameDocument.PlainText;

    public string PlayerCardShortName => BuildGameTextDocument(
        GetPlayerCardLocalization()?.ShortName ?? PlayerCardDisplayName).PlainText;

    public string PlayerCardRomanizedName => SelectedCharacter?.RomanizedNames is { Count: > 0 } names
        ? (names.GetValueOrDefault("ja") ?? names.Values.First()).FullName ?? string.Empty
        : string.Empty;

    public string PlayerCardDescription => GetPlayerCardLocalization()?.Description ?? string.Empty;
    public RubyTextDocumentViewModel PlayerCardRomanizedNameDocument => BuildGameTextDocument(PlayerCardRomanizedName);
    public RubyTextDocumentViewModel PlayerCardDescriptionDocument => RubyTextDocumentViewModel.FromParagraphs(
        GameTextResolver.Resolve(GameTextParser.Parse(PlayerCardDescription),
            SelectedCharacter?.TextReferences ?? _gameTextReferences ?? CharacterTextReferenceIndex.Empty, PlayerCardLocale));
    public CharacterAffinity PlayerCardAffinity => SelectedVariant?.Affinity
        ?? SelectedCharacter?.Affinity
        ?? CharacterAffinity.Unknown;
    public string PlayerCardAffinityName => ResolveAffinityName(PlayerCardAffinity);
    public string PlayerCardPosition => SelectedVariant is null
        ? ResolvePositionName(SelectedCharacter?.Position)
        : ResolvePositionName(SelectedVariant.MainPosition);
    public string PlayerCardSeries
    {
        get
        {
            var series = SelectedCharacter?.BaseMetadata is { } characterBase && SelectedCharacter.Taxonomy is { } taxonomy
                ? taxonomy.ResolveSeries(unchecked((uint)characterBase.SourceSeries), PlayerCardLocale)
                : SelectedCharacter?.Series;
            return series is null || series.StartsWith("Unknown", StringComparison.Ordinal) ? string.Empty : series;
        }
    }
    public bool HasPlayerCardSeries => !string.IsNullOrWhiteSpace(PlayerCardSeries);
    public int? PlayerCardGender => SelectedCharacter?.BaseMetadata?.Gender;
    public int? PlayerCardBodyType => ActiveDraftBodyType ?? SelectedCharacter?.BaseMetadata?.BodyType;
    public string PlayerCardAcademicYear => SelectedCharacter?.BaseMetadata is { AcademicYear: 0 }
        ? UnknownAcademicYearLabel
        : SelectedCharacter?.BaseMetadata is { } characterBase
            ? SelectedCharacter.Taxonomy?.ResolveAcademicYear(
            unchecked((uint)characterBase.AcademicYear), PlayerCardLocale)
            ?? characterBase.AcademicYear.ToString(CultureInfo.InvariantCulture)
            : "Unknown";

    public RubyTextDocumentViewModel ReviewDisplayNameDocument => BuildGameTextDocument(
        CharacterDisplayName.Resolve(
            GetReviewLocalization()?.LocalizedName ?? ActiveDraft?.Identity?.DisplayName ?? ActiveDraft?.DisplayName ?? string.Empty,
            GetReviewLocalization()?.RomanizedName ?? ActiveDraft?.Localization?.RomanizedName,
            SelectedLanguageCode));
    public string ReviewDisplayName => ReviewDisplayNameDocument.PlainText;

    public string ReviewSeries
    {
        get
        {
            var id = ParseNullableInt(ActiveDraft?.Fields.GetValueOrDefault("Identity.SourceSeries"));
            var series = id is { } value && _gameTaxonomy is not null
                ? _gameTaxonomy.ResolveSeries(unchecked((uint)value), SelectedLanguageCode)
                : GetActiveDraftField("Identity.SeriesName", "");
            return series.StartsWith("Unknown", StringComparison.Ordinal) ? string.Empty : series;
        }
    }
    public bool HasReviewSeries => !string.IsNullOrWhiteSpace(ReviewSeries);

    public string ReviewOriginGame => ParseNullableInt(ActiveDraft?.Fields.GetValueOrDefault("Identity.OriginGameIndex")) is { } index
        ? CharacterOriginGameCatalog.ResolveName(index, SelectedLanguageCode)
        : GetActiveDraftField("Identity.OriginGameName", "");

    public string ReviewAffinity => ResolveAffinityName(
        ActiveDraft?.Gameplay?.Affinity is { } affinity
            ? ParseAffinity(affinity, CharacterAffinity.Unknown)
            : CharacterAffinity.Unknown);

    public string ReviewMainPosition => ActiveDraft?.Gameplay?.MainPosition is { } position
        ? ResolvePositionName(position)
        : ResolvePositionName(0);

    private CharacterDraftLocalizedText? GetReviewLocalization()
    {
        if (ActiveDraft?.Localization?.Locales is not { Count: > 0 } localizations) return null;
        return localizations.GetValueOrDefault(SelectedLanguageCode)
            ?? localizations.GetValueOrDefault("en")
            ?? localizations.Values.FirstOrDefault();
    }
    public int? PlayerCardRank => SelectedVariant?.Rank;
    public int? PlayerCardSpecialRarity => SelectedVariant?.SpecialRarity;
    public string PlayerCardRarityName => SelectedVariant is { } variant
        ? (_gameTaxonomy ?? GameTaxonomyIndex.Empty).ResolveSpecialRarity(variant.SpecialRarity, SelectedLanguageCode)
        : string.Empty;

    public IReadOnlyList<PlayerCardSkillRow> PlayerCardLearnedSkills => SelectedVariant?.EnumerateMainSkillSlots()
        .Select((skill, index) => new PlayerCardSkillRow(
            index + 1,
            skill.SkillId,
            SelectedCharacter?.Taxonomy?.ResolveSkill(unchecked((uint)skill.SkillId), PlayerCardLocale)
                ?? $"Skill {unchecked((uint)skill.SkillId)}",
            skill.UnlockLevel))
        .Where(skill => skill.SkillId != 0 && skill.UnlockLevel <= PlayerCardLevel)
        .ToArray()
        ?? [];

    private string PlayerCardLocale => SelectedLanguageCode;

    private RubyTextDocumentViewModel BuildGameTextDocument(string source)
    {
        var parsed = GameTextParser.Parse(source);
        var resolved = GameTextResolver.Resolve(
            parsed,
            SelectedCharacter?.TextReferences ?? _gameTextReferences ?? CharacterTextReferenceIndex.Empty,
            PlayerCardLocale);
        return RubyTextDocumentViewModel.From(resolved);
    }

    private IReadOnlyList<LocalizedSkill> BuildSkillChoices()
    {
        if (_gameTaxonomy is null) return [];

        var localized = _gameTaxonomy.GetSkills(SelectedLanguageCode)
            .Select(skill => skill with { Name = ResolveSkillText(skill.Name) })
            .ToArray();
        var decorated = new List<LocalizedSkill>(localized.Length);
        foreach (var group in localized.GroupBy(skill => skill.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var variants = group.OrderBy(skill => skill.Id).ToArray();
            for (var index = 0; index < variants.Length; index++)
            {
                var skill = variants[index];
                var name = IsArmoredKeshin(skill.Name)
                    ? $"[KESHIN] ({Workflow("Armor")}) {skill.Name}"
                    : skill.Name;
                decorated.Add(skill with { Name = name });
            }
        }

        var result = new List<LocalizedSkill>(decorated.Count);
        foreach (var group in decorated.GroupBy(skill => skill.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var variants = group.OrderBy(skill => skill.Id).ToArray();
            for (var index = 0; index < variants.Length; index++)
            {
                var suffix = variants.Length == 1
                    ? string.Empty
                    : $" ({Workflow("Variant")} {index + 1})";
                result.Add(variants[index] with { Name = variants[index].Name + suffix });
            }
        }

        return result
            .OrderBy(skill => skill.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(skill => skill.Id)
            .ToArray();
    }

    private string ResolveSkillText(string source)
    {
        var parsed = GameTextParser.Parse(source);
        var resolved = GameTextResolver.Resolve(
            parsed,
            _gameTextReferences ?? CharacterTextReferenceIndex.Empty,
            SelectedLanguageCode);
        return string.Concat(resolved.Nodes.Select(node => node switch
        {
            GameTextLiteral literal => literal.Text,
            GameTextRuby ruby => ruby.BaseText,
            GameTextLineBreak => " ",
            GameTextCharacterReference reference => string.Empty,
            _ => string.Empty,
        })).Trim();
    }

    private static bool IsArmoredKeshin(string name) =>
        name.Contains("Keshin Armor", StringComparison.OrdinalIgnoreCase)
        || name.Contains("Keshin Armadura", StringComparison.OrdinalIgnoreCase)
        || name.Contains("Armed", StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<PlayerCardStatRow> PlayerCardStatistics => _playerCardStatistics;
    public string PlayerCardStatisticsStatus => _playerCardStatisticsStatus;
    public bool ArePlayerCardStatisticsAvailable => _arePlayerCardStatisticsAvailable;

    private CharacterLocalizedText? GetPlayerCardLocalization()
    {
        if (SelectedCharacter?.Localizations is not { Count: > 0 } localizations) return null;
        var locale = PlayerCardLocale;
        return localizations.GetValueOrDefault(locale) ?? localizations.GetValueOrDefault("en") ?? localizations.Values.First();
    }

    private void NotifyPlayerCardChanged()
    {
        OnPropertyChanged(nameof(PlayerCardDisplayName));
        OnPropertyChanged(nameof(PlayerCardDisplayNameDocument));
        OnPropertyChanged(nameof(HasPlayerCardSeries));
        OnPropertyChanged(nameof(PlayerCardShortName));
        OnPropertyChanged(nameof(PlayerCardRomanizedName));
        OnPropertyChanged(nameof(PlayerCardDescription));
        OnPropertyChanged(nameof(PlayerCardRomanizedNameDocument));
        OnPropertyChanged(nameof(PlayerCardDescriptionDocument));
        OnPropertyChanged(nameof(PlayerCardAffinity));
        OnPropertyChanged(nameof(PlayerCardAffinityName));
        OnPropertyChanged(nameof(PlayerCardPosition));
        OnPropertyChanged(nameof(PlayerCardSeries));
        OnPropertyChanged(nameof(PlayerCardGender));
        OnPropertyChanged(nameof(PlayerCardBodyType));
        OnPropertyChanged(nameof(PlayerCardAcademicYear));
        OnPropertyChanged(nameof(PlayerCardRank));
        OnPropertyChanged(nameof(PlayerCardSpecialRarity));
        OnPropertyChanged(nameof(PlayerCardRarityName));
        OnPropertyChanged(nameof(PlayerCardLearnedSkills));
        OnPropertyChanged(nameof(AppearancePortrait));
        OnPropertyChanged(nameof(HasLayeredAppearance));
        OnPropertyChanged(nameof(ShowAppearancePortrait));
        RecalculatePlayerCardStatistics();
    }

    private void RecalculatePlayerCardStatistics()
    {
        var calculation = SelectedVariant is { } variant && _playerCardAssetProfile is { } profile
            ? _characterStatCalculator is IContextualCharacterStatCalculator contextual
                ? contextual.Calculate(
                    profile.Version,
                    variant.MainPosition,
                    variant.SubPosition,
                    variant.PlayStyle,
                    variant.Growth,
                    variant.Rank,
                    new CharacterLevel(PlayerCardLevel))
                : _characterStatCalculator.Calculate(
                    profile.Version,
                    variant.Growth,
                    variant.Rank,
                    new CharacterLevel(PlayerCardLevel))
            : CharacterStatCalculation.Unavailable("statistics.formula_profile_unavailable");

        _arePlayerCardStatisticsAvailable = calculation.IsAvailable;
        _playerCardStatisticsStatus = calculation.IsAvailable
            ? "Verified table value."
            : calculation.DiagnosticCode ?? "statistics.formula_profile_unavailable";
        _playerCardStatistics = calculation.Stats is { } stats
            ?
            [
                new(CharacterStatKind.Kick, "Kick", stats.Kick),
                new(CharacterStatKind.Control, "Control", stats.Control),
                new(CharacterStatKind.Technique, "Technique", stats.Technique),
                new(CharacterStatKind.Pressure, "Pressure", stats.Pressure),
                new(CharacterStatKind.Physical, "Physical", stats.Physical),
                new(CharacterStatKind.Agility, "Agility", stats.Agility),
                new(CharacterStatKind.Intelligence, "Intelligence", stats.Intelligence),
            ]
            : [];
        OnPropertyChanged(nameof(ArePlayerCardStatisticsAvailable));
        OnPropertyChanged(nameof(PlayerCardStatisticsStatus));
        OnPropertyChanged(nameof(PlayerCardStatistics));
    }

    public CharacterDraft? ActiveDraft
    {
        get => _activeDraft;
        private set
        {
            var previous = _activeDraft;
            if (SetProperty(ref _activeDraft, value))
            {
                InvalidateExportPlan();
                OnPropertyChanged(nameof(HasActiveDraft));
                OnPropertyChanged(nameof(ShowsOriginalOnly));
                OnPropertyChanged(nameof(ShowsCharacterComparison));
                OnPropertyChanged(nameof(ActiveDraftDisplayName));
                OnPropertyChanged(nameof(ActiveDraftSymbolicId));
                OnPropertyChanged(nameof(ActiveDraftSourceCharacterId));
                OnPropertyChanged(nameof(ActiveDraftFields));
                OnPropertyChanged(nameof(ActiveDraftSeriesChoice));
                OnPropertyChanged(nameof(ActiveDraftOriginGameChoice));
                OnPropertyChanged(nameof(ActiveDraftGenderChoice));
                OnPropertyChanged(nameof(ActiveDraftAcademicYearChoice));
                OnPropertyChanged(nameof(ActiveDraftTeamAssociationChoice));
                if (previous?.SymbolicId != value?.SymbolicId)
                {
                    _customUniformSelected = false;
                    _customShoesSelected = false;
                    _localesJsonPath = null;
                    OnPropertyChanged(nameof(LocalesJsonPath));
                    OnPropertyChanged(nameof(AppearanceModelOptions));
                    OnPropertyChanged(nameof(AppearanceUniformOptions));
                    OnPropertyChanged(nameof(AppearanceShoesOptions));
                    OnPropertyChanged(nameof(AppearanceGloveOptions));
                    OnPropertyChanged(nameof(TeamAssociationOptions));
                }
                if (previous?.SymbolicId != value?.SymbolicId)
                    _savedDraft = value is null ? null : _savedDrafts.GetValueOrDefault(value.SymbolicId);
                NotifyReadinessChanged();
                NotifyActiveDraftEditorProperties();
                NotifyReviewChanged();
                RefreshAppearancePortrait();
                if (!_isUpdatingLocalizationRow) RebuildLocalizationEditorRows();
                if (!_isUpdatingSkillRow) RebuildSkillEditorRows();
            }
        }
    }

    public bool HasActiveDraft => ActiveDraft is not null;
    public bool ShowsOriginalOnly => HasSelectedCharacter && !HasActiveDraft;
    public bool ShowsCharacterComparison => HasSelectedCharacter && HasActiveDraft;

    public bool IsRemoveDraftConfirmationVisible
    {
        get => _isRemoveDraftConfirmationVisible;
        private set => SetProperty(ref _isRemoveDraftConfirmationVisible, value);
    }

    public string ActiveDraftDisplayName
    {
        get => ActiveDraft?.DisplayName ?? string.Empty;
        set
        {
            if (ActiveDraft is null || string.Equals(ActiveDraft.DisplayName, value, StringComparison.Ordinal)) return;
            ActiveDraft = _draftService.Update(ActiveDraft, "Identity.DisplayName", value);
            if (_activeDraftId is { } draftId)
            {
                Project.UpdateDraft(draftId, ActiveDraft);
                UpdateDraftRosterItem(draftId, ActiveDraft);
            }
            QueueRecoverySave();
        }
    }

    public string ActiveDraftSymbolicId => ActiveDraft?.SymbolicId ?? string.Empty;
    public string ActiveDraftSourceCharacterId => ActiveDraft?.SourceCharacterId ?? string.Empty;
    public IReadOnlyDictionary<string, string?> ActiveDraftFields =>
        ActiveDraft?.Fields ?? new Dictionary<string, string?>();
    public IReadOnlyList<IdentityChoice> IdentitySeriesChoices => Characters
        .Where(character => character.BaseMetadata is not null)
        .GroupBy(character => character.BaseMetadata!.SourceSeries)
        .Select(group => new IdentityChoice(
            group.Key.ToString(CultureInfo.InvariantCulture),
            group.Select(character => character.Series).FirstOrDefault(series => !string.IsNullOrWhiteSpace(series))
                ?? $"Series {group.Key}"))
        .OrderBy(choice => choice.Label, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public IReadOnlyList<IdentityChoice> IdentityGenderChoices => new[] { 1, 2, 5 }
        .Select(value => new IdentityChoice(
            value.ToString(CultureInfo.InvariantCulture),
            Workflow(CharacterGenderCatalog.ResolveName(value, "en"))))
        .ToArray();

    public IReadOnlyList<IdentityChoice> IdentityOriginGameChoices =>
        Enumerable.Range(CharacterOriginGameCatalog.FirstAssociationIndex,
                CharacterOriginGameCatalog.LastAssociationIndex - CharacterOriginGameCatalog.FirstAssociationIndex + 1)
            .Select(index => new IdentityChoice(index.ToString(CultureInfo.InvariantCulture),
                CharacterOriginGameCatalog.ResolveName(index, SelectedLanguageCode)))
            .ToArray();

    public IReadOnlyList<IdentityChoice> IdentityAcademicYearChoices => Characters
        .Where(character => character.BaseMetadata is not null)
        .GroupBy(character => character.BaseMetadata!.AcademicYear)
        .Select(group => new IdentityChoice(
            group.Key.ToString(CultureInfo.InvariantCulture),
            group.First().Taxonomy?.ResolveAcademicYear(unchecked((uint)group.Key), PlayerCardLocale)
                ?? (group.Key == 0 ? UnknownAcademicYearLabel : $"Academic year {group.Key}")))
        .OrderBy(choice => choice.Label, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public IdentityChoice? ActiveDraftSeriesChoice
    {
        get => FindIdentityChoice(IdentitySeriesChoices, "Identity.SourceSeries");
        set => UpdateIdentityChoice(value, "Identity.SourceSeries", "Identity.SeriesName");
    }

    public IdentityChoice? ActiveDraftOriginGameChoice
    {
        get => FindIdentityChoice(IdentityOriginGameChoices, "Identity.OriginGameIndex");
        set => UpdateIdentityChoice(value, "Identity.OriginGameIndex", "Identity.OriginGameName");
    }

    public IdentityChoice? ActiveDraftGenderChoice
    {
        get => FindIdentityChoice(IdentityGenderChoices, "Identity.Gender");
        set => UpdateIdentityChoice(value, "Identity.Gender", "Identity.GenderName");
    }

    public IdentityChoice? ActiveDraftAcademicYearChoice
    {
        get => FindIdentityChoice(IdentityAcademicYearChoices, "Identity.AcademicYear");
        set => UpdateIdentityChoice(value, "Identity.AcademicYear", "Identity.AcademicYearName");
    }

    public IReadOnlyList<LocalizedTeam> TeamAssociationOptions
    {
        get
        {
            if (_teamAssociationOptions.TryGetValue(SelectedLanguageCode, out var options))
                return options;
            options = _gameTaxonomy?.GetTeams(SelectedLanguageCode) ?? [];
            _teamAssociationOptions[SelectedLanguageCode] = options;
            return options;
        }
    }

    public LocalizedTeam? ActiveDraftTeamAssociationChoice
    {
        get
        {
            var value = int.TryParse(
                ActiveDraft?.Fields.GetValueOrDefault("Identity.TeamAssociation1"),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsed)
                ? parsed
                : (int?)null;
            return value is { } id
                ? TeamAssociationOptions.FirstOrDefault(team => team.Id == id)
                : null;
        }
        set
        {
            if (value is not null)
                UpdateActiveDraftField("Identity.TeamAssociation1", value.Id.ToString(CultureInfo.InvariantCulture));
        }
    }

    public string ActiveDraftAffinity
    {
        get => ActiveDraft?.Gameplay?.Affinity ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.Affinity", value);
    }

    public IReadOnlyList<CharacterAffinity> AffinityCategories { get; } =
        [CharacterAffinity.Neutral, CharacterAffinity.Wind, CharacterAffinity.Forest,
            CharacterAffinity.Fire, CharacterAffinity.Earth];

    public CharacterAffinity ActiveDraftAffinityCategory
    {
        get => Enum.TryParse<CharacterAffinity>(ActiveDraft?.Gameplay?.Affinity, out var affinity)
            ? affinity : CharacterAffinity.Neutral;
        set => UpdateActiveDraftField("Gameplay.Affinity", value.ToString());
    }

    public IReadOnlyList<IdentityChoice> AffinityChoices => AffinityCategories
        .Select(value => new IdentityChoice(value.ToString(), ResolveAffinityName(value)))
        .ToArray();

    public IdentityChoice? ActiveDraftAffinityChoice
    {
        get
        {
            var affinity = ParseAffinity(ActiveDraft?.Gameplay?.Affinity ?? string.Empty, CharacterAffinity.Neutral);
            return AffinityChoices.FirstOrDefault(choice => choice.Value == affinity.ToString());
        }
        set
        {
            if (value is not null)
                UpdateActiveDraftField("Gameplay.Affinity", value.Value);
        }
    }

    public IReadOnlyList<CharacterRegistrationProfile> RegistrationProfiles { get; } =
        Enum.GetValues<CharacterRegistrationProfile>();

    public CharacterRegistrationProfile ActiveDraftRegistrationProfile
    {
        get => ActiveDraft?.Gameplay?.RegistrationProfile ?? CharacterRegistrationProfile.Standard;
        set => UpdateActiveDraftField("Gameplay.RegistrationProfile", value.ToString());
    }

    public bool UsesFunctionalBankProfile =>
        ActiveDraftRegistrationProfile is CharacterRegistrationProfile.FunctionalBank;

    public string FunctionalBankReferenceDataRoot
    {
        get => Project.FunctionalBankReferenceDataRoot ?? string.Empty;
        set
        {
            Project.SetFunctionalBankReferenceDataRoot(value);
            InvalidateExportPlan();
            OnPropertyChanged();
            QueueRecoverySave();
        }
    }

    public string ActiveDraftPlayStyle
    {
        get => ActiveDraft?.Gameplay?.PlayStyle?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.PlayStyle", value);
    }

    public int? ActiveDraftPlayStyleValue
    {
        get => ActiveDraft?.Gameplay?.PlayStyle;
        set => UpdateActiveDraftField("Gameplay.PlayStyle", value?.ToString(CultureInfo.InvariantCulture));
    }

    public string ActiveDraftGrowth
    {
        get => ActiveDraft?.Gameplay?.Growth?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.Growth", value);
    }

    public int? ActiveDraftGrowthValue
    {
        get => ActiveDraft?.Gameplay?.Growth;
        set => UpdateActiveDraftField("Gameplay.Growth", value?.ToString(CultureInfo.InvariantCulture));
    }

    public string ActiveDraftRank
    {
        get => ActiveDraft?.Gameplay?.Rank?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.Rank", value);
    }

    public int? ActiveDraftRankValue
    {
        get => ActiveDraft?.Gameplay?.Rank;
        set => UpdateActiveDraftField("Gameplay.Rank", value?.ToString(CultureInfo.InvariantCulture));
    }

    public string ActiveDraftAbilityBoardId
    {
        get => ActiveDraft?.Gameplay?.AbilityBoardId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.AbilityBoardId", value);
    }

    public int? ActiveDraftAbilityBoardIdValue
    {
        get => ActiveDraft?.Gameplay?.AbilityBoardId;
        set => UpdateActiveDraftField("Gameplay.AbilityBoardId", value?.ToString(CultureInfo.InvariantCulture));
    }

    public string ActiveDraftSpecialRarity
    {
        get => ActiveDraft?.Gameplay?.SpecialRarity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.SpecialRarity", value);
    }

    public int? ActiveDraftSpecialRarityValue
    {
        get => ActiveDraft?.Gameplay?.SpecialRarity;
        set => UpdateActiveDraftField("Gameplay.SpecialRarity", value?.ToString(CultureInfo.InvariantCulture));
    }

    public string ActiveDraftMainPosition
    {
        get => ActiveDraft?.Gameplay?.MainPosition?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.MainPosition", value);
    }

    public IReadOnlyList<CharacterPosition> PositionCategories { get; } =
        [CharacterPosition.Goalkeeper, CharacterPosition.Forward,
            CharacterPosition.Midfielder, CharacterPosition.Defender];

    public CharacterPosition ActiveDraftMainPositionCategory
    {
        get => CharacterPositionCatalog.Resolve(ActiveDraft?.Gameplay?.MainPosition ?? 0);
        set => UpdateActiveDraftField("Gameplay.MainPosition", ((int)value).ToString(CultureInfo.InvariantCulture));
    }

    public CharacterPosition ActiveDraftMainPositionValue
    {
        get => ActiveDraftMainPositionCategory;
        set => ActiveDraftMainPositionCategory = value;
    }

    public string ActiveDraftSubPosition
    {
        get => ActiveDraft?.Gameplay?.SubPosition?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        set => UpdateActiveDraftField("Gameplay.SubPosition", value);
    }

    public CharacterPosition ActiveDraftSubPositionCategory
    {
        get => CharacterPositionCatalog.Resolve(ActiveDraft?.Gameplay?.SubPosition ?? 0);
        set => UpdateActiveDraftField("Gameplay.SubPosition", ((int)value).ToString(CultureInfo.InvariantCulture));
    }

    public CharacterPosition ActiveDraftSubPositionValue
    {
        get => ActiveDraftSubPositionCategory;
        set => ActiveDraftSubPositionCategory = value;
    }

    public IReadOnlyList<IdentityChoice> PositionChoices => PositionCategories
        .Select(value => new IdentityChoice(
            value.ToString(),
            ResolvePositionName((int)value)))
        .ToArray();

    public IdentityChoice? ActiveDraftMainPositionChoice
    {
        get => FindPositionChoice(ActiveDraft?.Gameplay?.MainPosition);
        set => UpdatePositionChoice(value, "Gameplay.MainPosition");
    }

    public IdentityChoice? ActiveDraftSubPositionChoice
    {
        get => FindPositionChoice(ActiveDraft?.Gameplay?.SubPosition);
        set => UpdatePositionChoice(value, "Gameplay.SubPosition");
    }

    public string? ActiveDraftMainPositionDiagnostic =>
        GetActiveDraftDiagnostic("Gameplay.MainPosition");

    public string? ActiveDraftSubPositionDiagnostic =>
        GetActiveDraftDiagnostic("Gameplay.SubPosition");

    public string ActiveDraftHeadModelPath
    {
        get => ActiveDraft?.Models?.HeadModelPath ?? string.Empty;
        set => UpdateActiveDraftField("Models.HeadModelPath", value);
    }

    public string ActiveDraftHeadModelDisplayPath =>
        FormatPathForDisplay(ActiveDraftHeadModelPath);

    public string ActiveDraftBodyModelPath
    {
        get => ActiveDraft?.Models?.BodyModelPath ?? string.Empty;
        set => UpdateActiveDraftField("Models.BodyModelPath", value);
    }

    public int? ActiveDraftBodyType => ParseNullableInt(
        ActiveDraft?.Fields.GetValueOrDefault("Identity.BodyType"));

    public IdentityChoice? ActiveDraftBodyTypeChoice
    {
        get => ActiveDraftBodyType is { } value
            ? BodyTypeChoices.FirstOrDefault(choice => choice.Value == value.ToString(CultureInfo.InvariantCulture))
            : null;
        set => SetActiveDraftBodyType(value);
    }

    public string? ActiveDraftBodyTypeDiagnostic => GetActiveDraftDiagnostic("Identity.BodyType");

    public void SetActiveDraftBodyType(IdentityChoice? choice)
    {
        if (choice is null
            || _isUpdatingBodyTypeChoice
            || string.Equals(
                ActiveDraftBodyType?.ToString(CultureInfo.InvariantCulture),
                choice.Value,
                StringComparison.Ordinal))
            return;

        _isUpdatingBodyTypeChoice = true;
        try
        {
            UpdateActiveDraftField("Identity.BodyType", choice.Value);
        }
        finally
        {
            _isUpdatingBodyTypeChoice = false;
        }
    }

    public string ActiveDraftSkinColor
    {
        get
        {
            var value = ActiveDraft?.Models?.SkinColorRgba;
            return value is { Length: 8 } ? $"#{value[..6]}" : "#FFE4D0";
        }
        set
        {
            var compact = value.Trim().TrimStart('#');
            if (compact.Length != 6 || !uint.TryParse(compact, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)) return;
            var alpha = ActiveDraft?.Models?.SkinColorRgba is { Length: 8 } current ? current[6..] : "FF";
            UpdateActiveDraftField("Models.SkinColorRgba", $"{compact.ToUpperInvariant()}{alpha}");
        }
    }

    public IReadOnlyList<int> AppearanceModelOptions => new[]
    {
        (int?)0,
        ActiveDraft?.Models?.UniformModel,
        ActiveDraft?.Models?.ShoesModel,
        ActiveDraft?.Models?.GloveModel,
    }.Where(value => value is not null).Select(value => value!.Value).Distinct().OrderBy(value => value).ToArray();
    public IReadOnlyList<int> ChestSizeOptions { get; } = [0, 1, 2];
    public IReadOnlyList<LocalizedEquipment> AppearanceUniformOptions => GetAppearanceEquipment(EquipmentCategory.Uniform);
    public IReadOnlyList<LocalizedEquipment> AppearanceShoesOptions => GetAppearanceEquipment(EquipmentCategory.Shoes);
    public IReadOnlyList<LocalizedEquipment> AppearanceGloveOptions => GetAppearanceEquipment(EquipmentCategory.Gloves);
    private bool _isUpdatingEquipmentChoice;

    public LocalizedEquipment? ActiveDraftUniformChoice
    {
        get => _customUniformSelected || !string.IsNullOrWhiteSpace(ActiveDraft?.Models?.UniformModelPath)
            ? AppearanceUniformOptions.FirstOrDefault(option => option.IsCustomOption)
            : FindAppearanceEquipment(EquipmentCategory.Uniform, ActiveDraft?.Models?.UniformModel);
        set
        {
            if (_isUpdatingEquipmentChoice || value is null || value == ActiveDraftUniformChoice) return;
            _isUpdatingEquipmentChoice = true;
            try
            {
                if (value.IsCustomOption)
                {
                    _customUniformSelected = true;
                    OnPropertyChanged(nameof(ActiveDraftUniformChoice));
                    OnPropertyChanged(nameof(CanSelectCustomUniform));
                    OnPropertyChanged(nameof(ActiveDraftUniformModelDisplayPath));
                    return;
                }
                _customUniformSelected = false;
                OnPropertyChanged(nameof(CanSelectCustomUniform));
                ActiveDraftUniformModelPath = null;
                ActiveDraftUniformModel = value.Id;
                OnPropertyChanged(nameof(AppearanceUniformOptions));
            }
            finally { _isUpdatingEquipmentChoice = false; }
        }
    }
    public LocalizedEquipment? ActiveDraftShoesChoice
    {
        get => _customShoesSelected || !string.IsNullOrWhiteSpace(ActiveDraftShoesModelPath)
            ? AppearanceShoesOptions.FirstOrDefault(option => option.IsCustomOption)
            : FindAppearanceEquipment(EquipmentCategory.Shoes, ActiveDraft?.Models?.ShoesModel);
        set
        {
            if (_isUpdatingEquipmentChoice || value is null || value == ActiveDraftShoesChoice) return;
            _isUpdatingEquipmentChoice = true;
            try
            {
                if (value.IsCustomOption)
                {
                    _customShoesSelected = true;
                    OnPropertyChanged(nameof(ActiveDraftShoesChoice));
                    OnPropertyChanged(nameof(CanSelectCustomShoes));
                    return;
                }
                _customShoesSelected = false;
                OnPropertyChanged(nameof(CanSelectCustomShoes));
                ActiveDraftShoesModelPath = null;
                ActiveDraftShoesModel = value.Id;
            }
            finally { _isUpdatingEquipmentChoice = false; }
        }
    }
    public string? ActiveDraftShoesModelPath
    {
        get => ActiveDraft?.Models?.ShoesModelPath;
        set
        {
            if (!string.Equals(value, ActiveDraft?.Models?.ShoesModelPath, StringComparison.Ordinal))
                UpdateActiveDraftField("Models.ShoesModelPath", value);
        }
    }
    public string ActiveDraftShoesModelDisplayPath => FormatPathForDisplay(ActiveDraftShoesModelPath ?? string.Empty);
    public LocalizedEquipment? ActiveDraftGloveChoice
    {
        get => FindAppearanceEquipment(EquipmentCategory.Gloves, ActiveDraft?.Models?.GloveModel);
        set { if (value is not null) ActiveDraftGloveModel = value.Id; }
    }
    public int? ActiveDraftUniformModel { get => ActiveDraft?.Models?.UniformModel; set { if (value != ActiveDraft?.Models?.UniformModel) UpdateActiveDraftField("Models.UniformModel", value?.ToString(CultureInfo.InvariantCulture)); } }
    public string? ActiveDraftUniformModelPath
    {
        get => ActiveDraft?.Models?.UniformModelPath;
        set
        {
            if (!string.Equals(value, ActiveDraft?.Models?.UniformModelPath, StringComparison.Ordinal))
            {
                UpdateActiveDraftField("Models.UniformModelPath", value);
            }
        }
    }
    public string ActiveDraftUniformModelDisplayPath => FormatPathForDisplay(ActiveDraftUniformModelPath ?? string.Empty);
    public bool CanSelectCustomUniform => _customUniformSelected || !string.IsNullOrWhiteSpace(ActiveDraftUniformModelPath);
    public bool CanSelectCustomShoes => _customShoesSelected || !string.IsNullOrWhiteSpace(ActiveDraftShoesModelPath);
    public int? ActiveDraftShoesModel { get => ActiveDraft?.Models?.ShoesModel; set { if (value != ActiveDraft?.Models?.ShoesModel) UpdateActiveDraftField("Models.ShoesModel", value?.ToString(CultureInfo.InvariantCulture)); } }
    public int? ActiveDraftGloveModel { get => ActiveDraft?.Models?.GloveModel; set { if (value != ActiveDraft?.Models?.GloveModel) UpdateActiveDraftField("Models.GloveModel", value?.ToString(CultureInfo.InvariantCulture)); } }
    public bool ActiveDraftForceKit
    {
        get => (ActiveDraft?.Models?.ForceKit ?? 0) != 0;
        set
        {
            if (value == ((ActiveDraft?.Models?.ForceKit ?? 0) != 0)) return;
            UpdateActiveDraftField("Models.ForceKit", value ? "1" : "0");
            OnPropertyChanged(nameof(AppearanceUniformOptions));
            OnPropertyChanged(nameof(CanSelectCustomUniform));
        }
    }
    public bool ActiveDraftUniformCollarOpen
    {
        get => (ActiveDraft?.Models?.UniformCollarOpen ?? 0) != 0;
        set
        {
            if (value != ((ActiveDraft?.Models?.UniformCollarOpen ?? 0) != 0))
                UpdateActiveDraftField("Models.UniformCollarOpen", value ? "1" : "0");
        }
    }
    public int? ActiveDraftChestSize { get => ActiveDraft?.Models?.ChestSize; set { if (value != ActiveDraft?.Models?.ChestSize) UpdateActiveDraftField("Models.ChestSize", value?.ToString(CultureInfo.InvariantCulture)); } }

    private IReadOnlyList<LocalizedEquipment> GetAppearanceEquipment(EquipmentCategory category)
    {
        var key = (category, SelectedLanguageCode);
        if (!_appearanceEquipmentOptions.TryGetValue(key, out var options))
        {
            options = new ObservableCollection<LocalizedEquipment>(_gameTaxonomy?.GetEquipment(SelectedLanguageCode, category) ?? []);
            if (!options.Any(option => option.Id == 0))
                options.Insert(0, new LocalizedEquipment(0, category, BuildEquipmentFallbackName(category, 0), "0x00000000"));
            if (category is EquipmentCategory.Shoes or EquipmentCategory.Uniform)
                options.Add(new LocalizedEquipment(int.MinValue, category, WizardText.CustomUniform, "custom", IsCustomOption: true));
            _appearanceEquipmentOptions[key] = options;
        }
        var current = category switch
        {
            EquipmentCategory.Uniform => ActiveDraft?.Models?.UniformModel,
            EquipmentCategory.Shoes => ActiveDraft?.Models?.ShoesModel,
            EquipmentCategory.Gloves => ActiveDraft?.Models?.GloveModel,
            _ => null,
        };
        if (current is { } id && !options.Any(option => option.Id == id))
            options.Add(new LocalizedEquipment(id, category, BuildEquipmentFallbackName(category, id), $"0x{unchecked((uint)id):X8}"));
        return options;
    }

    private LocalizedEquipment? FindAppearanceEquipment(EquipmentCategory category, int? id) =>
        id is { } value
            ? GetAppearanceEquipment(category).FirstOrDefault(option => option.Id == value)
            : null;

    private string BuildEquipmentFallbackName(EquipmentCategory category, int id) => id == 0
        ? category == EquipmentCategory.Shoes
            ? Workflow("Default")
            : Workflow("Unequipped")
        : $"{category switch
        {
            EquipmentCategory.Uniform => Workflow("Uniform"),
            EquipmentCategory.Shoes => Workflow("Shoes"),
            _ => Workflow("Gloves"),
        }} (0x{unchecked((uint)id):X8})";

    public string ActiveDraftStandardPortraitPath
    {
        get => ActiveDraft?.Assets?.StandardPortraitPath ?? string.Empty;
        set => UpdateActiveDraftField("Assets.StandardPortraitPath", value);
    }

    public string ActiveDraftStandardPortraitDisplayPath =>
        FormatPathForDisplay(ActiveDraftStandardPortraitPath);

    public string ActiveDraftUniformPortraitPath
    {
        get => ActiveDraft?.Assets?.UniformPortraitPath ?? string.Empty;
        set => UpdateActiveDraftField("Assets.UniformPortraitPath", value);
    }

    public string ActiveDraftUniformPortraitDisplayPath =>
        FormatPathForDisplay(ActiveDraftUniformPortraitPath);

    public UniformPortraitFallback ActiveDraftUniformFallback
    {
        get => ActiveDraft?.Assets?.UniformFallback ?? UniformPortraitFallback.Transparent;
        set => UpdateActiveDraftField("Assets.UniformFallback", value.ToString());
    }

    public IReadOnlyList<UniformPortraitFallback> UniformPortraitFallbacks { get; } =
        Enum.GetValues<UniformPortraitFallback>();

    public string ActiveDraftLocalizedName
    {
        get => ActiveDraft?.Localization?.LocalizedName ?? string.Empty;
        set => UpdateActiveDraftField("Localization.LocalizedName", value);
    }

    public string ActiveDraftRomanizedName
    {
        get => ActiveDraft?.Localization?.RomanizedName ?? string.Empty;
        set => UpdateActiveDraftField("Localization.RomanizedName", value);
    }

    public string ActiveDraftAcquisitionMethod
    {
        get => ActiveDraft?.Acquisition?.Method ?? string.Empty;
        set => UpdateActiveDraftField("Acquisition.Method", value);
    }

    public string ActiveDraftAcquisitionSource
    {
        get => ActiveDraft?.Acquisition?.Source ?? string.Empty;
        set => UpdateActiveDraftField("Acquisition.Source", value);
    }

    private void UpdateActiveDraftField(string field, string? value)
    {
        if (ActiveDraft is null) return;
        if (IsHumanReadablePathValue(field, value)) return;
        if (_isUpdatingActiveDraftField) return;
        if (string.Equals(
                ActiveDraft.Fields.GetValueOrDefault(field),
                value,
                StringComparison.Ordinal))
            return;

        _isUpdatingActiveDraftField = true;
        try
        {
            var updated = _draftService.Update(ActiveDraft, field, value);
            updated = SyncGameplayFieldToSelectedVariant(updated, field, value);
            ActiveDraft = updated;
            if (_activeDraftId is { } draftId)
            {
                Project.UpdateDraft(draftId, ActiveDraft);
                UpdateDraftRosterItem(draftId, ActiveDraft);
            }
            if (field is "Identity.BodyType" or "Identity.Gender" or "Models.UniformModel" or "Models.ChestSize" or "Models.SkinColorRgba")
            {
                NotifyPlayerCardChanged();
                SchedulePlayerCardAssetLoad(SelectedCharacter, SelectedVariant);
            }
            QueueRecoverySave();
        }
        finally
        {
            _isUpdatingActiveDraftField = false;
        }
    }

    private void PersistActiveDraft()
    {
        if (ActiveDraft is { } draft && _activeDraftId is { } draftId)
            Project.UpdateDraft(draftId, draft);
    }

    private CharacterDraft SyncGameplayFieldToSelectedVariant(
        CharacterDraft draft,
        string field,
        string? value)
    {
        if (draft.Variants is not { Count: > 0 } variants
            || field is "Gameplay.RegistrationProfile")
            return draft;

        var selected = _selectedTechniqueVariantChoice?.Variant;
        var selectedIndex = selected is null
            ? 0
            : variants
                .Select((variant, index) => (variant, index))
                .FirstOrDefault(item => item.variant.SourceParameterId == selected.ParameterId
                    && (item.variant.Gameplay.SpecialRarity ?? 0) == selected.SpecialRarity)
                .index;
        if ((uint)selectedIndex >= (uint)variants.Count)
            selectedIndex = 0;

        var current = variants[selectedIndex];
        var gameplay = field switch
        {
            "Gameplay.Affinity" => current.Gameplay with { Affinity = value ?? string.Empty },
            "Gameplay.MainPosition" => current.Gameplay with { MainPosition = ParseNullableInt(value) },
            "Gameplay.SubPosition" => current.Gameplay with { SubPosition = ParseNullableInt(value) },
            "Gameplay.PlayStyle" => current.Gameplay with { PlayStyle = ParseNullableInt(value) },
            "Gameplay.Growth" => current.Gameplay with { Growth = ParseNullableInt(value) },
            "Gameplay.Rank" => current.Gameplay with { Rank = ParseNullableInt(value) },
            "Gameplay.AbilityBoardId" => current.Gameplay with { AbilityBoardId = ParseNullableInt(value) },
            "Gameplay.SpecialRarity" => current.Gameplay with { SpecialRarity = ParseNullableInt(value) },
            _ => current.Gameplay,
        };
        if (ReferenceEquals(gameplay, current.Gameplay)) return draft;
        var updatedVariants = variants.ToArray();
        updatedVariants[selectedIndex] = current with { Gameplay = gameplay };
        return draft with { Variants = updatedVariants };
    }

    private static int? ParseNullableInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    private IdentityChoice? FindIdentityChoice(
        IReadOnlyList<IdentityChoice> choices,
        string field) => choices.FirstOrDefault(choice =>
        string.Equals(choice.Value, ActiveDraft?.Fields.GetValueOrDefault(field), StringComparison.Ordinal));

    private IdentityChoice? FindPositionChoice(int? position) => position is { } value
        ? PositionChoices.FirstOrDefault(choice => choice.Value == CharacterPositionCatalog.Resolve(value).ToString())
        : null;

    private void UpdatePositionChoice(IdentityChoice? choice, string field)
    {
        if (choice is not null
            && Enum.TryParse<CharacterPosition>(choice.Value, out var position))
        {
            UpdateActiveDraftField(field, ((int)position).ToString(CultureInfo.InvariantCulture));
        }
    }

    private string FormatPathForDisplay(string path)
    {
        if (TryGetExtractedPackagePath(path, out var packagePath))
            return $"{WizardText.ExtractedFromPackage} · {packagePath}";
        return path;
    }

    private bool IsHumanReadablePathValue(string field, string? value) =>
        field is
            ("Models.HeadModelPath"
            or "Models.BodyModelPath"
            or "Assets.StandardPortraitPath"
            or "Assets.UniformPortraitPath")
        && value is not null
        && value.StartsWith($"{WizardText.ExtractedFromPackage} · ", StringComparison.Ordinal);

    private static bool IsOperationalPath(string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && !path.Contains(" · ", StringComparison.Ordinal);

    private static string? ResolveDraftPortraitPath(CharacterDraft draft)
    {
        var candidates = new[]
        {
            draft.Assets?.StandardPortraitPath,
            draft.Fields.GetValueOrDefault("Assets.StandardPortraitSourcePath"),
            draft.Fields.GetValueOrDefault("Assets.PortraitContainer"),
        };
        return candidates.FirstOrDefault(path => IsOperationalPath(path)
                && Path.IsPathRooted(path)
                && File.Exists(path))
            ?? candidates.FirstOrDefault(path => IsOperationalPath(path) && Path.IsPathRooted(path))
            ?? candidates.FirstOrDefault(IsOperationalPath);
    }

    private CharacterPortraitMetadata? ResolveDraftPortraitMetadata(CharacterDraft draft)
    {
        var source = Characters.FirstOrDefault(character => character.Id == draft.SourceCharacterId);
        return source is not null
            && string.Equals(ResolveDraftPortraitPath(draft), source.PortraitResourcePath, StringComparison.Ordinal)
            && string.Equals(ResolveDraftUniformPortraitPath(draft), source.PortraitResourcePath, StringComparison.Ordinal)
            ? source.PortraitMetadata
            : null;
    }

    private static string? ResolveDraftStandardPortraitPath(CharacterDraft draft) =>
        FirstOperationalPath(
            draft.Assets?.StandardPortraitPath,
            draft.Fields.GetValueOrDefault("Assets.StandardPortraitSourcePath"),
            draft.Fields.GetValueOrDefault("Assets.PortraitContainer"));

    private static string? ResolveDraftUniformPortraitPath(CharacterDraft draft) =>
        FirstOperationalPath(
            draft.Assets?.UniformPortraitPath,
            draft.Fields.GetValueOrDefault("Assets.UniformPortraitSourcePath"),
            ResolveDraftStandardPortraitPath(draft));

    private static string? FirstOperationalPath(params string?[] candidates) =>
        candidates.FirstOrDefault(IsOperationalPath);

    private static IReadOnlyList<CharacterVariantSummary>? DraftVariantSummaries(CharacterDraft draft) =>
        draft.Variants?.Select(variant => new CharacterVariantSummary(
            variant.SourceParameterId,
            0,
            ParseAffinity(variant.Gameplay.Affinity, CharacterAffinity.Unknown),
            variant.Gameplay.MainPosition ?? 0,
            variant.Gameplay.SubPosition ?? 0,
            variant.Gameplay.PlayStyle ?? 0,
            variant.Gameplay.Growth ?? 0,
            variant.Gameplay.Rank ?? 0,
            variant.Gameplay.AbilityBoardId ?? 0,
            variant.Skills.Slots
                .Select(slot => new CharacterSkillSlot(slot.SkillId ?? 0, slot.UnlockLevel ?? 0))
                .ToArray(),
            variant.Gameplay.SpecialRarity ?? 0))
        .ToArray();

    private static bool TryGetExtractedPackagePath(string path, out string packagePath)
    {
        packagePath = string.Empty;
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) return false;

        var relative = Path.GetRelativePath(Path.GetTempPath(), Path.GetFullPath(path))
            .Replace(Path.DirectorySeparatorChar, '/')
            .Replace(Path.AltDirectorySeparatorChar, '/');
        const string marker = "VictoryTool/vrchara/";
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!relative.StartsWith(marker, comparison)) return false;

        var afterSession = relative[marker.Length..];
        var separator = afterSession.IndexOf('/');
        if (separator <= 0 || separator == afterSession.Length - 1) return false;
        packagePath = afterSession[(separator + 1)..];
        return true;
    }

    private void UpdateIdentityChoice(
        IdentityChoice? choice,
        string valueField,
        string labelField)
    {
        if (choice is null || ActiveDraft is null
            || string.Equals(ActiveDraft.Fields.GetValueOrDefault(valueField), choice.Value, StringComparison.Ordinal))
            return;

        UpdateActiveDraftField(valueField, choice.Value);
        UpdateActiveDraftField(labelField, choice.Label);
    }

    private void UpdateLocalizationRow(string locale, string field, string? value)
    {
        _isUpdatingLocalizationRow = true;
        try
        {
            UpdateActiveDraftField($"Localization.{locale}.{field}", value);
        }
        finally
        {
            _isUpdatingLocalizationRow = false;
        }
    }

    private void RebuildLocalizationEditorRows()
    {
        LocalizationEditorRows.Clear();
        if (ActiveDraft is null) return;
        var localization = ActiveDraft.Localization ?? new CharacterDraftLocalization(
            null, null, GameLocaleCatalog.CreateEmptyLocalizations());
        var source = Characters.FirstOrDefault(character => character.Id == ActiveDraft.SourceCharacterId);
        if (source is not null) localization = CharacterLocalizationMapper.FillJapaneseNameFallback(localization, source);
        foreach (var locale in GameLocaleCatalog.SupportedCharacterLocales)
        {
            localization.Locales.TryGetValue(locale, out var text);
            var row = new CharacterLocalizationEditorRow(
                locale,
                text ?? new CharacterDraftLocalizedText(null, null, null, null),
                UpdateLocalizationRow);
            row.SetApplicationLanguage(SelectedLanguageCode);
            LocalizationEditorRows.Add(row);
        }
        SelectedLocalizationEditorRow = LocalizationEditorRows.FirstOrDefault(
            row => string.Equals(row.Locale, SelectedLanguageCode, StringComparison.OrdinalIgnoreCase))
            ?? LocalizationEditorRows.FirstOrDefault();
    }

    private void UpdateSkillRow(int slot, string field, string? value)
    {
        _isUpdatingSkillRow = true;
        try
        {
            UpdateActiveDraftField($"Skills.Slot{slot}.{field}", value);
        }
        finally
        {
            _isUpdatingSkillRow = false;
        }
        SyncSelectedTechniqueVariant();
    }

    private void SetTechniqueVariantChoices(
        IReadOnlyList<CharacterVariantSummary> variants,
        CharacterVariantSummary? selected = null) =>
        RefreshTechniqueVariantLabels(variants.Where(HasCompletePrimarySkills).ToArray(), selected);

    private static bool HasCompletePrimarySkills(CharacterVariantSummary variant) =>
        variant.SkillSlots.Count >= CharacterVariantSummary.MainSkillSlotCount
        && variant.EnumerateMainSkillSlots().All(slot => slot.SkillId != 0);

    private void RefreshTechniqueVariantLabels(
        IReadOnlyList<CharacterVariantSummary> variants,
        CharacterVariantSummary? selected)
    {
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        _techniqueVariantChoices = variants.Select(variant =>
        {
            var rarity = (_gameTaxonomy ?? GameTaxonomyIndex.Empty).ResolveSpecialRarity(variant.SpecialRarity, SelectedLanguageCode);
            var count = occurrences.GetValueOrDefault(rarity) + 1;
            occurrences[rarity] = count;
            return new CharacterVariantChoice(variant, count == 1 ? rarity : $"{rarity} ({count})");
        }).ToArray();
        OnPropertyChanged(nameof(TechniqueVariantChoices));
        OnPropertyChanged(nameof(HasMultipleTechniqueVariants));
        var selectedVariant = selected ?? variants.FirstOrDefault();
        var choice = _techniqueVariantChoices.FirstOrDefault(item =>
            selectedVariant is not null && SameVariant(item.Variant, selectedVariant))
            ?? _techniqueVariantChoices.FirstOrDefault();
        SetProperty(ref _selectedTechniqueVariantChoice, choice, nameof(SelectedTechniqueVariantChoice));
    }

    private static bool SameVariant(CharacterVariantSummary left, CharacterVariantSummary right) =>
        left.ParameterId == right.ParameterId
        && left.SpecialRarity == right.SpecialRarity;

    private void SetTechniqueVariantChoicesFromDraft(CharacterDraft? draft)
    {
        if (draft is null)
        {
            SetTechniqueVariantChoices([]);
            return;
        }

        // Legacy packages may not have a Variants array yet. Keep their primary
        // technique row editable instead of presenting an empty selector.
        var storedVariants = draft.Variants is { Count: > 0 } authoredVariants
            ? authoredVariants
            : [new CharacterDraftVariant(
                draft.Fields.TryGetValue("Gameplay.ParameterId", out var parameterId)
                    && int.TryParse(parameterId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedParameterId)
                    ? parsedParameterId
                    : 0,
                draft.Gameplay ?? new CharacterDraftGameplay("Unknown", null, null),
                draft.Skills ?? CharacterDraftSkills.FromLegacyFields(draft.Fields))];
        var variants = CharacterRarityCatalog.OrderForRuntime(storedVariants) ?? storedVariants;

        var summaries = variants.Select(variant => new CharacterVariantSummary(
            variant.SourceParameterId,
            0,
            ParseAffinity(variant.Gameplay.Affinity, CharacterAffinity.Unknown),
            variant.Gameplay.MainPosition ?? 0,
            variant.Gameplay.SubPosition ?? 0,
            variant.Gameplay.PlayStyle ?? 0,
            variant.Gameplay.Growth ?? 0,
            variant.Gameplay.Rank ?? 0,
            variant.Gameplay.AbilityBoardId ?? 0,
            variant.Skills.Slots
                .Select(slot => new CharacterSkillSlot(slot.SkillId ?? 0, slot.UnlockLevel ?? 0))
                .ToArray(),
            variant.Gameplay.SpecialRarity ?? 0)).ToArray();
        SetTechniqueVariantChoices(summaries, summaries.FirstOrDefault());
    }

    private string ResolveAffinityName(CharacterAffinity affinity) => Workflow(affinity switch
    {
        CharacterAffinity.Neutral => "Neutral",
        CharacterAffinity.Wind => "Wind",
        CharacterAffinity.Forest => "Forest",
        CharacterAffinity.Fire => "Fire",
        CharacterAffinity.Earth => "Earth",
        _ => "Unknown",
    });

    private string ResolvePositionName(int position) => Workflow(CharacterPositionCatalog.Resolve(position) switch
    {
        CharacterPosition.Goalkeeper => "Goalkeeper",
        CharacterPosition.Forward => "Forward",
        CharacterPosition.Midfielder => "Midfielder",
        CharacterPosition.Defender => "Defender",
        _ => "Unknown",
    });

    private string ResolvePositionName(string? position) => position?.ToLowerInvariant() switch
    {
        "goalkeeper" or "portero" => ResolvePositionName((int)CharacterPosition.Goalkeeper),
        "forward" or "delantero" => ResolvePositionName((int)CharacterPosition.Forward),
        "midfielder" or "centrocampista" => ResolvePositionName((int)CharacterPosition.Midfielder),
        "defender" or "defensa" => ResolvePositionName((int)CharacterPosition.Defender),
        _ => ResolvePositionName(0),
    };

    private void ApplyTechniqueVariant(CharacterVariantSummary variant)
    {
        if (ActiveDraft is null) return;
        var fields = new Dictionary<string, string?>(ActiveDraft.Fields, StringComparer.Ordinal)
        {
            ["Gameplay.ParameterId"] = variant.ParameterId.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.BaseId"] = variant.BaseId.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.Affinity"] = variant.Affinity.ToString(),
            ["Gameplay.MainPosition"] = variant.MainPosition.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.SubPosition"] = variant.SubPosition.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.PlayStyle"] = variant.PlayStyle.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.Growth"] = variant.Growth.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.Rank"] = variant.Rank.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.AbilityBoardId"] = variant.AbilityBoardId.ToString(CultureInfo.InvariantCulture),
            ["Gameplay.SpecialRarity"] = variant.SpecialRarity.ToString(CultureInfo.InvariantCulture),
        };
        var skillSlots = CharacterDraftSkills.Empty.Slots.ToArray();
        for (var index = 0; index < skillSlots.Length && index < variant.SkillSlots.Count; index++)
        {
            var skill = variant.SkillSlots[index];
            skillSlots[index] = skillSlots[index] with
            {
                SkillId = skill.SkillId,
                UnlockLevel = skill.UnlockLevel,
            };
            fields[$"Skills.Slot{index + 1}"] =
                $"{skill.SkillId.ToString(CultureInfo.InvariantCulture)}:{skill.UnlockLevel.ToString(CultureInfo.InvariantCulture)}";
            fields[$"Skills.Slot{index + 1}.SkillId"] = skill.SkillId.ToString(CultureInfo.InvariantCulture);
            fields[$"Skills.Slot{index + 1}.UnlockLevel"] = skill.UnlockLevel.ToString(CultureInfo.InvariantCulture);
        }

        var currentGameplay = ActiveDraft.Gameplay ?? new CharacterDraftGameplay("Neutral", null, null);
        var updated = ActiveDraft with
        {
            Fields = fields,
            Gameplay = currentGameplay with
            {
                Affinity = variant.Affinity.ToString(),
                MainPosition = variant.MainPosition,
                SubPosition = variant.SubPosition,
                PlayStyle = variant.PlayStyle,
                Growth = variant.Growth,
                Rank = variant.Rank,
                AbilityBoardId = variant.AbilityBoardId,
                SpecialRarity = variant.SpecialRarity,
            },
            Skills = new CharacterDraftSkills(skillSlots),
            IsDirty = true,
        };
        ActiveDraft = updated with { Diagnostics = _draftService.Validate(updated) };
        if (_activeDraftId is { } draftId)
            Project.UpdateDraft(draftId, ActiveDraft);
        RebuildSkillEditorRows();
        NotifyReviewChanged();
    }

    private void SyncSelectedTechniqueVariant()
    {
        if (ActiveDraft?.Variants is not { Count: > 0 } variants)
            return;
        var sourceParameterId = _selectedTechniqueVariantChoice?.Variant.ParameterId ?? variants[0].SourceParameterId;
        var specialRarity = _selectedTechniqueVariantChoice?.Variant.SpecialRarity ?? variants[0].Gameplay.SpecialRarity ?? 0;
        var updated = variants
            .Select(variant => variant.SourceParameterId == sourceParameterId
                && (variant.Gameplay.SpecialRarity ?? 0) == specialRarity
                ? variant with { Skills = ActiveDraft.Skills }
                : variant)
            .ToArray();
        ActiveDraft = ActiveDraft with { Variants = updated };
        if (_activeDraftId is { } draftId)
            Project.UpdateDraft(draftId, ActiveDraft);
        RefreshTechniqueVariantChoicesFromDraft();
    }

    private void RefreshTechniqueVariantChoicesFromDraft()
    {
        if (ActiveDraft?.Variants is not { Count: > 0 }) return;
        var currentVariant = _selectedTechniqueVariantChoice?.Variant;
        _techniqueVariantChoices = _techniqueVariantChoices
            .Select(choice =>
            {
                var draftVariant = ActiveDraft.Variants.FirstOrDefault(
                    variant => variant.SourceParameterId == choice.Variant.ParameterId
                        && (variant.Gameplay.SpecialRarity ?? 0) == choice.Variant.SpecialRarity);
                if (draftVariant is null) return choice;
                return choice with
                {
                    Variant = choice.Variant with
                    {
                        Affinity = ParseAffinity(draftVariant.Gameplay.Affinity, choice.Variant.Affinity),
                        MainPosition = draftVariant.Gameplay.MainPosition ?? choice.Variant.MainPosition,
                        SubPosition = draftVariant.Gameplay.SubPosition ?? choice.Variant.SubPosition,
                        PlayStyle = draftVariant.Gameplay.PlayStyle ?? choice.Variant.PlayStyle,
                        Growth = draftVariant.Gameplay.Growth ?? choice.Variant.Growth,
                        Rank = draftVariant.Gameplay.Rank ?? choice.Variant.Rank,
                        AbilityBoardId = draftVariant.Gameplay.AbilityBoardId ?? choice.Variant.AbilityBoardId,
                        SpecialRarity = draftVariant.Gameplay.SpecialRarity ?? choice.Variant.SpecialRarity,
                        SkillSlots = draftVariant.Skills.Slots
                            .Select(slot => new CharacterSkillSlot(slot.SkillId ?? 0, slot.UnlockLevel ?? 0))
                            .ToArray(),
                    },
                };
            })
            .ToArray();
        OnPropertyChanged(nameof(TechniqueVariantChoices));
        var selected = _techniqueVariantChoices.FirstOrDefault(
            choice => currentVariant is not null && SameVariant(choice.Variant, currentVariant));
        selected ??= _techniqueVariantChoices.FirstOrDefault(
            choice => currentVariant is not null && choice.Variant.ParameterId == currentVariant.ParameterId);
        SetProperty(ref _selectedTechniqueVariantChoice, selected, nameof(SelectedTechniqueVariantChoice));
    }

    private void ApplyTechniqueTemplateToAllVariants()
    {
        if (ActiveDraft?.Variants is not { Count: > 0 } variants) return;
        var skills = ActiveDraft.Skills ?? CharacterDraftSkills.FromLegacyFields(ActiveDraft.Fields);
        var visibleVariants = _techniqueVariantChoices
            .Select(choice => (choice.Variant.ParameterId, choice.Variant.SpecialRarity)).ToHashSet();
        ActiveDraft = ActiveDraft with
        {
            Skills = skills,
            Variants = variants.Select(variant => visibleVariants.Contains(
                (variant.SourceParameterId, variant.Gameplay.SpecialRarity ?? 0))
                    ? variant with { Skills = skills } : variant).ToArray(),
        };
        if (_activeDraftId is { } draftId)
            Project.UpdateDraft(draftId, ActiveDraft);
        RefreshTechniqueVariantChoicesFromDraft();
        RebuildSkillEditorRows();
        NotifyReviewChanged();
        SetWorkflowStatus("The technique template was applied to every variant.");
    }

    private void RebuildSkillEditorRows()
    {
        SkillEditorRows.Clear();
        if (ActiveDraft is null)
        {
            OnPropertyChanged(nameof(MainSkillEditorRows));
            OnPropertyChanged(nameof(AlternateSkillEditorRows));
            return;
        }
        var skills = ActiveDraft.Skills ?? CharacterDraftSkills.FromLegacyFields(ActiveDraft.Fields);
        foreach (var slot in skills.Slots)
            SkillEditorRows.Add(new CharacterSkillEditorRow(slot, SkillChoices, WizardText.UnlockLevel, UpdateSkillRow));
        OnPropertyChanged(nameof(MainSkillEditorRows));
        OnPropertyChanged(nameof(AlternateSkillEditorRows));
    }

    private void NotifyActiveDraftEditorProperties()
    {
        OnPropertyChanged(nameof(ActiveDraftAffinity));
        OnPropertyChanged(nameof(ActiveDraftOriginGameChoice));
        OnPropertyChanged(nameof(ActiveDraftAffinityCategory));
        OnPropertyChanged(nameof(ActiveDraftAffinityChoice));
        OnPropertyChanged(nameof(ActiveDraftMainPositionChoice));
        OnPropertyChanged(nameof(ActiveDraftSubPositionChoice));
        OnPropertyChanged(nameof(ActiveDraftRegistrationProfile));
        OnPropertyChanged(nameof(UsesFunctionalBankProfile));
        OnPropertyChanged(nameof(ActiveDraftPlayStyle));
        OnPropertyChanged(nameof(ActiveDraftPlayStyleValue));
        OnPropertyChanged(nameof(ActiveDraftGrowth));
        OnPropertyChanged(nameof(ActiveDraftGrowthValue));
        OnPropertyChanged(nameof(ActiveDraftRank));
        OnPropertyChanged(nameof(ActiveDraftRankValue));
        OnPropertyChanged(nameof(ActiveDraftAbilityBoardId));
        OnPropertyChanged(nameof(ActiveDraftAbilityBoardIdValue));
        OnPropertyChanged(nameof(ActiveDraftSpecialRarity));
        OnPropertyChanged(nameof(ActiveDraftSpecialRarityValue));
        OnPropertyChanged(nameof(ActiveDraftMainPosition));
        OnPropertyChanged(nameof(ActiveDraftMainPositionCategory));
        OnPropertyChanged(nameof(ActiveDraftSubPosition));
        OnPropertyChanged(nameof(ActiveDraftSubPositionCategory));
        OnPropertyChanged(nameof(ActiveDraftMainPositionDiagnostic));
        OnPropertyChanged(nameof(ActiveDraftSubPositionDiagnostic));
        OnPropertyChanged(nameof(ActiveDraftHeadModelPath));
        OnPropertyChanged(nameof(ActiveDraftHeadModelDisplayPath));
        OnPropertyChanged(nameof(ActiveDraftBodyModelPath));
        OnPropertyChanged(nameof(BodyTypeChoices));
        OnPropertyChanged(nameof(ActiveDraftBodyType));
        OnPropertyChanged(nameof(ActiveDraftBodyTypeChoice));
        OnPropertyChanged(nameof(ActiveDraftBodyTypeDiagnostic));
        OnPropertyChanged(nameof(ActiveDraftSkinColor));
        OnPropertyChanged(nameof(ActiveDraftUniformModel));
        OnPropertyChanged(nameof(ActiveDraftUniformModelPath));
        OnPropertyChanged(nameof(ActiveDraftUniformModelDisplayPath));
        OnPropertyChanged(nameof(ActiveDraftShoesModel));
        OnPropertyChanged(nameof(ActiveDraftShoesModelPath));
        OnPropertyChanged(nameof(ActiveDraftShoesModelDisplayPath));
        OnPropertyChanged(nameof(ActiveDraftGloveModel));
        OnPropertyChanged(nameof(ActiveDraftUniformChoice));
        OnPropertyChanged(nameof(ActiveDraftShoesChoice));
        OnPropertyChanged(nameof(ActiveDraftGloveChoice));
        OnPropertyChanged(nameof(ActiveDraftForceKit));
        OnPropertyChanged(nameof(CanSelectCustomUniform));
        OnPropertyChanged(nameof(CanSelectCustomShoes));
        OnPropertyChanged(nameof(ActiveDraftUniformCollarOpen));
        OnPropertyChanged(nameof(ActiveDraftChestSize));
        OnPropertyChanged(nameof(ActiveDraftStandardPortraitPath));
        OnPropertyChanged(nameof(ActiveDraftStandardPortraitDisplayPath));
        OnPropertyChanged(nameof(ActiveDraftUniformPortraitPath));
        OnPropertyChanged(nameof(ActiveDraftUniformPortraitDisplayPath));
        OnPropertyChanged(nameof(ActiveDraftUniformFallback));
        OnPropertyChanged(nameof(ActiveDraftLocalizedName));
        OnPropertyChanged(nameof(ActiveDraftRomanizedName));
        OnPropertyChanged(nameof(ActiveDraftAcquisitionMethod));
        OnPropertyChanged(nameof(ActiveDraftAcquisitionSource));
    }

    private void NotifyReviewChanged()
    {
        OnPropertyChanged(nameof(ReviewDisplayName));
        OnPropertyChanged(nameof(ReviewDisplayNameDocument));
        OnPropertyChanged(nameof(HasReviewSeries));
        OnPropertyChanged(nameof(ReviewSeries));
        OnPropertyChanged(nameof(ReviewOriginGame));
        OnPropertyChanged(nameof(ReviewAffinity));
        OnPropertyChanged(nameof(ReviewMainPosition));
    }

    private string? GetActiveDraftDiagnostic(string field) => ActiveDraft?.Diagnostics
        .FirstOrDefault(diagnostic => string.Equals(diagnostic.Field, field, StringComparison.Ordinal))
        ?.Message;

    public void SetUserStatusMessage(string message) => StatusMessage = message;

    private string GetActiveDraftField(string field, string fallback) =>
        ActiveDraft?.Fields.TryGetValue(field, out var value) == true && !string.IsNullOrWhiteSpace(value)
            ? value
            : fallback;

    public ExportPlatform ExportPlatform
    {
        get => _exportPlatform;
        set
        {
            if (SetProperty(ref _exportPlatform, value))
                InvalidateExportPlan();
        }
    }

    public AcquisitionMode AcquisitionMode
    {
        get => _acquisitionMode;
        set
        {
            if (!SetProperty(ref _acquisitionMode, value)) return;
            OnPropertyChanged(nameof(SelectedBatchAcquisitionChoice));
            InvalidateExportPlan();
        }
    }

    public IReadOnlyList<BatchAcquisitionChoice> BatchAcquisitionChoices =>
    [
        new(AcquisitionMode.Delivery, Workflow("Promotions")),
        new(AcquisitionMode.SpiritMarket, Workflow("Spirit Market")),
    ];

    public BatchAcquisitionChoice? SelectedBatchAcquisitionChoice
    {
        get => BatchAcquisitionChoices.FirstOrDefault(choice => choice.Mode == AcquisitionMode);
        set { if (value is not null) AcquisitionMode = value.Mode; }
    }

    public bool GenerateAnimationsEnabled
    {
        get => _generateAnimationsEnabled;
        set
        {
            if (SetProperty(ref _generateAnimationsEnabled, value))
                InvalidateExportPlan();
        }
    }

    public bool GenerateChrAnimations
    {
        get => _generateChrAnimations;
        set
        {
            if (!SetProperty(ref _generateChrAnimations, value)) return;
            OnPropertyChanged(nameof(GenerateBothAnimations));
            OnPropertyChanged(nameof(AnimationTypesLabel));
            InvalidateExportPlan();
        }
    }

    public bool GenerateEventAnimations
    {
        get => _generateEventAnimations;
        set
        {
            if (!SetProperty(ref _generateEventAnimations, value)) return;
            OnPropertyChanged(nameof(GenerateBothAnimations));
            OnPropertyChanged(nameof(AnimationTypesLabel));
            InvalidateExportPlan();
        }
    }

    public bool GenerateBothAnimations
    {
        get => GenerateChrAnimations && GenerateEventAnimations;
        set
        {
            GenerateChrAnimations = value;
            GenerateEventAnimations = value;
        }
    }

    public string LocaleEditorLanguageLabel => Workflow("Language:");
    public string BothAnimationsLabel => Workflow("Both");
    public string AnimationTypesLabel => GenerateBothAnimations ? Workflow("Both")
        : GenerateChrAnimations ? "CHR" : GenerateEventAnimations ? "EVENT" : Workflow("None");

    public string ExportOutputPath
    {
        get => _exportOutputPath;
        set
        {
            _exportOutputPathGenerated = false;
            if (SetProperty(ref _exportOutputPath, value))
                InvalidateExportPlan();
        }
    }

    public void SetGeneratedExportOutputPath(string path)
    {
        _exportOutputPathGenerated = true;
        if (SetProperty(ref _exportOutputPath, path))
            InvalidateExportPlan();
    }

    public ExportPlan? CurrentExportPlan
    {
        get => _currentExportPlan;
        private set
        {
            if (!SetProperty(ref _currentExportPlan, value)) return;
            OnPropertyChanged(nameof(HasExportPlan));
            OnPropertyChanged(nameof(ExportPlanSummaryLines));
            OnPropertyChanged(nameof(CanExecuteExport));
        }
    }

    private void InvalidateExportPlan()
    {
        _exportPlanRevision++;
        _planningCancellation?.Cancel();
        NotifyReadinessChanged();
        if (_currentExportPlan is null) return;
        CurrentExportPlan = null;
        Diagnostics.ReplaceWith(_catalogDiagnostics);
        OnPropertyChanged(nameof(HasDiagnostics));
        OnPropertyChanged(nameof(DiagnosticReport));
    }

    public bool HasExportPlan => CurrentExportPlan is not null;
    public bool CanExecuteExport => CurrentExportPlan?.CanExport == true;

    public IReadOnlyList<string> ExportPlanSummaryLines => CurrentExportPlan is not { } plan
        ? []
        : plan.AssignedIds
            .Select(assignment => $"ID {assignment.SymbolicKey} [{assignment.Domain}] = {assignment.NumericId}")
            .Concat(plan.AffectedFiles.Select(path => $"CFGBIN {path}"))
            .Concat(plan.ResourceOperations.Select(operation => $"RESOURCE {operation.DestinationPath}"))
            .Concat(plan.GameReferenceOperations.Select(operation =>
                $"REFERENCE {operation.VirtualPath} ({(operation.Exists ? "resolved" : "missing")})"))
            .Concat(plan.PatchOperations.Select(operation =>
                $"PATCH {operation.TablePath} :: {operation.SymbolicKey}"))
            .Concat(plan.LocalizationOperations.Select(operation =>
                $"LOCALIZATION [{operation.Locale}] {operation.NameTablePath}"))
            .Concat(plan.FileOperations.Select(operation =>
                $"COPY {operation.DestinationPath}"))
            .Concat(plan.ModelDependencyOperations.Select(operation =>
                $"MODEL {operation.Kind} {operation.VirtualPath}"))
            .Concat(plan.CharacterCoreOperations.Select(operation =>
                $"CHARACTER CORE {operation.BaseTablePath} + {operation.ParameterTablePath}"))
            .Concat(plan.ShopCharacterOperations.Select(operation =>
                $"SHOP {operation.ShopTablePath} from item {operation.SourceItemId}"))
            .Concat(plan.CharacterDeliveryOperations.Select(operation =>
                $"DELIVERY {operation.DeliveryTablePath}"))
            .ToArray();

    public BatchEntry? SelectedBatchEntry
    {
        get => _selectedBatchEntry;
        set
        {
            if (SetProperty(ref _selectedBatchEntry, value))
            {
                OnPropertyChanged(nameof(HasSelectedBatchEntry));
                OnPropertyChanged(nameof(SelectedBatchShopSourceItemId));
                OnPropertyChanged(nameof(SelectedBatchShopRarity));
                OnPropertyChanged(nameof(SelectedBatchShopSpecialVariant));
            }
        }
    }

    public int? SelectedBatchShopSourceItemId
    {
        get => SelectedBatchEntry?.Acquisition?.ShopSourceItemId;
        set => UpdateSelectedBatchAcquisition(current => current with
        {
            ShopSourceItemId = value,
            IsFree = false,
            ShopSourceParameterId = null,
        });
    }

    public int? SelectedBatchShopRarity
    {
        get => SelectedBatchEntry?.Acquisition?.ShopRarity;
        set => UpdateSelectedBatchAcquisition(current => current with { ShopRarity = value });
    }

    public int? SelectedBatchShopSpecialVariant
    {
        get => SelectedBatchEntry?.Acquisition?.ShopSpecialVariant;
        set => UpdateSelectedBatchAcquisition(current => current with { ShopSpecialVariant = value });
    }

    public bool HasSelectedBatchEntry => SelectedBatchEntry is not null;
    public bool HasBatchEntries => Batch.Count != 0;
    public bool HasDiagnostics => Diagnostics.Count != 0;
    public string DiagnosticReport => string.Join("\n", Diagnostics.Select(diagnostic =>
        $"[{Workflow(diagnostic.Severity.ToString())}] {diagnostic.Code}: {DiagnosticMessage(diagnostic)}" +
        DiagnosticRecoveryAction(diagnostic)));

    public string DraftPackagePath
    {
        get => _draftPackagePath;
        set => SetProperty(ref _draftPackagePath, value);
    }

    public string? LocalesJsonPath => _localesJsonPath;

    public UiText Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    public IReadOnlyList<string> LanguageCodes => GameLocaleCatalog.SupportedCharacterLocales;
    public IReadOnlyList<IdentityChoice> LanguageChoices { get; } = GameLocaleCatalog.SupportedCharacterLocales
        .Select(locale => new IdentityChoice(locale, CharacterLocalizationEditorRow.LanguageLabel(locale, locale))).ToArray();
    public IdentityChoice? SelectedLanguageChoice
    {
        get => LanguageChoices.First(choice => choice.Value == SelectedLanguageCode);
        set { if (value is not null) SelectedLanguageCode = value.Value; }
    }

    public string SelectedLanguageCode
    {
        get => _selectedLanguageCode;
        set
        {
            var normalized = GameLocaleCatalog.SupportedCharacterLocales.Contains(
                value, StringComparer.OrdinalIgnoreCase) ? value.ToLowerInvariant() : "en";
            if (!SetProperty(ref _selectedLanguageCode, normalized)) return;
            Text = UiText.ForLocale(normalized);
            OnPropertyChanged(nameof(SelectedLanguageChoice));
            OnPropertyChanged(nameof(BothAnimationsLabel));
            OnPropertyChanged(nameof(BatchAcquisitionChoices));
            OnPropertyChanged(nameof(SelectedBatchAcquisitionChoice));
            OnPropertyChanged(nameof(LocaleEditorLanguageLabel));
            OnPropertyChanged(nameof(AnimationTypesLabel));
            NotifyRosterFilterChoicesChanged();
            OnPropertyChanged(nameof(CharacterSortChoices));
            OnPropertyChanged(nameof(SelectedCharacterSortChoice));
            OnPropertyChanged(nameof(CharacterAffinityFilterChoices));
            OnPropertyChanged(nameof(SelectedAffinityFilterChoice));
            WizardText = WizardText.ForLocale(normalized);
            RefreshWorkflowLocalization();
            NotifyPortraitPreviewChanged();
            NotifyOperationStateChanged();
            OnPropertyChanged(nameof(UnsavedChangesMessage));
            OnPropertyChanged(nameof(DiscardChangesLabel));
            OnPropertyChanged(nameof(CancelNavigationLabel));
            OnPropertyChanged(nameof(LogButtonLabel));
            OnPropertyChanged(nameof(CancelExportLabel));
            foreach (var row in LocalizationEditorRows) row.SetApplicationLanguage(normalized);
            OnPropertyChanged(nameof(SkillChoices));
            if (_techniqueVariantChoices.Count > 0)
            {
                var selected = _selectedTechniqueVariantChoice?.Variant;
                RefreshTechniqueVariantLabels(_techniqueVariantChoices.Select(choice => choice.Variant).ToArray(), selected);
            }
            if (ActiveDraft is not null && !_isUpdatingSkillRow) RebuildSkillEditorRows();
            OnPropertyChanged(nameof(AppearanceUniformOptions));
            OnPropertyChanged(nameof(AppearanceShoesOptions));
            OnPropertyChanged(nameof(AppearanceGloveOptions));
            OnPropertyChanged(nameof(ActiveDraftUniformChoice));
            OnPropertyChanged(nameof(ActiveDraftShoesChoice));
            OnPropertyChanged(nameof(ActiveDraftGloveChoice));
            OnPropertyChanged(nameof(BodyTypeChoices));
            OnPropertyChanged(nameof(ActiveDraftBodyTypeChoice));
            OnPropertyChanged(nameof(IdentityGenderChoices));
            OnPropertyChanged(nameof(IdentityOriginGameChoices));
            OnPropertyChanged(nameof(AffinityChoices));
            OnPropertyChanged(nameof(PositionChoices));
            OnPropertyChanged(nameof(ActiveDraftGenderChoice));
            OnPropertyChanged(nameof(ActiveDraftOriginGameChoice));
            OnPropertyChanged(nameof(ActiveDraftAffinityChoice));
            OnPropertyChanged(nameof(ActiveDraftMainPositionChoice));
            OnPropertyChanged(nameof(ActiveDraftSubPositionChoice));
            OnPropertyChanged(nameof(ActiveDraftHeadModelDisplayPath));
            OnPropertyChanged(nameof(ActiveDraftStandardPortraitDisplayPath));
            OnPropertyChanged(nameof(ActiveDraftUniformPortraitDisplayPath));
            _teamAssociationOptions.Clear();
            OnPropertyChanged(nameof(TeamAssociationOptions));
            OnPropertyChanged(nameof(ActiveDraftTeamAssociationChoice));
            OnPropertyChanged(nameof(LanguageCode));
            foreach (var row in RosterRows) row.SetLanguage(normalized);
            if (Characters.Count > 0) ApplySearchNow();
            NotifyPlayerCardChanged();
            NotifyReviewChanged();
            _ = SaveSettingsAsync();
        }
    }

    public WizardText WizardText
    {
        get => _wizardText;
        private set => SetProperty(ref _wizardText, value);
    }

    public string LanguageCode => SelectedLanguageCode.ToUpperInvariant();

    public LayoutDensity LayoutDensity
    {
        get => _layoutDensity;
        private set
        {
            if (SetProperty(ref _layoutDensity, value))
            {
                OnPropertyChanged(nameof(IsWideLayout));
                OnPropertyChanged(nameof(IsCompactLayout));
                OnPropertyChanged(nameof(IsBatchDockVisible));
                OnPropertyChanged(nameof(PreviewPaneColumnWidth));
            }
        }
    }

    public bool IsWideLayout => LayoutDensity == LayoutDensity.Wide;
    public bool IsCompactLayout => LayoutDensity == LayoutDensity.Compact;
    public bool IsBatchDockVisible => LayoutDensity != LayoutDensity.Compact;

    public double RosterPaneWidth
    {
        get => _rosterPaneWidth;
        set
        {
            if (SetProperty(ref _rosterPaneWidth, NormalizePaneWidth(value, 350)))
                _ = SaveSettingsAsync();
        }
    }

    public double PreviewPaneWidth
    {
        get => _previewPaneWidth;
        set
        {
            if (SetProperty(ref _previewPaneWidth, NormalizePaneWidth(value, 300)))
            {
                OnPropertyChanged(nameof(PreviewPaneColumnWidth));
                _ = SaveSettingsAsync();
            }
        }
    }

    public double PreviewPaneColumnWidth
    {
        get => IsWideLayout ? PreviewPaneWidth : 0;
        set
        {
            if (value > 0) PreviewPaneWidth = value;
        }
    }

    public CharacterEditorSection ActiveEditorSection
    {
        get => _activeEditorSection;
        private set
        {
            if (!SetProperty(ref _activeEditorSection, value)) return;
            OnPropertyChanged(nameof(IsIdentityEditorSection));
            OnPropertyChanged(nameof(IsGameplayEditorSection));
            OnPropertyChanged(nameof(IsStatisticsEditorSection));
            OnPropertyChanged(nameof(IsSkillsEditorSection));
            OnPropertyChanged(nameof(IsModelsEditorSection));
            OnPropertyChanged(nameof(IsAssetsEditorSection));
            OnPropertyChanged(nameof(IsLocalizationEditorSection));
            OnPropertyChanged(nameof(IsAcquisitionEditorSection));
            OnPropertyChanged(nameof(IsAdvancedEditorSection));
        }
    }

    public bool IsIdentityEditorSection => ActiveEditorSection == CharacterEditorSection.Identity;
    public bool IsGameplayEditorSection => ActiveEditorSection == CharacterEditorSection.Gameplay;
    public bool IsStatisticsEditorSection => ActiveEditorSection == CharacterEditorSection.Statistics;
    public bool IsSkillsEditorSection => ActiveEditorSection == CharacterEditorSection.Skills;
    public bool IsModelsEditorSection => ActiveEditorSection == CharacterEditorSection.Models;
    public bool IsAssetsEditorSection => ActiveEditorSection == CharacterEditorSection.Assets;
    public bool IsLocalizationEditorSection => ActiveEditorSection == CharacterEditorSection.Localization;
    public bool IsAcquisitionEditorSection => ActiveEditorSection == CharacterEditorSection.Acquisition;
    public bool IsAdvancedEditorSection => ActiveEditorSection == CharacterEditorSection.Advanced;

    public void NavigateEditorSection(CharacterEditorSection section) => ActiveEditorSection = section;

    public ObservableCollection<string> CfgBinFiles { get; } = [];
    public ObservableCollection<string> PackagePaths { get; } = [];
    public ObservableCollection<CharacterCatalogItem> Characters { get; } = [];
    public ObservableCollection<CharacterCatalogItem> FilteredCharacters { get; } = [];
    public ObservableCollection<CharacterRosterRow> RosterRows { get; } = [];
    public ObservableCollection<BatchEntry> Batch { get; } = [];
    public ObservableCollection<Diagnostic> Diagnostics { get; } = [];
    public ObservableCollection<CharacterLocalizationEditorRow> LocalizationEditorRows { get; } = [];
    public CharacterLocalizationEditorRow? SelectedLocalizationEditorRow
    {
        get => _selectedLocalizationEditorRow;
        set => SetProperty(ref _selectedLocalizationEditorRow, value);
    }
    public ObservableCollection<CharacterSkillEditorRow> SkillEditorRows { get; } = [];
    public IEnumerable<CharacterSkillEditorRow> MainSkillEditorRows =>
        SkillEditorRows.Where(row => row.Path == CharacterSkillPath.Main);
    public IEnumerable<CharacterSkillEditorRow> AlternateSkillEditorRows =>
        SkillEditorRows.Where(row => row.Path == CharacterSkillPath.Alternate);

    public ICommand LoadGameDumpCommand { get; }
    public ICommand AddPackageCommand { get; }
    public ICommand CloneSelectedCommand { get; }
    public ICommand CreateBlankDraftCommand { get; }
    public ICommand BeginCreateCommand { get; }
    public ICommand RemoveActiveDraftCommand { get; }
    public ICommand ConfirmRemoveActiveDraftCommand { get; }
    public ICommand CancelRemoveActiveDraftCommand { get; }
    public ICommand NavigateCommand { get; }
    public ICommand PreviewExportCommand { get; }
    public ICommand ExecuteExportCommand { get; }
    public ICommand ToggleLanguageCommand { get; }
    public ICommand NextWizardStepCommand { get; }
    public ICommand PreviousWizardStepCommand { get; }
    public ICommand GoToWizardStepCommand { get; }
    public ICommand ApplyTechniqueTemplateCommand { get; }
    public ICommand DuplicateBatchEntryCommand { get; }
    public ICommand ToggleBatchEntryCommand { get; }
    public ICommand RemoveBatchEntryCommand { get; }
    public ICommand MoveBatchEntryUpCommand { get; }
    public ICommand MoveBatchEntryDownCommand { get; }
    public ICommand SaveDraftCommand { get; }
    public ICommand OpenLocalesJsonCommand { get; }
    public ICommand OpenLogCommand { get; }
    public ICommand CancelIndexingCommand { get; }
    public ICommand ClearCharacterFiltersCommand { get; }
    public ICommand DuplicateSelectedCharacterCommand { get; }
    public ICommand DeleteSelectedCharacterCommand { get; }
    public ICommand NavigateEditorSectionCommand { get; }
    public ICommand SetVerifiedLevelCommand { get; }

    public void LoadGameDump() => LoadGameDumpAsync().GetAwaiter().GetResult();

    public async Task InitializeAsync()
    {
        using var operation = GlobalLog.BeginOperation("ui_initialize");
        if (_settingsStore is null)
        {
            GlobalLog.Debug("settings_restore_skipped", new Dictionary<string, object?>
            {
                ["reason"] = "store_unavailable",
            });
            await RestoreLatestRecoveryAsync();
            return;
        }
        GlobalLog.Info("settings_restore_started");
        try
        {
            var settings = await _settingsStore.LoadAsync(CancellationToken.None);
            SelectedLanguageCode = settings.LanguageCode;

            if (settings.RosterPaneWidth is { } rosterWidth)
                SetProperty(ref _rosterPaneWidth, NormalizePaneWidth(rosterWidth, 350), nameof(RosterPaneWidth));
            if (settings.PreviewPaneWidth is { } previewWidth)
                SetProperty(ref _previewPaneWidth, NormalizePaneWidth(previewWidth, 300), nameof(PreviewPaneWidth));

            if (!string.IsNullOrWhiteSpace(settings.GameDumpRoot))
            {
                GameDumpInput = settings.GameDumpRoot;
                await LoadGameDumpAsync();
            }
            await RestoreLatestRecoveryAsync();
            GlobalLog.Info("settings_restore_completed", new Dictionary<string, object?>
            {
                ["hasDumpRoot"] = !string.IsNullOrWhiteSpace(settings.GameDumpRoot),
                ["language"] = settings.LanguageCode,
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GlobalLog.Error("settings_restore_failed", exception);
            SetWorkflowErrorStatus("Application settings could not be restored: {0}", exception.Message);
        }
    }

    public async Task LoadGameDumpAsync()
    {
        using var operation = GlobalLog.BeginOperation("ui_dump_load");
        if (IsIndexing)
        {
            GlobalLog.Debug("dump_load_skipped", new Dictionary<string, object?>
            {
                ["reason"] = "already_indexing",
            });
            return;
        }
        GlobalLog.Info("dump_load_started", new Dictionary<string, object?>
        {
            ["hasInput"] = !string.IsNullOrWhiteSpace(GameDumpInput),
        });
        _indexCancellation?.Dispose();
        _indexCancellation = new CancellationTokenSource();
        IsIndexing = true;
        var recoveredEditor = _recoveredProjectAwaitingDump ? CaptureRecoverySnapshot().EditorState : null;
        try
        {
            ReportIndexProgress(new IndexProgress(IndexStage.Validation, 0, 1, "Validating selected game dump."));
            var workspace = GameDumpWorkspace.Open(GameDumpInput);
            var profile = GameDumpProfile.Create(workspace.RootPath);
            var progress = new Progress<IndexProgress>(ReportIndexProgress);
            var catalog = await _catalogService.IndexAsync(profile, progress, _indexCancellation.Token);

            CfgBinFiles.ReplaceWith(workspace.EnumerateCfgBinFiles());
            ClearRosterPortraits();
            Characters.ReplaceWith(catalog.Characters);
            _gameTaxonomy = catalog.Characters.FirstOrDefault()?.Taxonomy;
            _appearanceEquipmentOptions.Clear();
            _teamAssociationOptions.Clear();
            _gameTextReferences = catalog.Characters.FirstOrDefault()?.TextReferences;
            OnPropertyChanged(nameof(SkillChoices));
            OnPropertyChanged(nameof(AppearanceUniformOptions));
            OnPropertyChanged(nameof(AppearanceShoesOptions));
            OnPropertyChanged(nameof(AppearanceGloveOptions));
            OnPropertyChanged(nameof(TeamAssociationOptions));
            OnPropertyChanged(nameof(ActiveDraftTeamAssociationChoice));
            _draftIdsByRosterId.Clear();
            foreach (var draft in Project.Drafts)
                AddDraftToRoster(draft, select: false);
            NotifyFilterOptionsChanged();
            _catalogDiagnostics = catalog.Diagnostics.ToArray();
            Diagnostics.ReplaceWith(_catalogDiagnostics);
            OnPropertyChanged(nameof(HasDiagnostics));
            OnPropertyChanged(nameof(DiagnosticReport));
            _playerCardAssetProfile = profile;
            if (_loadDumpStatistics)
            {
                try
                {
                    _characterStatCalculator = RdbnpGrowthStatCalculator.Load(profile);
                }
                catch (Exception exception) when (
                    exception is IOException or InvalidDataException or NotSupportedException)
                {
                    _characterStatCalculator = new CharacterStatCalculator(new DocumentedStatFormulaProvider([]));
                    var diagnostic = new Diagnostic(
                        "statistics.growth_table_unavailable",
                        DiagnosticSeverity.Warning,
                        $"Verified milestone statistics could not be loaded: {exception.Message}",
                        "The player card keeps statistics unavailable instead of estimating values.");
                    _catalogDiagnostics = _catalogDiagnostics.Append(diagnostic).ToArray();
                    Diagnostics.Add(diagnostic);
                    OnPropertyChanged(nameof(HasDiagnostics));
                    OnPropertyChanged(nameof(DiagnosticReport));
                }
            }
            RecalculatePlayerCardStatistics();
            ApplySearchNow();
            InvalidateExportPlan();
            if (!_recoveredProjectAwaitingDump)
            {
                Project.ClearBatch();
                PackagePaths.Clear();
            }
            SelectedBatchEntry = null;
            RefreshBatch();
            ActiveGameDumpPath = workspace.RootPath;
            GameDumpInput = workspace.RootPath;
            IsWorkspaceReady = true;
            ActiveWorkspace = WorkspaceKind.Project;
            WizardStep = WizardStep.Setup;
            if (_recoveredProjectAwaitingDump)
            {
                _recoveredProjectAwaitingDump = false;
                if (recoveredEditor is not null)
                    ApplyRecoveredEditor(recoveredEditor);
            }
            SetWorkflowStatus("Game dump loaded.");
            GlobalLog.Info("dump_load_completed", new Dictionary<string, object?>
            {
                ["characterCount"] = Characters.Count,
                ["cfgBinCount"] = CfgBinFiles.Count,
                ["diagnosticCount"] = Diagnostics.Count,
            });
            await SaveSettingsAsync();
        }
        catch (OperationCanceledException)
        {
            GlobalLog.Warn("dump_load_cancelled");
            SetWorkflowStatus("Game dump indexing was cancelled.");
        }
        catch (Exception exception) when (
            exception is ArgumentException or IOException or GameDumpValidationException)
        {
            GlobalLog.Error("dump_load_failed", exception);
            if (IsWorkspaceReady) SetWorkflowErrorStatus("The replacement dump could not be loaded. {0}", exception.Message);
            else SetUserErrorStatusMessage(exception.Message);
        }
        finally
        {
            IsIndexing = false;
        }
    }

    private void ReportIndexProgress(IndexProgress progress)
    {
        IndexProgressMessage = Workflow(progress.Message);
        StatusMessage = IndexProgressMessage;
        GlobalLog.Debug("dump_index_progress", new Dictionary<string, object?>
        {
            ["stage"] = progress.Stage,
            ["completed"] = progress.Completed,
            ["total"] = progress.Total,
        });
    }

    public void CancelIndexing() => _indexCancellation?.Cancel();

    public bool HasRosterCharacters => RosterRows.Count > 0;
    public string EmptyRosterMessage => Characters.Count == 0
        ? Workflow("No characters were found. Check the selected game dump.")
        : Workflow("No characters match the current search or filters.");
    public string ResetCharacterSearchLabel => Workflow("Reset search and filters");
    private ICommand? _resetCharacterSearchCommand;
    public ICommand ResetCharacterSearchCommand => _resetCharacterSearchCommand ??= new DelegateCommand(ResetCharacterSearch);
    private void ResetCharacterSearch()
    {
        _searchCancellation?.Cancel();
        SearchText = string.Empty;
        ClearCharacterFilters();
    }

    public void ClearCharacterFilters()
    {
        _searchCancellation?.Cancel();
        SetProperty(ref _selectedAffinity, null, nameof(SelectedAffinity));
        SetProperty(ref _selectedOrigin, null, nameof(SelectedOrigin));
        SetProperty(ref _selectedSeries, null, nameof(SelectedSeries));
        SetProperty(ref _selectedAcademicYear, null, nameof(SelectedAcademicYear));
        SetProperty(ref _selectedGender, null, nameof(SelectedGender));
        SetProperty(ref _selectedBodyType, null, nameof(SelectedBodyType));
        SetProperty(ref _selectedPosition, null, nameof(SelectedPosition));
        SetProperty(ref _selectedPlayStyle, null, nameof(SelectedPlayStyle));
        SetProperty(ref _selectedRank, null, nameof(SelectedRank));
        SetProperty(ref _selectedSpecialRarity, null, nameof(SelectedSpecialRarity));
        _selectedRosterOriginGame = null;
        _selectedRosterTeams.Clear();
        TeamFilterSearch = string.Empty;
        NotifyRosterFilterChoicesChanged();
        ApplySearchNow();
    }

    public void AddPackage()
    {
        using var operation = GlobalLog.BeginOperation("ui_package_add");
        if (!IsWorkspaceReady)
        {
            SetWorkflowErrorStatus("Load a game dump before adding character packages.");
            return;
        }

        try
        {
            GlobalLog.Info("batch_package_add_started");
            if (Project.ContainsPackagePath(PackageInput))
            {
                SetWorkflowStatus("The character package is already in the batch.");
                ActiveWorkspace = WorkspaceKind.Batch;
                WizardStep = WizardStep.Setup;
                GlobalLog.Debug("batch_package_add_skipped", new Dictionary<string, object?>
                {
                    ["reason"] = "already_in_batch",
                });
                return;
            }

            var entry = Project.AddPackage(PackageInput);
            entry = Project.Batch.Single(item => item.Id == entry.Id);
            PackagePaths.Add(entry.PackagePath);
            Batch.Add(entry);
            InvalidateExportPlan();
            OnPropertyChanged(nameof(HasBatchEntries));
            ActiveWorkspace = WorkspaceKind.Batch;
            WizardStep = WizardStep.Setup;
            SetWorkflowStatus("Character package added to the batch.");
            GlobalLog.Info("batch_package_add_completed", new Dictionary<string, object?>
            {
                ["batchCount"] = Batch.Count,
            });
            QueueRecoverySave();
        }
        catch (ArgumentException exception)
        {
            GlobalLog.Error("batch_package_add_failed", exception);
            SetUserErrorStatusMessage(exception.Message);
        }
    }

    public void CloneSelectedCharacter()
    {
        if (IsBusy || !ConfirmEditorReplacement(CloneSelectedCharacter)) return;
        ResetModificationContext();
        if (SelectedCharacter is null)
        {
            SetWorkflowErrorStatus("Select a character before cloning.");
            return;
        }

        // A custom roster row is only a presentation projection. Clone the
        // project draft itself so every category survives, including fields
        // that the roster deliberately does not expose.
        if (_draftIdsByRosterId.TryGetValue(SelectedCharacter.Id, out var sourceDraftId))
        {
            var sourceDraft = Project.Drafts.FirstOrDefault(entry => entry.Id == sourceDraftId)?.Draft;
            if (sourceDraft is not null)
            {
                ActiveDraft = _draftService.Duplicate(sourceDraft);
                var createdEntry = Project.AddDraft(ActiveDraft);
                _activeDraftId = createdEntry.Id;
                AddDraftToRoster(createdEntry, select: true);
                SetTechniqueVariantChoicesFromDraft(ActiveDraft);
                ActiveWorkspace = WorkspaceKind.Characters;
                WizardStep = WizardStep.Character;
                SetWorkflowStatus("Character draft created from the complete custom draft.");
                QueueRecoverySave();
                return;
            }
        }

        var sourceVariants = SelectedCharacter.Variants?.ToArray() ?? [];
        var fields = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(SelectedCharacter.PortraitResourcePath))
            fields["Assets.PortraitContainer"] = SelectedCharacter.PortraitResourcePath;
        if (SelectedCharacter.Portraits is { } portraits)
        {
            if (portraits.TryGetValue(CharacterAssetPlatform.Pc, out var pcPortrait))
                fields["Assets.Pc.PortraitContainer"] = pcPortrait.ResourcePath;
            if (portraits.TryGetValue(CharacterAssetPlatform.Switch, out var switchPortrait))
                fields["Assets.Switch.PortraitContainer"] = switchPortrait.ResourcePath;
        }
        if (SelectedCharacter.PortraitMetadata is { } portrait)
        {
            fields["Assets.StandardPortraitEntry"] = portrait.StandardPortraitEntryName;
            fields["Assets.UniformPortraitEntry"] = portrait.UniformPortraitEntryName;
            fields["Assets.PortraitPayloadFormat"] = portrait.PayloadFormat;
            fields["Assets.PortraitIncludesUniform"] = portrait.IncludesUniform.ToString();
        }
        if (SelectedCharacter.BaseMetadata is { } characterBase)
        {
            fields["Identity.BaseId"] = Invariant(characterBase.BaseId);
            fields["Identity.InternalName"] = characterBase.InternalName;
            fields["Identity.Gender"] = Invariant(characterBase.Gender);
            fields["Identity.BodyType"] = Invariant(characterBase.BodyType);
            fields["Identity.AcademicYear"] = Invariant(characterBase.AcademicYear);
            fields["Identity.SourceSeries"] = Invariant(characterBase.SourceSeries);
            fields["Identity.SeriesName"] = SelectedCharacter.Series;
            fields["Identity.GenderName"] = CharacterGenderCatalog.ResolveName(
                characterBase.Gender, SelectedLanguageCode);
            if (characterBase.OriginGameAssociationIndex is { } originGameIndex)
            {
                fields["Identity.OriginGameIndex"] = Invariant(originGameIndex);
                fields["Identity.OriginGameName"] = CharacterOriginGameCatalog.ResolveName(
                    originGameIndex, SelectedLanguageCode);
            }
            fields["Identity.AcademicYearName"] = PlayerCardAcademicYear;
            fields["Advanced.FullNameTextId"] = Invariant(characterBase.FullNameTextId);
            fields["Advanced.ShortNameTextId"] = Invariant(characterBase.ShortNameTextId);
            fields["Advanced.UpperNameTextId"] = Invariant(characterBase.UpperNameTextId);
            fields["Advanced.DescriptionTextId"] = Invariant(characterBase.DescriptionTextId);
            fields["Models.HeadModelPath"] = characterBase.HeadModelPath;
            fields["Models.BodyModelPath"] = characterBase.BodyModelPath;
            fields["Models.SkinColorRgba"] = $"{characterBase.SkinColorRgba:X8}";
            fields["Advanced.SourceSkinColorRgba"] = $"{characterBase.SkinColorRgba:X8}";
            fields["Advanced.ModelId"] = Invariant(characterBase.ModelId);
            fields["Advanced.BodyModelId"] = Invariant(characterBase.BodyModelId);
            fields["Advanced.BodyGroup"] = Invariant(characterBase.BodyGroup);
            fields["Advanced.BodyPoseType"] = Invariant(characterBase.BodyPoseType);
            fields["Advanced.PhysicalBodyModelKey"] = characterBase.PhysicalBodyModelKey;
            fields["Advanced.UniformPortraitVariant"] = Invariant(characterBase.UniformPortraitVariant);
            fields["Models.UniformModel"] = Invariant(characterBase.UniformModel);
            fields["Models.ShoesModel"] = Invariant(characterBase.ShoesModel);
            fields["Models.GloveModel"] = Invariant(characterBase.GloveModel);
            fields["Models.EquipmentColor"] = Invariant(characterBase.EquipmentColor);
            fields["Models.UniformCollarOpen"] = Invariant(characterBase.UniformCollarOpen);
            fields["Models.EquipmentFlag2"] = Invariant(characterBase.EquipmentFlag2);
            fields["Models.ChestSize"] = Invariant(characterBase.ChestSize);
            fields["Models.ForceKit"] = Invariant(characterBase.ForceKit);
            fields["Identity.TeamAssociation1"] = Invariant(characterBase.TeamAssociation1);
            fields["Identity.TeamAssociation2"] = Invariant(characterBase.TeamAssociation2);
            fields["Identity.TeamAssociation3"] = Invariant(characterBase.TeamAssociation3);
        }
        if (SelectedCharacter.Localizations is { } localizations)
        {
            foreach (var (locale, localization) in localizations.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                fields[$"Localization.{locale}.FullName"] = localization.FullName;
                fields[$"Localization.{locale}.FamilyName"] = localization.FamilyName;
                fields[$"Localization.{locale}.GivenName"] = localization.GivenName;
                fields[$"Localization.{locale}.ShortName"] = localization.ShortName;
                fields[$"Localization.{locale}.UpperName"] = localization.UpperName;
                fields[$"Localization.{locale}.Description"] = localization.Description;
            }
        }
        if (SelectedVariant is { } variant)
        {
            fields["Gameplay.ParameterId"] = Invariant(variant.ParameterId);
            fields["Gameplay.BaseId"] = Invariant(variant.BaseId);
            fields["Gameplay.Affinity"] = variant.Affinity.ToString();
            fields["Gameplay.MainPosition"] = Invariant(variant.MainPosition);
            fields["Gameplay.SubPosition"] = Invariant(variant.SubPosition);
            fields["Gameplay.PlayStyle"] = Invariant(variant.PlayStyle);
            fields["Gameplay.Growth"] = Invariant(variant.Growth);
            fields["Gameplay.Rank"] = Invariant(variant.Rank);
            fields["Gameplay.AbilityBoardId"] = Invariant(variant.AbilityBoardId);
            fields["Gameplay.SpecialRarity"] = Invariant(variant.SpecialRarity);
            for (var index = 0; index < variant.SkillSlots.Count; index++)
            {
                var skill = variant.SkillSlots[index];
                fields[$"Skills.Slot{index + 1}"] = $"{Invariant(skill.SkillId)}:{Invariant(skill.UnlockLevel)}";
            }
        }
        if (SelectedCharacter.RomanizedNames is { } romanizedNames)
            foreach (var (locale, names) in romanizedNames)
                fields[$"Romanization.{locale}.FullName"] = names.FullName;
        var source = new CharacterSnapshot(
            SelectedCharacter.Id,
            SelectedCharacter.DisplayName,
            SelectedCharacter.Confidence,
            fields,
            sourceVariants);
        ActiveDraft = _draftService.Duplicate(source);
        var entry = Project.AddDraft(ActiveDraft);
        _activeDraftId = entry.Id;
        AddDraftToRoster(entry, select: true);
        // The custom roster row intentionally has no dump variants. Keep the source
        // variant choices available while the wizard edits this cloned character.
        if (sourceVariants.Length > 0)
            SetTechniqueVariantChoices(sourceVariants, SelectedVariant);
        ActiveWorkspace = WorkspaceKind.Characters;
        WizardStep = WizardStep.Character;
        SetWorkflowStatus("Character draft created from the immutable dump snapshot.");
    }

    public void CreateBlankDraft()
    {
        if (IsBusy || !ConfirmEditorReplacement(CreateBlankDraft)) return;
        ResetModificationContext();
        ActiveDraft = _draftService.CreateBlank();
        var entry = Project.AddDraft(ActiveDraft);
        _activeDraftId = entry.Id;
        AddDraftToRoster(entry, select: true);
        ActiveWorkspace = WorkspaceKind.Characters;
        WizardStep = WizardStep.Character;
        SetWorkflowStatus("A neutral custom character draft was created.");
        QueueRecoverySave();
    }

    public void RequestRemoveActiveDraft()
    {
        if (ActiveDraft is not null && _activeDraftId is not null)
            IsRemoveDraftConfirmationVisible = true;
    }

    public void RequestDeleteSelectedCharacter()
    {
        if (!CanDeleteSelectedCharacter)
        {
            SetWorkflowErrorStatus("Original Victory Road characters cannot be deleted.");
            return;
        }
        RequestRemoveActiveDraft();
    }

    public void DuplicateSelectedCharacter()
    {
        if (IsBusy || !ConfirmEditorReplacement(DuplicateSelectedCharacter)) return;
        ResetModificationContext();
        if (SelectedCharacter is null) return;
        if (SelectedCharacter.Origin == CharacterOrigin.Original)
        {
            CloneSelectedCharacter();
            return;
        }
        if (!_draftIdsByRosterId.TryGetValue(SelectedCharacter.Id, out var draftId)) return;
        var source = Project.Drafts.First(entry => entry.Id == draftId).Draft;
        var duplicate = _draftService.Duplicate(source);
        var entry = Project.AddDraft(duplicate);
        ActiveDraft = duplicate;
        _activeDraftId = entry.Id;
        AddDraftToRoster(entry, select: true);
        SetWorkflowStatus("Custom character duplicated in the project.");
        QueueRecoverySave();
    }

    public void RemoveActiveDraft()
    {
        if (ActiveDraft is null || _activeDraftId is null) return;
        var removedId = _activeDraftId.Value;
        _draftService.RemoveFromProject(Project, removedId);
        var rosterId = _draftIdsByRosterId.FirstOrDefault(pair => pair.Value == removedId).Key;
        if (rosterId is not null)
        {
            _draftIdsByRosterId.Remove(rosterId);
            var rosterItem = Characters.FirstOrDefault(character => character.Id == rosterId);
            if (rosterItem is not null) Characters.Remove(rosterItem);
        }
        SelectedCharacter = null;
        _activeDraftId = null;
        ActiveDraft = null;
        ApplySearchNow();
        IsRemoveDraftConfirmationVisible = false;
        SetWorkflowStatus("Custom character draft unlinked from the project.");
        QueueRecoverySave();
    }

    public void CancelRemoveActiveDraft() => IsRemoveDraftConfirmationVisible = false;

    private void SelectProjectDraft(CharacterCatalogItem? character)
    {
        ResetModificationContext();
        if (character is not null
            && _draftIdsByRosterId.TryGetValue(character.Id, out var draftId))
        {
            var entry = Project.Drafts.FirstOrDefault(item => item.Id == draftId);
            if (entry is not null)
            {
                _activeDraftId = draftId;
                ActiveDraft = entry.Draft;
                return;
            }
        }
        _activeDraftId = null;
        ActiveDraft = null;
    }

    private void AddDraftToRoster(ProjectDraftEntry entry, bool select)
    {
        var rosterId = $"custom:{entry.Id:N}";
        _draftIdsByRosterId[rosterId] = entry.Id;
        var portraitPath = ResolveDraftPortraitPath(entry.Draft);
        var affinity = Enum.TryParse<CharacterAffinity>(entry.Draft.Gameplay?.Affinity, out var parsedAffinity)
            ? parsedAffinity
            : CharacterAffinity.Neutral;
        var item = new CharacterCatalogItem(
            rosterId,
            entry.Draft.DisplayName,
            CharacterDataConfidence.Confirmed,
            portraitPath,
            affinity,
            Origin: entry.Draft.Origin,
            PortraitMetadata: ResolveDraftPortraitMetadata(entry.Draft),
            Variants: DraftVariantSummaries(entry.Draft),
            StandardPortraitResourcePath: ResolveDraftStandardPortraitPath(entry.Draft),
            UniformPortraitResourcePath: ResolveDraftUniformPortraitPath(entry.Draft));
        Characters.Add(item);
        ApplySearchNow();
        NotifyFilterOptionsChanged();
        if (select) SelectedCharacter = item;
    }

    private void UpdateDraftRosterItem(Guid draftId, CharacterDraft draft)
    {
        var rosterId = $"custom:{draftId:N}";
        var row = RosterRows.FirstOrDefault(candidate => candidate.Character.Id == rosterId);
        if (row is null) return;

        // Keep the row object (and therefore the ListBox selection) stable while replacing the
        // immutable catalog value shown by the editor. This lets display-name edits propagate
        // immediately without causing Avalonia to rebuild selection state mid-keystroke.
        var character = row.Character with
        {
            DisplayName = draft.DisplayName,
            PortraitResourcePath = ResolveDraftPortraitPath(draft) ?? row.Character.PortraitResourcePath,
            PortraitMetadata = ResolveDraftPortraitMetadata(draft),
            Origin = draft.Origin,
            Variants = DraftVariantSummaries(draft),
            StandardPortraitResourcePath = ResolveDraftStandardPortraitPath(draft),
            UniformPortraitResourcePath = ResolveDraftUniformPortraitPath(draft),
        };
        row.Character = character;
        if (string.Equals(_selectedCharacter?.Id, rosterId, StringComparison.Ordinal))
        {
            _selectedCharacter = character;
            OnPropertyChanged(nameof(SelectedCharacter));
            OnPropertyChanged(nameof(SelectedPortraitSummary));
            NotifyPlayerCardChanged();
        }
    }

    public Task SaveDraftAsync() => SaveDraftWithPickerAsync(_ => Task.FromResult<string?>(DraftPackagePath));

    public async Task OpenLocalesJsonAsync()
    {
        using var operation = GlobalLog.BeginOperation("ui_locales_open");
        if (ActiveDraft is null)
        {
            SetWorkflowErrorStatus("Select or create a character before editing locales.");
            return;
        }

        try
        {
            GlobalLog.Info("locales_editor_open_started");
            if (string.IsNullOrWhiteSpace(_localesJsonPath) || !File.Exists(_localesJsonPath))
            {
                var directory = Path.Combine(Path.GetTempPath(), "VictoryTool", "locales");
                Directory.CreateDirectory(directory);
                _localesJsonPath = Path.Combine(directory, $"{SanitizeFileName(ActiveDraft.DisplayName)}-{Guid.NewGuid():N}.json");
                await File.WriteAllTextAsync(
                    _localesJsonPath,
                    CharacterLocalizationJson.Serialize(ActiveDraft.Localization),
                    CancellationToken.None);
                OnPropertyChanged(nameof(LocalesJsonPath));
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = _localesJsonPath,
                UseShellExecute = true,
            });
            SetWorkflowStatus("Edit the locales JSON and press Save when you are finished.");
            GlobalLog.Info("locales_editor_open_completed");
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GlobalLog.Error("locales_editor_open_failed", exception);
            SetUserErrorStatusMessage(exception.Message);
        }
    }

    public void OpenLogFile()
    {
        var path = GlobalLog.FilePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            GlobalLog.Warn("log_open_skipped", new Dictionary<string, object?>
            {
                ["reason"] = "log_unavailable",
            });
            SetWorkflowErrorStatus("The log is unavailable in this session.");
            return;
        }

        try
        {
            GlobalLog.Info("log_open_requested");
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
            });
            SetWorkflowStatus("Log opened. It is cleared automatically when the application starts.");
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GlobalLog.Error("log_open_failed", exception);
            SetWorkflowErrorStatus("The log could not be opened.");
        }
    }

    private async Task<bool> ApplyEditedLocalesAsync()
    {
        if (string.IsNullOrWhiteSpace(_localesJsonPath)) return true;
        if (!File.Exists(_localesJsonPath))
        {
            SetWorkflowErrorStatus("The temporary locales JSON cannot be found; open it again before saving.");
            return false;
        }

        var draft = ActiveDraft;
        try
        {
            var json = await File.ReadAllTextAsync(_localesJsonPath, CancellationToken.None);
            if (!ReferenceEquals(draft, ActiveDraft)) return false;
            var localization = CharacterLocalizationJson.Deserialize(json);
            ActiveDraft = draft! with { Localization = localization };
            if (_activeDraftId is { } draftId)
            {
                Project.UpdateDraft(draftId, ActiveDraft);
                UpdateDraftRosterItem(draftId, ActiveDraft);
            }
            RebuildLocalizationEditorRows();
            NotifyReviewChanged();
            QueueRecoverySave();
            return true;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            GlobalLog.Warn("locales_editor_apply_failed", exception: exception);
            SetWorkflowErrorStatus("The locales JSON is invalid: {0}", exception.Message);
            return false;
        }
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(value.Select(character => invalid.Contains(character) ? '_' : character).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "character" : sanitized;
    }

    private void SetDefaultShopAcquisition(Guid entryId)
    {
        Project.SetAcquisition(
            entryId,
            new BatchAcquisitionConfiguration(
                ShopSourceItemId: -306585094,
                ShopRarity: 6,
                ShopSpecialVariant: 0,
                IsFree: true,
                ShopSourceParameterId: 773487400));
        InvalidateExportPlan();
    }

    public void PreviewExport()
    {
        PreviewExportAsync().GetAwaiter().GetResult();
    }

    public async Task PreviewExportAsync()
    {
        if (IsBusy) return;
        SetOperation(DesktopOperation.Planning);
        try { await PrepareExportPlanAsync(); }
        finally { SetOperation(DesktopOperation.None); }
    }

    private string BuildDiagnosticStatus(IReadOnlyList<Diagnostic> diagnostics)
    {
        var blocking = diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        if (blocking.Length == 0) return Workflow("Export plan contains warnings. Review diagnostics before exporting.");
        var first = blocking[0];
        return Workflow("{0} export error(s). {1}: {2}{3}", blocking.Length,
            first.Code, DiagnosticMessage(first), DiagnosticRecoveryAction(first));
    }

    private void EnsureShopAcquisitionDefaults()
    {
        var entriesWithoutAcquisition = Project.Batch
            .Where(entry => entry.Acquisition is null)
            .ToArray();
        foreach (var entry in entriesWithoutAcquisition)
            SetDefaultShopAcquisition(entry.Id);
    }

    public async Task ExecuteExportAsync()
    {
        using var operation = GlobalLog.BeginOperation("ui_export_execute");
        if (IsBusy) return;
        if (CurrentExportPlan?.CanExport != true)
        {
            SetWorkflowErrorStatus("Preview and resolve every blocking diagnostic before exporting.");
            return;
        }

        try
        {
            GlobalLog.Info("export_execution_started");
            using var cancellation = new CancellationTokenSource();
            _exportCancellation = cancellation;
            IsExporting = true;
            ExportProgressMessage = Workflow("Preparing export…");
            var progress = new Progress<ExportProgress>(UpdateExportProgress);
            var completedPlan = CurrentExportPlan;
            var result = await Task.Run(
                () => _exportExecutor.ExecuteAsync(completedPlan, cancellation.Token, progress), cancellation.Token);
            SetWorkflowStatus("Export published to {0}.", result.OutputPath);
            SetGeneratedExportOutputPath(GetNextExportPath(result.OutputPath));
            CurrentExportPlan = completedPlan with { OutputPath = ExportOutputPath };
            GlobalLog.Info("export_execution_completed");
        }
        catch (OperationCanceledException) when (_exportCancellation?.IsCancellationRequested == true)
        {
            SetWorkflowStatus("Export cancelled.");
        }
        catch (Exception exception)
        {
            ReportExportFailure(exception, preview: false);
        }
        finally
        {
            _exportCancellation = null;
            IsExporting = false;
            ExportProgressMessage = string.Empty;
            _lastExportLogStage = null;
        }
    }

    private string? _lastExportLogStage;

    private void UpdateExportProgress(ExportProgress progress)
    {
        if (!IsExporting || _exportCancellation?.IsCancellationRequested == true) return;
        if (_lastExportLogStage != progress.Stage)
        {
            _lastExportLogStage = progress.Stage;
            GlobalLog.Info("phase", new Dictionary<string, object?> { ["name"] = progress.Stage });
        }
        var label = progress.Stage switch
        {
            "starting" => Workflow("Preparing export…"),
            "files" => Workflow("Copying files"),
            "model_dependencies" => Workflow("Copying model dependencies"),
            "animation_package" => Workflow("Opening animation resources"),
            "animation" => Workflow("Generating animation"),
            "motion_table" => Workflow("Registering animation family"),
            "references" => Workflow("Copying game references"),
            "loading_package" => Workflow("Opening character package"),
            "package_resources" => Workflow("Preparing character resources"),
            "portraits" => Workflow("Converting portraits"),
            "localization" => Workflow("Writing localizations"),
            "body" => Workflow("Writing body models"),
            "clothes" => Workflow("Writing clothes and shoes"),
            "models" => Workflow("Writing models"),
            "character_data" => Workflow("Writing character data"),
            "config_read" => Workflow("Reading configuration table"),
            "config_write" => Workflow("Saving configuration table"),
            "shop" => Workflow("Writing shop data"),
            "delivery" => Workflow("Writing delivery data"),
            "delivery_localization" => Workflow("Writing delivery text"),
            "integrity" => Workflow("Verifying files"),
            "publishing" => Workflow("Publishing export"),
            _ => progress.Stage,
        };
        ExportProgressMessage = string.IsNullOrWhiteSpace(progress.Item)
            ? label
            : $"{label}\n{progress.Item}";
    }

    private void ReportExportFailure(Exception exception, bool preview)
    {
        GlobalLog.Error(preview ? "export_preview_failed" : "export_execution_failed", exception);
        SetWorkflowErrorStatus(preview
            ? "Could not prepare the export. Check the log for details."
            : "Could not complete the export. Check the log for details.");
    }

    private static string GetNextExportPath(string previousPath)
    {
        var parent = Path.GetDirectoryName(previousPath) ?? Path.GetTempPath();
        var stem = Path.GetFileName(previousPath);
        var candidate = Path.Combine(parent, $"{stem} (2)");
        for (var suffix = 3; Directory.Exists(candidate) || File.Exists(candidate); suffix++)
            candidate = Path.Combine(parent, $"{stem} ({suffix})");
        return candidate;
    }

    public void ToggleLanguage()
    {
        SelectedLanguageCode = string.Equals(
            SelectedLanguageCode, "en", StringComparison.OrdinalIgnoreCase) ? "es" : "en";
    }

    public void UpdateLayoutWidth(double width)
    {
        LayoutDensity = width >= 1440
            ? LayoutDensity.Wide
            : width >= 1100
                ? LayoutDensity.Regular
                : LayoutDensity.Compact;
    }

    public void DuplicateSelectedBatchEntry()
    {
        if (SelectedBatchEntry is null) return;
        SelectedBatchEntry = Project.Duplicate(SelectedBatchEntry.Id);
        InvalidateExportPlan();
        RefreshBatch();
        SetWorkflowStatus("Character package duplicated in the batch.");
        QueueRecoverySave();
    }

    public void ToggleSelectedBatchEntry()
    {
        if (SelectedBatchEntry is null) return;
        var id = SelectedBatchEntry.Id;
        Project.SetEnabled(id, !SelectedBatchEntry.IsEnabled);
        InvalidateExportPlan();
        RefreshBatch(id);
        SetWorkflowStatus("Character package state updated.");
        QueueRecoverySave();
    }

    public void RemoveSelectedBatchEntry()
    {
        if (SelectedBatchEntry is null) return;
        RemoveBatchEntry(SelectedBatchEntry);
    }

    public void RemoveBatchEntry(BatchEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!Project.Batch.Any(candidate => candidate.Id == entry.Id)) return;
        Project.Remove(entry.Id);
        InvalidateExportPlan();
        if (SelectedBatchEntry?.Id == entry.Id)
            SelectedBatchEntry = null;
        RefreshBatch();
        SetWorkflowStatus("Character package removed from the batch.");
        QueueRecoverySave();
    }

    public void MoveSelectedBatchEntry(int offset)
    {
        if (SelectedBatchEntry is null) return;
        var id = SelectedBatchEntry.Id;
        var currentIndex = Project.Batch.ToList().FindIndex(entry => entry.Id == id);
        if (currentIndex < 0) return;
        Project.Move(id, currentIndex + offset);
        InvalidateExportPlan();
        RefreshBatch(id);
        QueueRecoverySave();
    }

    private void ScheduleSearch()
    {
        _searchCancellation?.Cancel();
        _searchCancellation?.Dispose();
        _searchCancellation = new CancellationTokenSource();
        _ = ApplySearchAsync(_searchCancellation.Token);
    }

    private async Task ApplySearchAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(150), cancellationToken);
            var source = Characters.ToArray();
            var query = CreateCatalogQuery();
            var filtered = await Task.Run(() => query.Apply(source), cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                FilteredCharacters.ReplaceWith(filtered);
                UpdateRosterRows(filtered);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void ApplySearchNow()
    {
        var query = CreateCatalogQuery();
        var filtered = query.Apply(Characters);
        FilteredCharacters.ReplaceWith(filtered);
        UpdateRosterRows(filtered);
    }

    private void UpdateRosterRows(IReadOnlyList<CharacterCatalogItem> characters)
    {
        var selectedCharacterId = SelectedCharacter?.Id;
        _rosterPortraitCancellation?.Cancel();
        _rosterPortraitCancellation?.Dispose();
        _rosterPortraitCancellation = null;

        CharacterRosterRow[] rows;
        CharacterRosterRow? selectedRow;
        _isUpdatingRosterRows = true;
        try
        {
            foreach (var row in RosterRows)
                row.Dispose();
            rows = characters.Select(character => new CharacterRosterRow(character)).ToArray();
            foreach (var row in rows) row.SetLanguage(SelectedLanguageCode);
            RosterRows.ReplaceWith(rows);

            selectedRow = selectedCharacterId is null
                ? null
                : rows.FirstOrDefault(row => row.Character.Id == selectedCharacterId);
            if (!ReferenceEquals(_selectedRosterRow, selectedRow))
            {
                _selectedRosterRow = selectedRow;
                OnPropertyChanged(nameof(SelectedRosterRow));
            }
        }
        finally
        {
            _isUpdatingRosterRows = false;
        }

        // A filter should preserve the active character when it still matches. Only clear
        // it when the character is genuinely outside the filtered result.
        if (selectedCharacterId is not null && selectedRow is null)
            SelectedCharacter = null;

        OnPropertyChanged(nameof(HasRosterCharacters));
        OnPropertyChanged(nameof(EmptyRosterMessage));
        ScheduleRosterPortraitLoads();
    }

    private void ScheduleRosterPortraitLoads()
    {
        _rosterPortraitCancellation?.Cancel();
        _rosterPortraitCancellation?.Dispose();
        _rosterPortraitCancellation = null;
        if (_portraitLoader is null || RosterRows.Count == 0) return;

        var rows = RosterRows.Where(row => !row.HasUniformPortrait).ToArray();
        if (rows.Length == 0) return;
        foreach (var row in rows) row.IsPortraitLoading = true;
        var cancellation = new CancellationTokenSource();
        _rosterPortraitCancellation = cancellation;
        _ = LoadRosterPortraitsAsync(rows, cancellation);
    }

    private async Task LoadRosterPortraitsAsync(
        IReadOnlyList<CharacterRosterRow> rows,
        CancellationTokenSource cancellation)
    {
        var nextIndex = -1;
        var workers = Enumerable.Range(0, Math.Min(RosterPortraitConcurrency, rows.Count))
            .Select(_ => LoadRosterPortraitWorkerAsync(rows, cancellation, () => Interlocked.Increment(ref nextIndex)))
            .ToArray();
        await Task.WhenAll(workers);
    }

    private async Task LoadRosterPortraitWorkerAsync(
        IReadOnlyList<CharacterRosterRow> rows,
        CancellationTokenSource cancellation,
        Func<int> nextIndex)
    {
        while (!cancellation.IsCancellationRequested)
        {
            var index = nextIndex();
            if ((uint)index >= (uint)rows.Count) return;
            await LoadRosterPortraitAsync(rows[index], cancellation.Token);
        }
    }

    private async Task LoadRosterPortraitAsync(CharacterRosterRow row, CancellationToken cancellationToken)
    {
        CharacterPortraitLoadResult? result = null;
        try
        {
            if (_rosterUniformResolver is not null && _playerCardAssetProfile is not null
                && row.Character.PortraitMetadata?.IncludesUniform != true
                && row.Character.BaseMetadata is { } metadata)
            {
                using var back = await _portraitLoader!.LoadAsync(
                    new CharacterPortraitRequest(row.Character, CharacterPortraitKind.Standard), cancellationToken);
                using var front = await _portraitLoader.LoadAsync(
                    new CharacterPortraitRequest(row.Character, CharacterPortraitKind.UniformCompatible), cancellationToken);
                var uniform = await _rosterUniformResolver.ResolveAsync(_playerCardAssetProfile,
                    new UniformPreviewRequest(metadata.Gender, metadata.BodyType,
                        metadata.SkinColorRgba == 0 ? 0xFFFFE4D0 : (metadata.SkinColorRgba >> 8) | (metadata.SkinColorRgba << 24),
                        SelectedLanguageCode, row.Character.UniformPreviewAsset,
                        ChestSize: metadata.ChestSize, UniformModel: metadata.UniformModel), cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (back.Bitmap is not null && front.Bitmap is not null && uniform.Texture is not null)
                {
                    using var shirt = DecodedTextureBitmapFactory.Create(uniform.Texture);
                    result = new CharacterPortraitLoadResult(PortraitBitmapComposer.Compose(back.Bitmap, shirt, front.Bitmap, 48), uniform.DiagnosticCode);
                }
            }
            result ??= await _portraitLoader!.LoadAsync(
                new CharacterPortraitRequest(row.Character, CharacterPortraitKind.RosterThumbnail), cancellationToken);
            if (cancellationToken.IsCancellationRequested || !RosterRows.Contains(row))
                return;

            row.UniformPortrait = result.Bitmap;
            result = null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // A missing or malformed portrait must not stop the rest of the roster.
        }
        finally
        {
            row.IsPortraitLoading = false;
            result?.Dispose();
        }
    }

    private void ClearRosterPortraits()
    {
        _rosterPortraitCancellation?.Cancel();
        _rosterPortraitCancellation?.Dispose();
        _rosterPortraitCancellation = null;
        foreach (var row in RosterRows)
            row.Dispose();
        RosterRows.Clear();
    }

    private CharacterCatalogQuery CreateCatalogQuery() => new(
        SearchText,
        new CharacterFilterSet(
            Affinities: SelectedAffinity is { } affinity ? [affinity] : null,
            Origins: SelectedOrigin is { } origin ? [origin] : null,
            Series: SelectedSeries is { } series ? [series] : null,
            AcademicYears: SelectedAcademicYear is { } academicYear ? [academicYear] : null,
            Genders: SelectedGender is { } gender ? [gender] : null,
            BodyTypes: SelectedBodyType is { } bodyType ? [bodyType] : null,
            Positions: SelectedPosition is { } position ? [position] : null,
            PlayStyles: SelectedPlayStyle is { } playStyle ? [playStyle] : null,
            Ranks: SelectedRank is { } rank ? [rank] : null,
            SpecialRarities: SelectedSpecialRarity is { } rarity ? [rarity] : null,
            OriginGames: _selectedRosterOriginGame is { } game ? [game] : null,
            Teams: _selectedRosterTeams.ToArray()),
        SelectedCharacterSort) { Locale = SelectedLanguageCode, Descending = _rosterSortDescending };

    private IReadOnlyList<int> DistinctBaseValues(Func<CharacterBaseMetadata, int> selector) => Characters
        .Where(character => character.BaseMetadata is not null)
        .Select(character => selector(character.BaseMetadata!))
        .Distinct()
        .Order()
        .ToArray();

    private IReadOnlyList<int> DistinctVariantValues(Func<CharacterVariantSummary, int> selector) => Characters
        .SelectMany(character => character.Variants ?? [])
        .Select(selector)
        .Distinct()
        .Order()
        .ToArray();

    private void NotifyFilterOptionsChanged()
    {
        NotifyRosterFilterChoicesChanged();
        OnPropertyChanged(nameof(SeriesOptions));
        OnPropertyChanged(nameof(AcademicYearOptions));
        OnPropertyChanged(nameof(GenderOptions));
        OnPropertyChanged(nameof(IdentitySeriesChoices));
        OnPropertyChanged(nameof(IdentityOriginGameChoices));
        OnPropertyChanged(nameof(IdentityGenderChoices));
        OnPropertyChanged(nameof(IdentityAcademicYearChoices));
        OnPropertyChanged(nameof(BodyTypeOptions));
        OnPropertyChanged(nameof(BodyTypeChoices));
        OnPropertyChanged(nameof(PositionOptions));
        OnPropertyChanged(nameof(PlayStyleOptions));
        OnPropertyChanged(nameof(RankOptions));
        OnPropertyChanged(nameof(SpecialRarityOptions));
    }

    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);

    private void RefreshBatch(Guid? selectedId = null)
    {
        Batch.ReplaceWith(Project.Batch);
        OnPropertyChanged(nameof(HasBatchEntries));
        if (selectedId is not null)
            SelectedBatchEntry = Batch.FirstOrDefault(entry => entry.Id == selectedId);
    }

    private void UpdateSelectedBatchAcquisition(
        Func<BatchAcquisitionConfiguration, BatchAcquisitionConfiguration> update)
    {
        if (SelectedBatchEntry is null) return;
        var current = SelectedBatchEntry.Acquisition ?? new BatchAcquisitionConfiguration();
        var updated = update(current);
        var id = SelectedBatchEntry.Id;
        Project.SetAcquisition(id, updated);
        InvalidateExportPlan();
        RefreshBatch(id);
        QueueRecoverySave();
    }

    private async Task SaveSettingsAsync()
    {
        if (_settingsStore is null) return;
        try
        {
            await _settingsStore.SaveAsync(
                new ApplicationSettings(
                    IsWorkspaceReady ? GameDumpInput : null,
                    SelectedLanguageCode,
                    RosterPaneWidth,
                    PreviewPaneWidth),
                CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetWorkflowErrorStatus("Application settings could not be saved: {0}", exception.Message);
        }
    }

    private static double NormalizePaneWidth(double value, double fallback) =>
        double.IsFinite(value) ? Math.Max(280, value) : fallback;


}

internal static class ObservableCollectionExtensions
{
    public static void ReplaceWith<T>(this ObservableCollection<T> collection, IEnumerable<T> values)
    {
        collection.Clear();
        foreach (var value in values) collection.Add(value);
    }
}
