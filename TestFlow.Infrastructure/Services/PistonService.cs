using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.Services
{
    public class PistonService: ICodeExecutionService
    {
        private readonly HttpClient _httpClient;
        // Piston API'sinin lokal adresi
        private const string PistonUrl = "http://localhost:2000/api/v2/execute";
        public PistonService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task<string> ExecutePythonAsync(string studentCode, string testCode)
        {
            var requestBody = new
            {
                language = "python",
                version = "3.10.0", // image_10faa5.png dosyasında gördüğümüz versiyon
                files = new[] {
                new { name = "tests.py", content = testCode },
                new { name = "solution.py", content = studentCode }
            },
                main_file = "tests.py" // Piston'a hangi dosyayı çalıştıracağını söylüyoruz
            };

            var response = await _httpClient.PostAsJsonAsync(PistonUrl, requestBody);

            string errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine(errorContent);

            if (!response.IsSuccessStatusCode)
                throw new Exception("Piston motoruna bağlanılamadı.");

            return await response.Content.ReadAsStringAsync();
        }
    }
    }

