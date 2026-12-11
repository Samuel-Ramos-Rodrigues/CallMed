using MKSANCrud.Options;
using System.Net;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace MKSANCrud.Services.Agente;

/// <summary>
/// Cliente REST da Gemini API. Mantém a chamada de ferramentas no fluxo da IA,
/// com retry exponencial para erros transitórios e modelo alternativo opcional.
/// </summary>
public sealed class GeminiClient
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiClient> _logger;

    private const int TentativasPrimarias = 3;
    private const int TentativasAlternativas = 2;
    private const int AtrasoBaseMs = 1000;
    private const int AtrasoMaximoMs = 30000;

    public GeminiClient(
        HttpClient httpClient,
        IOptions<GeminiOptions> options,
        ILogger<GeminiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        _httpClient.Timeout = TimeSpan.FromSeconds(
            Math.Clamp(_options.TimeoutSeconds, 10, 180));
    }

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(_options.ApiKey);

    public string Model => NormalizarModelo(
        string.IsNullOrWhiteSpace(_options.Model)
            ? "gemini-3.1-flash-lite"
            : _options.Model);

    public string FallbackModel => NormalizarModelo(
        string.IsNullOrWhiteSpace(_options.FallbackModel)
            ? "gemini-3.5-flash-lite"
            : _options.FallbackModel);

    public async Task<JsonObject> GerarAsync(
        JsonObject request,
        CancellationToken cancellationToken)
    {
        if (!Configurado)
            throw new InvalidOperationException(
                "Gemini:ApiKey não configurada.");

        try
        {
            return await GerarComModeloAsync(
                Model,
                request,
                TentativasPrimarias,
                cancellationToken);
        }
        catch (HttpRequestException ex)
            when (PodeUsarAlternativo(ex) &&
                  !string.Equals(Model, FallbackModel, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Modelo principal Gemini indisponível após retentativas. ModeloPrincipal={ModeloPrincipal} HTTP={StatusCode}. Tentando modelo alternativo {ModeloAlternativo} com a mesma chamada de ferramentas.",
                Model,
                (int?)ex.StatusCode,
                FallbackModel);

            try
            {
                var resposta = await GerarComModeloAsync(
                    FallbackModel,
                    request,
                    TentativasAlternativas,
                    cancellationToken);

                _logger.LogInformation(
                    "Gemini respondeu pelo modelo alternativo. ModeloPrincipal={ModeloPrincipal} ModeloAlternativo={ModeloAlternativo}.",
                    Model,
                    FallbackModel);

                return resposta;
            }
            catch (HttpRequestException fallbackEx)
            {
                _logger.LogError(
                    fallbackEx,
                    "Modelo principal e alternativo da Gemini falharam. Principal={ModeloPrincipal} Alternativo={ModeloAlternativo} HTTPAlternativo={StatusCode}.",
                    Model,
                    FallbackModel,
                    (int?)fallbackEx.StatusCode);
                throw;
            }
        }
    }

    private async Task<JsonObject> GerarComModeloAsync(
        string modelo,
        JsonObject request,
        int maxTentativas,
        CancellationToken cancellationToken)
    {
        var url =
            $"https://generativelanguage.googleapis.com/v1beta/models/" +
            $"{Uri.EscapeDataString(modelo)}:generateContent";

        for (var tentativa = 1; tentativa <= maxTentativas; tentativa++)
        {
            var timer = Stopwatch.StartNew();
            using var message = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(request)
            };
            message.Headers.Add("x-goog-api-key", _options.ApiKey);

            try
            {
                using var response = await _httpClient.SendAsync(
                    message,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

                var raw = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    var node = JsonNode.Parse(raw) as JsonObject;
                    if (node is null)
                        throw new JsonException("Resposta do Gemini não é um objeto JSON válido.");

                    _logger.LogInformation(
                        "Gemini concluído. Modelo={Modelo} Tentativa={Tentativa}/{MaxTentativas} DuracaoMs={DuracaoMs}.",
                        modelo,
                        tentativa,
                        maxTentativas,
                        timer.ElapsedMilliseconds);
                    return node;
                }

                var status = response.StatusCode;
                var transitorio = EhErroTransitorio(status);
                _logger.LogWarning(
                    "Gemini respondeu HTTP {StatusCode}. Modelo={Modelo} Tentativa={Tentativa}/{MaxTentativas} DuracaoMs={DuracaoMs} RetryAfter={RetryAfter}. Corpo resumido: {Body}",
                    (int)status,
                    modelo,
                    tentativa,
                    maxTentativas,
                    timer.ElapsedMilliseconds,
                    response.Headers.RetryAfter?.ToString() ?? "não informado",
                    Limitar(raw));

                if (!transitorio || tentativa == maxTentativas)
                {
                    throw new HttpRequestException(
                        $"Gemini retornou HTTP {(int)status} no modelo {modelo}.",
                        null,
                        status);
                }

                await AguardarRetentativaAsync(
                    tentativa,
                    response.Headers.RetryAfter,
                    cancellationToken);
            }
            catch (HttpRequestException ex)
                when (tentativa < maxTentativas && ex.StatusCode is null)
            {
                _logger.LogWarning(
                    ex,
                    "Falha transitória de rede com Gemini. Modelo={Modelo} Tentativa={Tentativa}/{MaxTentativas}.",
                    modelo,
                    tentativa,
                    maxTentativas);

                await AguardarRetentativaAsync(tentativa, null, cancellationToken);
            }
            catch (OperationCanceledException ex)
                when (!cancellationToken.IsCancellationRequested && tentativa < maxTentativas)
            {
                _logger.LogWarning(
                    ex,
                    "Timeout transitório na Gemini. Modelo={Modelo} Tentativa={Tentativa}/{MaxTentativas}.",
                    modelo,
                    tentativa,
                    maxTentativas);

                await AguardarRetentativaAsync(tentativa, null, cancellationToken);
            }
        }

        throw new HttpRequestException(
            $"Não foi possível obter resposta do Gemini no modelo {modelo} após novas tentativas.");
    }

    private static bool EhErroTransitorio(HttpStatusCode status)
    {
        var code = (int)status;
        return status == HttpStatusCode.TooManyRequests ||
               status == HttpStatusCode.RequestTimeout ||
               code >= 500;
    }

    private static bool PodeUsarAlternativo(HttpRequestException ex)
    {
        if (ex.StatusCode is null)
            return true;

        return EhErroTransitorio(ex.StatusCode.Value);
    }

    private static async Task AguardarRetentativaAsync(
        int tentativa,
        RetryConditionHeaderValue? retryAfter,
        CancellationToken cancellationToken)
    {
        var exponencial = AtrasoBaseMs * Math.Pow(2, tentativa - 1);
        var jitter = Random.Shared.Next(100, 650);
        var atrasoMs = (int)Math.Min(AtrasoMaximoMs, exponencial + jitter);

        if (retryAfter?.Delta is TimeSpan delta)
            atrasoMs = (int)Math.Clamp(delta.TotalMilliseconds, 500, AtrasoMaximoMs);
        else if (retryAfter?.Date is DateTimeOffset data)
        {
            var restante = (int)(data - DateTimeOffset.UtcNow).TotalMilliseconds;
            atrasoMs = Math.Clamp(restante, 500, AtrasoMaximoMs);
        }

        await Task.Delay(atrasoMs, cancellationToken);
    }

    private static string NormalizarModelo(string modelo)
    {
        var valor = modelo.Trim();
        return valor.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
            ? valor["models/".Length..]
            : valor;
    }

    private static string Limitar(string valor) =>
        valor.Length <= 1200 ? valor : valor[..1200] + "...";
}
