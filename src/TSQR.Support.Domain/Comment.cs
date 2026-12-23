namespace TSQR.Support.Domain;

public sealed class CommentId(int value) : ValueObject, IIntegerId
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}

public sealed record CommentAuthor(Guid MemberId, bool IsStaff);

public sealed class Comment : Entity<CommentId>
{
    public Guid AuthorMemberId { get; }
    public bool AuthorIsStaff { get; }
    public string Body { get; }
    public DateTime CreatedAt { get; }

    internal Comment(Guid authorMemberId, bool authorIsStaff, string body, DateTime createdAt)
        : base(new CommentId(0))
    {
        AuthorMemberId = authorMemberId;
        AuthorIsStaff = authorIsStaff;
        Body = body;
        CreatedAt = createdAt;
    }
}
