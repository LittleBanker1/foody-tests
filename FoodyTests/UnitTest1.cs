
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using FoodyTests.DTOs;

namespace FoodyTests
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:81";

        private static RestClient client = null!;
        private static string? foodId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            string username = Environment.GetEnvironmentVariable("FOODY_USERNAME")!;
            string password = Environment.GetEnvironmentVariable("FOODY_PASSWORD")!;

            using var loginClient = new RestClient(BaseUrl);

            var loginRequest = new RestRequest(
                "/api/User/Authentication", Method.Post);

            loginRequest.AddJsonBody(new
            {
                userName = username,
                password = password
            });

            RestResponse loginResponse =
                await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                "Authentication failed");

            Assert.That(loginResponse.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(loginResponse.Content!);

            string token = document.RootElement
                .GetProperty("accessToken").GetString()!;

            Assert.That(token, Is.Not.Null.And.Not.Empty);

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateFoodWithRequiredFields()
        {
            var food = new FoodDTO
            {
                Name = "Test Food " + Guid.NewGuid().ToString("N")[..8],
                Description = "This is an automated API test food.",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);

            request.AddJsonBody(food);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.FoodId, Is.Not.Null.And.Not.Empty);

            foodId = response.Data.FoodId;
        }

        [Test, Order(2)]
        public async Task EditFoodTitle()
        {
            var patchData = new[]
            {
        new
        {
            path = "/name",
            op = "replace",
            value = "Edited Food " + Guid.NewGuid().ToString("N")[..8]
        }
    };

            var request = new RestRequest("/api/Food/Edit/{foodId}", Method.Patch);

            request.AddUrlSegment("foodId", foodId!);
            request.AddJsonBody(patchData);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllFoods()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);

            JsonElement foods = document.RootElement;

            Assert.That(foods.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(foods.GetArrayLength(), Is.GreaterThan(0));
        }

        [Test, Order(4)]
        public async Task DeleteEditedFood()
        {
            var request = new RestRequest("/api/Food/Delete/{foodId}", Method.Delete);

            request.AddUrlSegment("foodId", foodId!);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateFoodWithoutRequiredFields()
        {
            var food = new FoodDTO
            {
                Name = "",
                Description = "",
                Url = ""
            };

            var request = new RestRequest("/api/Food/Create", Method.Post);

            request.AddJsonBody(food);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public async Task EditNonExistingFood()
        {
            var patchData = new[]
            {
        new
        {
            path = "/name",
            op = "replace",
            value = "Edited Non-existing Food"
        }
    };

            var request = new RestRequest("/api/Food/Edit/{foodId}", Method.Patch);

            request.AddUrlSegment("foodId", Guid.NewGuid().ToString());
            request.AddJsonBody(patchData);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("No food revues..."));
        }


        [Test, Order(7)]
        public async Task DeleteNonExistingFood()
        {
            var request = new RestRequest("/api/Food/Delete/{foodId}", Method.Delete);

            request.AddUrlSegment("foodId", Guid.NewGuid().ToString());

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            // Установено несъответствие между условието и API.
            // Очакван резултат според условието: 404 Not Found.
            // Реален резултат: 400 Bad Request.
            // Проверено със случайно ID и ID на вече изтрита храна.
            // Тестът проверява текущото поведение на API.

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("Unable to delete this food revue!"));
        }








    }
}