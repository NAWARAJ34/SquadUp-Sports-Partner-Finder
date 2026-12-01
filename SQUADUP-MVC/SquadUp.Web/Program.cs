// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// SQUADUP - Program.cs
// Starts the website, turns on sign-in cookies and sets up the database.
// Run it from the VS Code terminal with:   dotnet run --project SquadUp.Web
// =====================================================================

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SquadUp.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// MVC: controllers + Razor views.
// Every POST form is automatically protected against cross-site request forgery.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Sign-in uses a secure, HTTP-only cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

var app = builder.Build();

// ---- Data layer set-up -------------------------------------------------
// Give the data connection class its connection string (from appsettings.json)
clsDataConnection.ConnectionString = builder.Configuration.GetConnectionString("SquadUp");

// Create the database, tables and stored procedures if they are missing (no sample data).
// This never deletes your data.
if (builder.Configuration.GetValue<bool>("Database:AutoSetup"))
{
    DatabaseSetup.Run(clsDataConnection.ConnectionString,
                      Path.Combine(app.Environment.ContentRootPath, "Database"));
}

// ---- Web pipeline ------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();      // css, images (wwwroot)
app.UseRouting();
app.UseAuthentication();   // who are you?
app.UseAuthorization();    // are you allowed?

// URL pattern: /Controller/Action/id   e.g. /Games/Details/3
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
