namespace BlogApi.DTOs;

public record PostResponseDto(
    Guid Id,
    string Title,
    string Content,
    DateTime CreatedAt,
    UserResponseDto Author
);
