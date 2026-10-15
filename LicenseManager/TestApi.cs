using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var client = new HttpClient();
        var loginPayload = new { email = "admin@admin.com", password = "Password123!" };
        var content = new StringContent(JsonSerializer.Serialize(loginPayload), Encoding.UTF8, "application/json");
        
        var loginResponse = await client.PostAsync("http://localhost:5166/api/auth/login", content);
        if (!loginResponse.IsSuccessStatusCode)
        {
            Console.WriteLine($"Login failed: {loginResponse.StatusCode} {await loginResponse.Content.ReadAsStringAsync()}");
            return;
        }

        var loginResult = JsonSerializer.Deserialize<JsonElement>(await loginResponse.Content.ReadAsStringAsync());
        var token = loginResult.GetProperty("token").GetString();
        
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");

        var pagedResponse = await client.GetAsync("http://localhost:5166/api/users/paged?includeDeleted=true");
        Console.WriteLine($"Paged response status: {pagedResponse.StatusCode}");
        Console.WriteLine($"Paged response content: {await pagedResponse.Content.ReadAsStringAsync()}");
    }
}
