namespace EkipGorevApi.Domain;

public enum UserRole
{
    Member,
    Manager
}

public class User
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public UserRole Role { get; init; }
}
