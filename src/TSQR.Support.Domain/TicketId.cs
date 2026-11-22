namespace TSQR.Support.Domain;

public sealed class TicketId(int value) : ValueObject, IIntegerId
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
