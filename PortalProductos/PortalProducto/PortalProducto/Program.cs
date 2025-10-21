//using PortalProducto.DAL;

using PortalProducto;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configurar HttpClient
builder.Services.AddHttpClient();

// Configurar el cliente de la API generado por OpenAPI
builder.Services.AddScoped<swaggerClient>(serviceProvider =>
{
    var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient();
    
    string baseUrl = builder.Configuration.GetValue<string>("ApiSettings:BaseUrl");
    if (string.IsNullOrEmpty(baseUrl))
    {
        throw new InvalidOperationException("La URL base de la API no está configurada en appsettings.json (ApiSettings:BaseUrl).");
    }
    
    return new swaggerClient(baseUrl, httpClient);
});

// Registrar el DAL para inyección de dependencias
//builder.Services.AddScoped<ProductoDAL>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
