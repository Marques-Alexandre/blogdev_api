using BlogApi.Data;
using BlogApi.DTOs;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/posts")]
[Authorize]
public class PostsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PostsController(AppDbContext context)
    {
        _context = context;
    }

    private Guid UserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var posts = await _context.Posts
            .Include(p => p.User)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostResponseDto(
                p.Id,
                p.Title,
                p.Content,
                p.CreatedAt,
                new UserResponseDto(
                    p.User.Id,
                    p.User.Name,
                    p.User.Email,
                    p.User.Role
                )
            ))
            .ToListAsync();

        return Ok(posts);
    }

    [HttpPost]
    public async Task<IActionResult> Create(PostDto dto)
    {
        var post = new Post
        {
            Title = dto.Title,
            Content = dto.Content,
            UserId = UserId
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        var created = await _context.Posts
            .Include(p => p.User)
            .FirstAsync(p => p.Id == post.Id);

        var response = new PostResponseDto(
            created.Id,
            created.Title,
            created.Content,
            created.CreatedAt,
            new UserResponseDto(
                created.User.Id,
                created.User.Name,
                created.User.Email,
                created.User.Role
            )
        );

        return Ok(response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, PostDto dto)
    {
        var post = await _context.Posts.FindAsync(id);
        if (post == null) return NotFound();

        if (post.UserId != UserId)
            return Forbid();

        post.Title = dto.Title;
        post.Content = dto.Content;

        await _context.SaveChangesAsync();

        var updated = await _context.Posts
            .Include(p => p.User)
            .FirstAsync(p => p.Id == id);

        var response = new PostResponseDto(
            updated.Id,
            updated.Title,
            updated.Content,
            updated.CreatedAt,
            new UserResponseDto(
                updated.User.Id,
                updated.User.Name,
                updated.User.Email,
                updated.User.Role
            )
        );

        return Ok(response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var post = await _context.Posts.FindAsync(id);
        if (post == null || post.UserId != UserId)
            return Forbid();

        _context.Posts.Remove(post);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
