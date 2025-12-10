using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WebApplication1;


var builder = WebApplication.CreateBuilder();

var connection = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationContext>(options => options.UseSqlServer(connection));

builder.Services.AddAuthorization();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = AuthOptions.ISSUER,
            ValidateAudience = true,
            ValidAudience = AuthOptions.AUDIENCE,
            ValidateLifetime = true,
            IssuerSigningKey = AuthOptions.GetSymmetricSecurityKey(),
            ValidateIssuerSigningKey = true,
        };
    });

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/login", async (User loginData, ApplicationContext db) =>
{
    User? user = await db.Users.FirstOrDefaultAsync(p => p.Login == loginData.Login && p.Password == loginData.Password);
    if (user is null) return Results.Unauthorized();

    var claims = new List<Claim> { new Claim(ClaimTypes.Name, user.Name) };
    var jwt = new JwtSecurityToken(
        issuer: AuthOptions.ISSUER,
        audience: AuthOptions.AUDIENCE,
        claims: claims,
        expires: DateTime.UtcNow.Add(TimeSpan.FromMinutes(2)),
        signingCredentials: new SigningCredentials(AuthOptions.GetSymmetricSecurityKey(), SecurityAlgorithms.HmacSha256));
    var encodedJwt = new JwtSecurityTokenHandler().WriteToken(jwt);

    var response = new
    {
        access_token = encodedJwt,
        username = user.Name
    };

    return Results.Json(response);
});

app.MapGet("/api/departments", async (ApplicationContext db) =>
{
    return await db.Departments.ToListAsync();
});

app.MapGet("/api/requests", async (ApplicationContext db) =>
{
    var result = await db.Requests.Select(r => new
    {
        r.Id,
        r.Description,
        Department = db.Departments.Where(d => d.Id == r.IdDepartment).Select(d => d.DepartmentName).FirstOrDefault()
    }).ToListAsync();

    return result;
});

app.MapGet("/api/requests/{id:int}", async (int id, ApplicationContext db) =>
{
    // получаем пользовател€ по id
    Request? request = await db.Requests.FirstOrDefaultAsync(u => u.Id == id);
    // если не найден, отправл€ем статусный код и сообщение об ошибке
    if (request == null) return Results.NotFound(new { message = "«апрос не найден" });

    // если пользователь найден, отправл€ем его
    return Results.Json(request);
});

app.MapDelete("/api/requests/{id:int}", async (int id, ApplicationContext db) =>
{
    // получаем пользовател€ по id
    Request? request = await db.Requests.FirstOrDefaultAsync(u => u.Id == id);

    // если не найден, отправл€ем статусный код и сообщение об ошибке
    if (request == null) return Results.NotFound(new { message = "«апрос не найден" });

    // если пользователь найден, удал€ем его
    db.Requests.Remove(request);
    await db.SaveChangesAsync();
    return Results.Json(request);
});

app.MapPost("/api/requests", async (Request request, ApplicationContext db) => 
{
    // добавл€ем пользовател€ в список
    await db.Requests.AddAsync(request);
    await db.SaveChangesAsync();
    return request;
});

app.MapPut("/api/requests", async (Request requestData, ApplicationContext db) => 
{
    // получаем пользовател€ по id
    var request = await db.Requests.FirstOrDefaultAsync(u => u.Id == requestData.Id);

    // если не найден, отправл€ем статусный код и сообщение об ошибке
    if (request == null) return Results.NotFound(new { message = "«апрос не найден" });

    // если пользователь найден, измен€ем его данные и отправл€ем обратно клиенту
    request.Description = requestData.Description;
    request.IdDepartment = requestData.IdDepartment;
    await db.SaveChangesAsync();
    return Results.Json(request);
});

app.Run();

public class AuthOptions
{
    public const string ISSUER = "MyAuthServer";
    public const string AUDIENCE = "MyAuthClient";
    const string KEY = "mysupersecret_secretsecretsecretkey!123";
    public static SymmetricSecurityKey GetSymmetricSecurityKey() =>
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(KEY));
}
