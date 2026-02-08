namespace BlogApi.DTOs;

public record UserCreateDto(
    string Name,
    string Email,
    string Password,
    string Role
);
