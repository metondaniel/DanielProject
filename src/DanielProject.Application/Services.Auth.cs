using System.IdentityModel.Tokens.Jwt;

namespace DanielProject.Application;

public interface IAuthService
{
    LoginResponse Login(LoginRequest request);
}

internal sealed class AuthService : IAuthService
{
    private readonly IUsersProvider _users;
    private readonly ITokenService _token;

    public AuthService(IUsersProvider users, ITokenService token)
    {
        _users = users; _token = token;
    }

    public LoginResponse Login(LoginRequest request)
    {
        var user = _users.GetUsers().FirstOrDefault(u =>
            string.Equals(u.Email, request.Email, StringComparison.OrdinalIgnoreCase) &&
            u.Password == request.Password);

        if (user is null) throw new UnauthorizedAccessException("Invalid credentials");

        var token = _token.CreateToken(user);
        return new LoginResponse
        {
            Token = token,
            User = new { sub = user.Sub, email = user.Email, role = user.Role }
        };
    }
}
