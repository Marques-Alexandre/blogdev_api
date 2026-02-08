namespace BlogApi.DTOs;

public record AuthResponseDto(
    string Token,
    UserResponseDto User
);
