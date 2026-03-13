using System.Net;
using System.Text;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient();
var app = builder.Build();
app.UseStaticFiles();
app.MapFallbackToFile("Index.html");
app.MapGet("/proxy", async (HttpContext context, HttpClient http) =>
{
    var query = context.Request.Query;
    if (!query.ContainsKey("url"))
    {
        return Results.BadRequest("Missing url parameter.");
    }
    var baseUrl = query["url"].ToString();
    var uriBuilder = new UriBuilder(baseUrl);
    var queryParams = new List<string>();
    foreach (var kvp in query)
    {
        if (kvp.Key != "url")
            queryParams.Add($"{WebUtility.UrlEncode(kvp.Key)}={WebUtility.UrlEncode(kvp.Value)}");
    }
    if (queryParams.Count > 0)
    {
        if (string.IsNullOrEmpty(uriBuilder.Query))
            uriBuilder.Query = string.Join("&", queryParams);
        else
            uriBuilder.Query = uriBuilder.Query.TrimStart('?') + "&" + string.Join("&", queryParams);
    }
    var finalUrl = uriBuilder.ToString();
    try
    {
        var response = await http.GetAsync(finalUrl);
        var content = await response.Content.ReadAsStringAsync();
        return Results.Content(content, response.Content.Headers.ContentType?.ToString() ?? "text/plain", Encoding.UTF8);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error fetching {finalUrl}: {ex.Message}");
    }
});
app.Run();