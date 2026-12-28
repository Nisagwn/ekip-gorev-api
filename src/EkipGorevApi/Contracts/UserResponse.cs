using EkipGorevApi.Domain;

namespace EkipGorevApi.Contracts;

public record UserResponse(int Id, string Name, UserRole Role);
