using DanielProject.Application;
using Microsoft.Extensions.Options;

namespace DanielProject.Infrastructure.Services;

public sealed class UsersProvider : IUsersProvider
{
    private readonly IOptions<MockAuthOptions> _opts;
    public UsersProvider(IOptions<MockAuthOptions> opts) => _opts = opts;

    public IReadOnlyList<MockUser> GetUsers() => _opts.Value.Users;
}
