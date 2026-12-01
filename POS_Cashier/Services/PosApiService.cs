using System.Collections.Generic;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using POS_Cashier.Models;

namespace POS_Cashier.Services
{
    public class PosApiService
    {
        private readonly HttpClient _httpClient;

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

        public PosApiService()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://localhost:7137/")
            };
        }

        // LOGIN
        public async Task<LoginApiResponse?> LoginAsync(
            string username,
            string password)
        {
            var loginData = new { username, password };

            var response = await _httpClient.PostAsJsonAsync(
                "api/Login", loginData);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(ReadMessage(
                    content, "Unable to log in. Please try again."));

            return JsonSerializer.Deserialize<LoginApiResponse>(
                content, JsonOptions);
        }

        // CHANGE PASSWORD
        public async Task<string> ChangePasswordAsync(
            string currentPassword,
            string newPassword,
            string token)
        {
            var request = new HttpRequestMessage(
                HttpMethod.Post, "api/ChangePassword");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = JsonContent.Create(new
            {
                currentPassword,
                newPassword
            });

            var response = await _httpClient.SendAsync(request);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(ReadMessage(
                    content, "Unable to change password."));

            return ReadMessage(
                content, "Password changed successfully!");
        }

        // GET CASHIER PRODUCTS
        public async Task<List<CashierProduct>> GetCashierProductsAsync(
            string token)
        {
            var request = new HttpRequestMessage(
                HttpMethod.Get, "api/CashierProducts");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.SendAsync(request);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(ReadMessage(
                    content, "Unable to retrieve products."));

            var result =
                JsonSerializer.Deserialize<CashierProductsApiResponse>(
                    content, JsonOptions);

            return result?.Products ?? new List<CashierProduct>();
        }

        // CREATE TRANSACTION
        public async Task<TransactionApiResponse> CreateTransactionAsync(
            CreateTransactionRequest transaction,
            string token)
        {
            var request = new HttpRequestMessage(
                HttpMethod.Post, "api/Transactions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            request.Content = JsonContent.Create(transaction);

            var response = await _httpClient.SendAsync(request);

            string content =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception(ReadMessage(
                    content, "Unable to process transaction."));

            var result =
                JsonSerializer.Deserialize<TransactionApiResponse>(
                    content, JsonOptions);

            return result ?? throw new Exception(
                "The transaction response was empty or invalid.");
        }

        // READ API MESSAGE
        private static string ReadMessage(
            string content,
            string fallback)
        {
            try
            {
                using var document = JsonDocument.Parse(content);

                if (document.RootElement.TryGetProperty(
                    "message", out var message))
                {
                    return message.GetString() ?? fallback;
                }
            }
            catch (JsonException)
            {
            }

            return fallback;
        }
    }
}
