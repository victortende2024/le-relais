using System;
using System.Collections.Generic;
using System.Text;

namespace LeRelais.Infrastructure.Auth;

public class JwtOptions
{
    public string Issuer { get; set; } = "LeRelais";
    public string Audience { get; set; } = "LeRelais";
    public string SigningKey { get; set; } = default!;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
