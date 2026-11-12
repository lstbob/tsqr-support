namespace TSQR.Support.Domain;

public sealed class IncidentId(int value) : ValueObject
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
