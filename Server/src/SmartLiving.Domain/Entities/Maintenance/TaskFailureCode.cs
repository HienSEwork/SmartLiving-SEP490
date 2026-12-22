namespace SmartLiving.Domain.Entities;

/// <summary>Main reason a technician could not repair, chosen from a list so the next visit can be prepared (FE-12, UC-59).</summary>
public static class TaskFailureCode
{
    public const string MissingParts = "MissingParts";
    public const string MissingTools = "MissingTools";
    /// <summary>Too damaged to repair: the equipment has to be replaced.</summary>
    public const string NeedsReplacement = "NeedsReplacement";
    /// <summary>Work for another trade, e.g. electrical instead of plumbing.</summary>
    public const string WrongSpecialty = "WrongSpecialty";
    public const string UnknownCause = "UnknownCause";
    /// <summary>The room was closed or the resident was not there; nothing could be checked.</summary>
    public const string NoAccess = "NoAccess";
    public const string CostNotAgreed = "CostNotAgreed";
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> All =
        [MissingParts, MissingTools, NeedsReplacement, WrongSpecialty, UnknownCause, NoAccess, CostNotAgreed, Other];

    /// <summary>The reason says nothing useful without naming the part, the tool or the problem.</summary>
    public static bool NeedsDetail(string code) => code is MissingParts or MissingTools or Other;
}
