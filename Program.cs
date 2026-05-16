using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

// Create application builder
var builder = WebApplication.CreateBuilder(args);


// Configure PostgreSQL database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(
        "Host=localhost;Port=6022;Database=authorization;Username=postgres;Password=12345");
});


// Configure ASP.NET Core Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Weak password rules for educational purposes only
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.Password.RequiredLength = 1;
    options.Password.RequiredUniqueChars = 0;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();


// Secret key used to sign JWT tokens
// Must be at least 32 characters long
var key = "a-very-long-and-secret-sequrity-key-long-atleast-32-chars"u8.ToArray();


// Configure JWT authentication
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Validate token issuer
            ValidateIssuer = true,

            // Validate token audience
            ValidateAudience = true,

            // Validate token expiration
            ValidateLifetime = true,

            // Validate secret signing key
            ValidateIssuerSigningKey = true,

            // Expected issuer
            ValidIssuer = "learning-identity-framework",

            // Expected audience
            ValidAudience = "learning-identity-framework",

            // Secret signing key
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });


// Configure authorization policies
builder.Services.AddAuthorization(options =>
{
    // Custom admin policy
    options.AddPolicy("admin-policy", policy =>
    {
        // Require organization claim
        policy.RequireClaim("org", "ait");

        // Require admin role
        policy.RequireRole("admin");

        // Require authenticated user
        policy.RequireAuthenticatedUser();
    });
});


// Build application
var app = builder.Build();

// Enable authentication middleware
app.UseAuthentication();

// Enable authorization middleware
app.UseAuthorization();


// ======================= REGISTER =======================

// Register a new user
app.MapPost("/register",
    async (string email,
           string password,
           UserManager<IdentityUser> userManager) =>
{
    // Create new identity user
    var user = new IdentityUser
    {
        UserName = email,
        Email = email
    };

    // Save user to database
    var result = await userManager.CreateAsync(user, password);

    // Return validation errors if failed
    if (!result.Succeeded)
        return Results.BadRequest(result.Errors);

    return Results.Ok("User created successfully");
});


// ======================= LOGIN FROM DATABASE =======================

// Login using ASP.NET Identity database
app.MapGet("/login-from-database",
    async (string email,
           string password,
           UserManager<IdentityUser> userManager) =>
{
    // Check for empty email/password
    if (string.IsNullOrWhiteSpace(email) ||
        string.IsNullOrWhiteSpace(password))
    {
        return Results.Unauthorized();
    }

    // Find user by email
    var user = await userManager.FindByEmailAsync(email);

    // User not found
    if (user is null)
        return Results.Unauthorized();

    // Verify password
    var isValidPassword =
        await userManager.CheckPasswordAsync(user, password);

    // Invalid password
    if (!isValidPassword)
        return Results.Unauthorized();


    // Determine organization from email domain
    var organization = email switch
    {
        var e when e.EndsWith("@ait.com") => "ait",
        var e when e.EndsWith("@optimizely.com") => "optimizely",
        var e when e.EndsWith("@fieldnation.com") => "fieldnation",
        _ => "others"
    };


    // Determine user role
    var role = email switch
    {
        var e when e.EndsWith("alamin@ait.com") => "admin",
        _ => "user"
    };


    // Create token descriptor
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(
        [
            // Email claim
            new Claim(JwtRegisteredClaimNames.Email, email),

            // Organization claim
            new Claim("org", organization),

            // Role claim
            new Claim(ClaimTypes.Role, role)
        ]),

        // Token expiration time
        Expires = DateTime.UtcNow.AddMinutes(30),

        // Token issuer
        Issuer = "learning-identity-framework",

        // Token audience
        Audience = "learning-identity-framework",

        // Signing credentials
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(key),
            SecurityAlgorithms.HmacSha256)
    };


    // Create JWT token
    var tokenHandler = new JwtSecurityTokenHandler();

    var token = tokenHandler.CreateToken(tokenDescriptor);

    var jwtToken = tokenHandler.WriteToken(token);


    // Return generated token
    return Results.Ok(new
    {
        token = jwtToken
    });
});


// ======================= HARDCODED LOGIN =======================

// Login without database validation
// Only for testing/demo purposes
app.MapGet("/login-hardcoded", (string email, string password) =>
{
    // Check for empty email/password
    if (string.IsNullOrWhiteSpace(email) ||
        string.IsNullOrWhiteSpace(password))
    {
        return Results.Unauthorized();
    }


    // Determine organization
    var organization = email switch
    {
        var e when e.EndsWith("@ait.com") => "ait",
        var e when e.EndsWith("@optimizely.com") => "optimizely",
        var e when e.EndsWith("@fieldnation.com") => "fieldnation",
        _ => "others"
    };


    // Determine role
    var role = email switch
    {
        var e when e.EndsWith("alamin@ait.com") => "admin",
        _ => "user"
    };


    // Create token descriptor
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("org", organization),
            new Claim(ClaimTypes.Role, role)
        ]),

        Expires = DateTime.UtcNow.AddMinutes(30),

        Issuer = "learning-identity-framework",

        Audience = "learning-identity-framework",

        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(key),
            SecurityAlgorithms.HmacSha256)
    };


    // Generate JWT token
    var tokenHandler = new JwtSecurityTokenHandler();

    var token = tokenHandler.CreateToken(tokenDescriptor);

    var jwtToken = tokenHandler.WriteToken(token);


    return Results.Ok(new
    {
        token = jwtToken
    });
});


// ======================= PROTECTED ROUTES =======================

// Accessible only by users with org = ait
app.MapGet("/ait-resources", () =>
{
    return Results.Ok("Accessed to AIT resources");
})
.RequireAuthorization(policy =>
{
    policy.RequireClaim("org", "ait");
    policy.RequireAuthenticatedUser();
});


// Accessible only by AIT admins
app.MapGet("/ait-resources-admin", () =>
{
    return Results.Ok("Access granted to AIT admin resources");
})
.RequireAuthorization("admin-policy");


// Another admin-protected endpoint
app.MapGet("/ait-partial-ceo-resources", () =>
{
    return Results.Ok("Access granted to AIT partial CEO resources");
})
.RequireAuthorization("admin-policy");


// Accessible only by Optimizely users
app.MapGet("/optimizely-resources", () =>
{
    return Results.Ok("Accessed to Optimizely resources");
})
.RequireAuthorization(policy =>
{
    policy.RequireClaim("org", "optimizely");
    policy.RequireAuthenticatedUser();
});


// Accessible only by FieldNation users
app.MapGet("/fieldnation-resources", () =>
{
    return Results.Ok("Accessed to FieldNation resources");
})
.RequireAuthorization(policy =>
{
    policy.RequireClaim("org", "fieldnation");
    policy.RequireAuthenticatedUser();
});


// Start application
app.Run();
