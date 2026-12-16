using ModelContextProtocol.AspNetCore;
using VeterinerKlinik.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAuthentication()
    .AddBearerToken("McpBearer", options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(30);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes("McpBearer");
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin", "Üye");
    });
});

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<RandevuService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode = HttpServerSessionMode.Stateless;
    })
    .AddAuthorizationFilters()
    .WithToolsFromAssembly();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(
        scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapPost("/mcp-login", async (
        McpLoginRequest request,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager) =>
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.BadRequest();
        }

        var user = await userManager
            .FindByEmailAsync(request.Email);

        if (user == null)
        {
            return Results.Unauthorized();
        }

        var result = await signInManager
            .CheckPasswordSignInAsync(
                user, request.Password, true);

        if (!result.Succeeded)
        {
            return Results.Unauthorized();
        }

        var principal = await signInManager
            .CreateUserPrincipalAsync(user);

        if (!principal.IsInRole("Admin") &&
            !principal.IsInRole("Üye"))
        {
            return Results.StatusCode(403);
        }

        return Results.SignIn(
            principal,
            authenticationScheme: "McpBearer");
    });
}

app.MapMcp("/mcp")
    .RequireAuthorization("McpPolicy");

app.Run();

record McpLoginRequest(string Email, string Password);