using System.Text.RegularExpressions;

namespace StudentContingent.Domain.Model;

// Форматы реквизитов для учёта в карточке, а не решение о юридической
// допустимости документа для поступления или проверка его подлинности.
public static class DocumentRules
{
    public const string RussianPassport = "Паспорт РФ";
    public const string TravelPassport = "Заграничный паспорт РФ";
    public const string BirthCertificate = "Свидетельство о рождении РФ";
    public const string ForeignPassport = "Иностранный паспорт";
    public const string ResidencePermit = "Вид на жительство";
    public const string ForeignResidencePermit = "Вид на жительство иностранного гражданина";
    public const string StatelessResidencePermit = "Вид на жительство лица без гражданства";
    public const string TemporaryRussianId = "Временное удостоверение личности гражданина РФ";
    public const string TemporaryStatelessId = "Временное удостоверение личности лица без гражданства";
    public const string StatelessTemporaryResidence = "Разрешение на временное проживание лица без гражданства";
    public const string MarriageCertificate = "Свидетельство о заключении брака";
    public const string NameChangeCertificate = "Свидетельство о перемене имени";
    public const string BenefitDocument = "Документ, подтверждающий льготу";
    public const string OtherPrefix = "Другой документ: ";
    public const string OtherIdentityPrefix = "Иной документ, удостоверяющий личность: ";
    public const string OtherSupportingPrefix = "Другой подтверждающий документ: ";
    public const string OtherMigrationPrefix = "Другой миграционный документ: ";
    private static readonly string[] OtherPrefixes = { OtherIdentityPrefix, OtherSupportingPrefix, OtherMigrationPrefix, OtherPrefix };
    // Единый справочник: вид, назначение, обязательность серии, длины цифровых реквизитов.
    // null означает, что реквизит не ограничен фиксированным количеством цифр.
    private sealed record DocumentRule(string Type, DocumentCategory Category, bool RequiresSeries,
        int? SeriesDigits = null, int? NumberDigits = null);

    private static readonly DocumentRule[] Rules =
    {
        new(RussianPassport, DocumentCategory.Identity, true, 4, 6),
        new(TravelPassport, DocumentCategory.Identity, true, 2, 7),
        new(ForeignPassport, DocumentCategory.Identity, false),
        new(TemporaryRussianId, DocumentCategory.Identity, false),
        new(TemporaryStatelessId, DocumentCategory.Identity, false),
        new(StatelessResidencePermit, DocumentCategory.Identity, false),
        new(StatelessTemporaryResidence, DocumentCategory.Identity, false),
        new(BirthCertificate, DocumentCategory.Supporting, true, NumberDigits: 6),
        new(MarriageCertificate, DocumentCategory.Supporting, false),
        new(NameChangeCertificate, DocumentCategory.Supporting, false),
        new(BenefitDocument, DocumentCategory.Supporting, false),
        new(ForeignResidencePermit, DocumentCategory.Migration, false)
    };

    public static IReadOnlyList<string> Types { get; } = Array.AsReadOnly(Rules.Select(r => r.Type).ToArray());
    public static int OtherNameMaxLength => 100 - OtherPrefix.Length;

    public static DocumentCategory CategoryFor(string? type)
    {
        if (RuleFor(type) is { } rule) return rule.Category;
        return Prefix(type) switch
        {
            OtherIdentityPrefix => DocumentCategory.Identity, OtherSupportingPrefix => DocumentCategory.Supporting,
            OtherMigrationPrefix => DocumentCategory.Migration, _ => DocumentCategory.Unspecified
        };
    }

    public static string CategoryLabel(DocumentCategory category) => category switch
    {
        DocumentCategory.Identity => "Документы, удостоверяющие личность",
        DocumentCategory.Supporting => "Подтверждающие документы",
        DocumentCategory.Migration => "Миграционные документы",
        _ => "Требуется уточнить назначение"
    };
    public static string PrefixFor(DocumentCategory category) => category switch
    {
        DocumentCategory.Identity => OtherIdentityPrefix, DocumentCategory.Supporting => OtherSupportingPrefix,
        DocumentCategory.Migration => OtherMigrationPrefix, _ => OtherPrefix
    };
    public static bool IsResidencePermit(string? type) => KnownType(type) is ResidencePermit or ForeignResidencePermit or StatelessResidencePermit;

    public static string? KnownType(string? type)
    {
        var value = (type ?? "").Trim();
        if (FieldRules.IsRussianPassport(value)) return RussianPassport;
        if (value.Equals("Загранпаспорт РФ", StringComparison.OrdinalIgnoreCase)) return TravelPassport;
        if (value.Equals("Свидетельство о рождении", StringComparison.OrdinalIgnoreCase)) return BirthCertificate;
        if (value.Equals(ResidencePermit, StringComparison.OrdinalIgnoreCase)) return ResidencePermit;
        return Types.FirstOrDefault(t => t.Equals(value, StringComparison.OrdinalIgnoreCase));
    }

    private static string? Prefix(string? type) => OtherPrefixes.FirstOrDefault(p => (type ?? "").StartsWith(p.TrimEnd(), StringComparison.OrdinalIgnoreCase));
    public static bool IsOther(string? type) => Prefix(type) != null;
    public static string OtherName(string? type) => Prefix(type) is { } prefix ? type![prefix.TrimEnd().Length..].TrimStart() : "";
    private static DocumentRule? RuleFor(string? type)
    {
        var known = KnownType(type);
        return Rules.FirstOrDefault(r => r.Type == known);
    }
    public static bool RequiresSeries(string? type) => RuleFor(type)?.RequiresSeries ?? false;
    public static int? SeriesDigits(string? type) => RuleFor(type)?.SeriesDigits;
    public static int? NumberDigits(string? type) => RuleFor(type)?.NumberDigits;

    public static IReadOnlyDictionary<string, string> GetErrors(IdentityDocument document, DateTime birthDate,
        IEnumerable<IdentityDocument>? documents = null)
    {
        var copy = Copy(document);
        var errors = ValidateFields(copy, birthDate);
        if (documents != null && IsDuplicate(document, documents))
            errors.TryAdd(nameof(IdentityDocument.Number), "Такой документ уже добавлен в эту карточку. Уберите повторную запись.");
        return errors;
    }

    public static void NormalizeAndValidate(IdentityDocument document, DateTime birthDate)
    {
        var copy = Copy(document);
        var errors = ValidateFields(copy, birthDate);
        if (errors.Count != 0) throw new InvalidOperationException(errors.First().Value);
        document.DocumentType = copy.DocumentType;
        document.Series = copy.Series;
        document.Number = copy.Number;
        document.IssuedBy = copy.IssuedBy;
    }

    public static bool IsDuplicate(IdentityDocument document, IEnumerable<IdentityDocument> documents)
    {
        var key = Key(document);
        return key != null && documents.Count(d => Key(d) == key) > 1;
    }

    public static void ValidateNoDuplicates(IEnumerable<IdentityDocument> documents)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var document in documents)
            if (Key(document) is { } key && !keys.Add(key))
                throw new InvalidOperationException("Такой документ уже добавлен в эту карточку. Уберите повторную запись.");
    }

    private static Dictionary<string, string> ValidateFields(IdentityDocument d, DateTime birthDate)
    {
        var errors = new Dictionary<string, string>();
        void Check(string field, Action action)
        {
            try { action(); }
            catch (InvalidOperationException ex) { errors[field] = ex.Message; }
        }
        Check(nameof(d.DocumentType), () =>
        {
            var value = EntityValidation.Text(d.DocumentType, "Вид документа", 200);
            if (KnownType(value) is { } known)
            {
                if (known == ResidencePermit)
                    throw new InvalidOperationException("Уточните владельца ВНЖ: иностранный гражданин или лицо без гражданства.");
                d.DocumentType = known;
            }
            else if (IsOther(value))
            {
                var name = EntityValidation.Text(OtherName(value), "Название другого документа", OtherNameMaxLength);
                if (KnownType(name) != null || IsOther(name))
                    throw new InvalidOperationException("Для известного документа выберите его вид из списка.");
                if (CategoryFor(value) == DocumentCategory.Unspecified)
                    throw new InvalidOperationException("Уточните назначение другого документа: удостоверение личности, подтверждающий или миграционный.");
                d.DocumentType = PrefixFor(CategoryFor(value)) + name;
            }
            else throw new InvalidOperationException("Выберите вид документа из списка. Для иного документа выберите «Другой документ» и укажите название.");
        });
        var type = KnownType(d.DocumentType);
        Check(nameof(d.Series), () =>
        {
            if (SeriesDigits(type) is { } count)
                d.Series = FieldRules.PassportDigits(d.Series, count,
                    type == RussianPassport ? "Серия паспорта РФ" : "Серия загранпаспорта РФ");
            else if (type == BirthCertificate)
            {
                d.Series = EntityValidation.Text(d.Series, "Серия свидетельства о рождении", 20).Replace(" ", "").ToUpperInvariant();
                if (!Regex.IsMatch(d.Series, @"\A[IVXLCDM]+-[А-ЯЁ]{2}\z"))
                    throw new InvalidOperationException("Серия свидетельства: римские цифры латинскими буквами, дефис и две русские буквы. Например: I-МЮ.");
            }
            else d.Series = EntityValidation.Text(d.Series, "Серия документа", 20, false);
        });
        Check(nameof(d.Number), () =>
        {
            if (NumberDigits(type) is { } count)
                d.Number = FieldRules.PassportDigits(d.Number, count, type switch
                {
                    RussianPassport => "Номер паспорта РФ", TravelPassport => "Номер загранпаспорта РФ",
                    _ => "Номер свидетельства о рождении"
                });
            else d.Number = EntityValidation.Text(d.Number, "Номер документа", 30);
        });
        Check(nameof(d.IssueDate), () =>
        {
            if (d.IssueDate == default || d.IssueDate.Date < birthDate.Date || d.IssueDate.Date > DateTime.Today)
                throw new InvalidOperationException("Дата выдачи: не раньше рождения и не позже сегодняшнего дня.");
        });
        Check(nameof(d.IssuedBy), () => d.IssuedBy = EntityValidation.Text(d.IssuedBy, "Кем выдан", 500));
        return errors;
    }

    private static string? Key(IdentityDocument d)
    {
        if (string.IsNullOrWhiteSpace(d.DocumentType) || string.IsNullOrWhiteSpace(d.Number)) return null;
        string Part(string? value) => Regex.Replace(value ?? "", @"\s+", "").ToUpperInvariant();
        var type = IsResidencePermit(d.DocumentType) ? ResidencePermit
            : IsOther(d.DocumentType) ? OtherName(d.DocumentType) : KnownType(d.DocumentType) ?? d.DocumentType;
        return Part(type) + "\u001f" + Part(d.Series) + "\u001f" + Part(d.Number);
    }

    private static IdentityDocument Copy(IdentityDocument d) => new()
    {
        DocumentType = d.DocumentType, Series = d.Series, Number = d.Number,
        IssueDate = d.IssueDate, IssuedBy = d.IssuedBy
    };
}
