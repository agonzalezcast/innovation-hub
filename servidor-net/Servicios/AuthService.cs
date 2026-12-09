using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;
public class AuthService(InnovationHubContext db)
{
    private static bool Text(string? s, int min, int max) => s != null && s.Trim().Length >= min && s.Trim().Length <= max;
    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    /// <summary>Valida la sesión indicada en el encabezado de autorización.</summary>
    /// <param name="authorization">Encabezado que contiene el token Bearer.</param>
    /// <param name="required">Indica si se exige una sesión.</param>
    /// <returns>El usuario activo o null cuando la sesión es opcional y no se envió un token.</returns>
    public async Task<User?> CurrentAsync(string? authorization, bool required = true)
    {
        if (string.IsNullOrEmpty(authorization) && !required) return null;
        if (authorization == null || !Regex.IsMatch(authorization, "^Bearer [a-fA-F0-9]{64}$", RegexOptions.IgnoreCase)) throw new ApiException(401, "UNAUTHENTICATED", "Inicie sesión");
        var tokenHash = Hash(authorization[7..]);
        return await db.Sessions.Where(s => s.TokenHash == tokenHash && s.ExpiresAt > DateTime.UtcNow && s.User.Active).Select(s => s.User).FirstOrDefaultAsync()
            ?? throw new ApiException(401, "UNAUTHENTICATED", "Sesión inválida");
    }
    /// <summary>Construye la respuesta del perfil propio sin exponer credenciales.</summary>
    /// <param name="u">Usuario cuyos datos se consultan.</param>
    /// <returns>Los datos públicos y personales permitidos del usuario.</returns>
    public async Task<UserSelfDto> RepresentAsync(User u)
    {
        var skills = await db.Users.Where(x => x.Id == u.Id).SelectMany(x => x.Skills).OrderBy(x => x.Name).Select(x => new SkillDto(x.Id.ToString(), x.Name)).ToListAsync();
        var interests = await db.UserInterests.Where(x => x.UserId == u.Id).OrderBy(x => x.Position).Select(x => x.Value).ToListAsync();
        return new(u.Id.ToString(), string.Join(" ", new[] { u.FirstName, u.LastName, u.SecondLastName }.Where(x => !string.IsNullOrWhiteSpace(x))), u.MemberType, u.Career, u.Description, skills, interests, u.Availability, u.PortfolioUrl, u.FirstName, u.LastName, u.SecondLastName, u.Email, u.Active, DateTime.SpecifyKind(u.CreatedAt, DateTimeKind.Utc), DateTime.SpecifyKind(u.UpdatedAt, DateTimeKind.Utc));
    }
    /// <summary>Valida los datos y registra un usuario con contraseña protegida.</summary>
    /// <param name="d">Datos del formulario de registro.</param>
    /// <returns>El perfil de la cuenta creada.</returns>
    public async Task<UserSelfDto> RegisterAsync(RegisterDto d)
    {
        if (!Text(d.FirstName,1,80) || !Text(d.LastName,1,80) || (d.SecondLastName != null && d.SecondLastName.Trim().Length > 80) || !Text(d.Email,3,254) || !Regex.IsMatch(d.Email!.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$") || d.Password == null || d.Password.Length < 8 || Encoding.UTF8.GetByteCount(d.Password) > 72 || d.Password != d.PasswordConfirmation || !d.AcceptTerms || !new[] { "Estudiante", "Docente", "Administrativo" }.Contains(d.MemberType) || !Text(d.Career,1,120)) throw new ApiException(400,"VALIDATION_ERROR","Los datos enviados no son válidos");
        var email = d.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email)) throw new ApiException(409,"CONFLICT","El correo ya está registrado");
        var now = DateTime.UtcNow;
        var user = new User { FirstName=d.FirstName!.Trim(), LastName=d.LastName!.Trim(), SecondLastName=d.SecondLastName?.Trim() ?? "", Email=email, PasswordHash=BCrypt.Net.BCrypt.HashPassword(d.Password, 12), MemberType=d.MemberType!, Career=d.Career!.Trim(), Description="", Availability="", Active=true, CreatedAt=now, UpdatedAt=now };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return await RepresentAsync(user);
    }
    /// <summary>Verifica las credenciales y crea una sesión.</summary>
    /// <param name="d">Correo y contraseña del usuario.</param>
    /// <returns>El token de sesión y los datos del usuario.</returns>
    public async Task<LoginResponse> LoginAsync(LoginDto d)
    {
        if (!Text(d.Email,3,254) || string.IsNullOrEmpty(d.Password) || Encoding.UTF8.GetByteCount(d.Password) > 72) throw new ApiException(400,"VALIDATION_ERROR","Los datos enviados no son válidos");
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == d.Email!.Trim().ToLower());
        bool valid = false;
        if (user != null && user.Active) { try { valid = BCrypt.Net.BCrypt.Verify(d.Password, user.PasswordHash); } catch (BCrypt.Net.SaltParseException) { } }
        if (!valid) throw new ApiException(401,"UNAUTHENTICATED","Credenciales incorrectas");
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        db.Sessions.Add(new Session { UserId=user!.Id, TokenHash=Hash(token), ExpiresAt=DateTime.UtcNow.AddDays(7) });
        await db.SaveChangesAsync();
        return new(token, await RepresentAsync(user));
    }
    /// <summary>Invalida la sesión indicada en el encabezado.</summary>
    /// <param name="authorization">Encabezado que contiene el token de la sesión.</param>
    public async Task LogoutAsync(string? authorization)
    {
        await CurrentAsync(authorization);
        var hash = Hash(authorization![7..]);
        await db.Sessions.Where(x => x.TokenHash == hash).ExecuteDeleteAsync();
    }
}
