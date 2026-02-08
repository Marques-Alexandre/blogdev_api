namespace BlogApi.DTOs;

public record UserUpdateDto(
    string Name,
    string Email,
    string Role
);
