using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.League;

/// <summary>
/// A conference within a <see cref="LeagueStructure"/>. Temporal coverage (which dates
/// this conference arrangement was in effect) is carried by the enclosing
/// <see cref="LeagueStructure"/>, not by the conference itself. Owns a collection of
/// <see cref="Division"/> child entities. Never constructed or mutated outside of the
/// League aggregate.
/// </summary>
public class Conference : Entity<ConferenceId>
{
    private readonly List<Division> _divisions;

    internal Conference(ConferenceId id, string name, IEnumerable<Division> divisions)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Conference name must not be empty.");

        Name = name.Trim();
        _divisions = divisions.ToList();
    }

    public string Name { get; private set; }
    public IReadOnlyList<Division> Divisions => _divisions.AsReadOnly();

    internal Division AddDivision(DivisionId id, string name)
    {
        var division = new Division(id, Id, name);
        _divisions.Add(division);
        return division;
    }

    internal Division? GetDivision(DivisionId id) =>
        _divisions.FirstOrDefault(d => d.Id.Equals(id));

    internal void Rename(string newName) => Name = newName.Trim();
}
