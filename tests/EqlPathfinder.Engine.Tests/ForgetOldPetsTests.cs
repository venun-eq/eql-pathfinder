using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Parsing;

namespace EqlPathfinder.Engine.Tests;

/// <summary>A summoned pet's name is yours until a session starts, another pet speaks, it dies or you reincarnate; a charm's label ends with the charm.</summary>
public class ForgetOldPetsTests
{
    private static readonly DateTime T0 = new(2026, 11, 26, 0, 50, 0);

    private static List<LogEvent> Run(HashSet<string> pets, params string[] lines)
    {
        var parser = new LineParser("Venun", pets);
        var all = new List<LogEvent>();
        int i = 0;
        foreach (var l in lines)
            if (parser.Parse(new LogLine(T0.AddSeconds(i++), l)) is { } e) all.Add(e);
        return all;
    }

    private const string Told = "Joner told you, 'Attacking a sarcophagus sentry Master.'";
    private const string Hit = "Joner hits a fierce impaler for 40 points of damage.";

    [Fact]
    public void ASummonedPetIsYoursUntilTheNextSession()
    {
        var pets = new HashSet<string>();
        Assert.Single(Run(pets, Told, Hit).OfType<DamageDealt>());
        Assert.Empty(Run(pets, "Welcome to EverQuest Legends!", Hit).OfType<DamageDealt>());
        Assert.Empty(pets);
    }

    [Fact]
    public void AStaleCheckpointSetHealsAtTheSessionStart()
    {
        var pets = new HashSet<string> { "Joner", "Labtik" };
        Assert.Empty(Run(pets, "Welcome to EverQuest Legends!", Hit).OfType<DamageDealt>());
        Assert.Empty(pets);
    }

    [Fact]
    public void AnotherPetSpeakingKeepsBoth()
    {
        var pets = new HashSet<string>();
        var dmg = Run(pets, Told, "Labtik told you, 'Attacking a rat Master.'", Hit).OfType<DamageDealt>();
        Assert.Single(dmg);   // from Kunark a pet class can have two or three at once: a new one does not push out the last
        Assert.Equal(new HashSet<string> { "Joner", "Labtik" }, pets);
    }

    [Fact]
    public void ASlainPetAndAReincarnationForgetIt()
    {
        var pets = new HashSet<string>();
        Assert.Empty(Run(pets, Told, "Joner has been slain by a fierce impaler!", Hit).OfType<DamageDealt>());
        pets = [];
        Assert.Empty(Run(pets, Told, "You have gained the ability \"Class Reincarnation: Cleric\" at a cost of 0 ability points.", Hit).OfType<DamageDealt>());
    }

    [Fact]
    public void AnEndedCharmsLabelDoesNotNameLaterPetDamage()
    {
        var tracker = new FightTracker("Venun", new FightContext(), _ => { });
        tracker.Apply(new PetIdentified(T0, "A cauldron hammerhead", true));
        tracker.Apply(new DamageDealt(T0.AddSeconds(5), DamageSource.Melee, "a fierce impaler", 10, null, false));
        tracker.Apply(new DamageDealt(T0.AddSeconds(6), DamageSource.Pet, "a fierce impaler", 30, null, false, "Joner"));
        var fight = Assert.Single(tracker.Open);
        Assert.Contains("Joner", fight.Fighters.Keys);
        Assert.DoesNotContain("A cauldron hammerhead", fight.Fighters.Keys);
    }
}
