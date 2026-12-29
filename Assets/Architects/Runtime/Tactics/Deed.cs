namespace Architects.Tactics
{
    public enum DeedKind { Freed, Revived, Carried, Neutralized }

    /// <summary>One thing somebody did that belongs in a service record.</summary>
    public sealed record Deed(DeedKind Kind, Hunter By, Hunter Whom);
}
