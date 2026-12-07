using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using PeKeyMngr.Authorization;
using PeKeyMngr.Components;
using PeKeyMngr.Components.Account;
using PeKeyMngr.Data;
using PeKeyMngr.Services;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("hu-HU");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("hu-HU");

WebApplicationBuilder? builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ??
                      throw new InvalidOperationException("Connection string 'DefaultConnection' not found."));
}, ServiceLifetime.Scoped);
builder.Services.AddQuickGridEntityFrameworkAdapter();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
    .AddIdentityCookies();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<HungarianIdentityErrorDescriber>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanAccessAdminPages", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new CanAccessAdminPages());
    });
    options.AddPolicy("CanAccessTeacherPages", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new CanAccessTeacherPages());
    });
    options.AddPolicy("CanAccessJanitorPages", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new CanAccessJanitorPages());
    });
    options.AddPolicy("CanAccessOperationsDirectorPages", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new CanAccessOperationsDirectorPages());
    });
});
builder.Services.AddScoped<IAuthorizationHandler, CanAccessAdminPagesHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CanAccessTeacherPagesHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CanAccessJanitorPagesHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CanAccessOperationsDirectorPagesHandler>();

builder.Services.AddControllers();

// HTTP-kérés adatainak wlérése.
builder.Services.AddHttpContextAccessor();

// Auditnaplózáshoz szükséges szolgáltatások.
builder.Services.AddScoped<AuditActorProvider>();
builder.Services.AddScoped<AuditLogWriter>();

// Portás kulcskezelési szolgáltatása.
//builder.Services.AddScoped<JanitorTestClock>(); // Engedélyezd ha tesztelni akarod a portás dashboardon a holnapi foglalások listázása funkciót
builder.Services.AddScoped<KeyManagementService>();

// Admin user/role management.
builder.Services.AddScoped<AdminUserRoleService>();
builder.Services.AddSingleton<ReportArchive>();
builder.Services.AddHostedService<NoShowMonitorService>();
builder.Services.AddHostedService<FileExportService>();

WebApplication? app = builder.Build();
// Apply database migrations
using (IServiceScope? scope = app.Services.CreateScope())
{
    ApplicationDbContext? db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await DatabaseMigration.MigrateAsync(db, TimeSpan.FromMinutes(2));
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    await Seeder.SeedAsync(app.Services);
}
else
{
    await Seeder.SeedUsersAsync(app.Services);
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseMigrationsEndPoint();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapControllers();
app.MapGet("/report-files/{name}", (string name, ReportArchive archive, HttpContext context) =>
{
    Stream? report = archive.Open(name);
    if (report is null)
    {
        return Results.NotFound();
    }
    context.Response.Headers.CacheControl = "private, no-store";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return Results.File(report, "application/pdf", enableRangeProcessing: true);
}).RequireAuthorization("CanAccessOperationsDirectorPages");
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
