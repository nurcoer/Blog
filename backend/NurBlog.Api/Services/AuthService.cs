using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NurBlog.Api.Data;
using NurBlog.Api.Models;

namespace NurBlog.Api.Services;

public class AuthService(BlogDb db)
{
    public const int MinPasswordLength = 10;
    private static readonly PasswordHasher<AdminUser> Hasher = new();

    public Task<bool> HasAdminAsync() => db.Admins.AnyAsync();

    public async Task CreateAdminAsync(string? password)
    {
        if (password is null || password.Length < MinPasswordLength)
            throw new UserInputException($"Parola en az {MinPasswordLength} karakter olmalı.");
        var admin = new AdminUser();
        admin.PasswordHash = Hasher.HashPassword(admin, password);
        db.Admins.Add(admin);
        await db.SaveChangesAsync();
    }

    public async Task<bool> VerifyAsync(string? password) =>
        password is not null
        && await db.Admins.SingleOrDefaultAsync() is { } admin
        && Hasher.VerifyHashedPassword(admin, admin.PasswordHash, password) != PasswordVerificationResult.Failed;
}