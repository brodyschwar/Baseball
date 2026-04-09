using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.League;

/// <summary>
/// A division within a conference. Owned by the <see cref="League"/> aggregate via its
/// parent <see cref="Conference"/> and grandparent <see cref="LeagueStructure"/>. Temporal
/// coverage (which dates this division was in effect) is carried by the enclosing
/// <see cref="LeagueStructure"/>, not by the division itself. Never constructed or
/// mutated outside of the League aggregate.
/// </summary>
public class Division : Entity<DivisionId>
{
    internal Division(DivisionId id, ConferenceId conferenceId, string name)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Division name must not be empty.");

        ConferenceId = conferenceId;
        Name = name.Trim();
    }

    /// <summary>The conference this division belongs to. Stored for flat <c>GetDivisionById</c> lookups.</summary>
    public ConferenceId ConferenceId { get; }

    public string Name { get; private set; }

    internal void Rename(string newName) => Name = newName.Trim();
}
