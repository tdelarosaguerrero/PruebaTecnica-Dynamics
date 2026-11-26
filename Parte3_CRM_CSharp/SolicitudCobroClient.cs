using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Identity.Client;

namespace XYZ.Expedientes.Integration
{
    public class SolicitudCobroClient : IDisposable
    {
        readonly HttpClient _http;
        readonly string _url;
        readonly IConfidentialClientApplication _auth;
        string _token;
        DateTime _tokenExp;

        const int MaxRetries = 3;
        const int PageSize = 50;

        public SolicitudCobroClient(string crmUrl, string clientId,
            string secret, string tenant)
        {
            _url = crmUrl.TrimEnd('/');
            _http = new HttpClient();
            _http.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
            _http.DefaultRequestHeaders.Add("OData-Version", "4.0");
            _http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            _auth = ConfidentialClientApplicationBuilder
                .Create(clientId)
                .WithClientSecret(secret)
                .WithAuthority($"https://login.microsoftonline.com/{tenant}")
                .Build();
        }

        public async Task ProcesarPendientesAsync()
        {
            await Autenticar();

            string nextLink = null;
            int total = 0;

            do
            {
                var resp = await ObtenerPendientes(nextLink);

                foreach (var sol in resp.Value)
                {
                    await Procesar(sol);
                    total++;
                }

                nextLink = resp.NextLink;
            }
            while (!string.IsNullOrEmpty(nextLink));

            Console.WriteLine($"Procesadas: {total}");
        }

        async Task<ODataResp> ObtenerPendientes(string next)
        {
            string url = next ?? $"{_url}/api/data/v9.2/new_solicitudcobros?" +
                "$select=new_solicitudcobroid,new_monto&$filter=new_estadocobro eq 1" +
                $"&$top={PageSize}";

            var r = await ConReintentos(() => _http.GetAsync(url));
            r.EnsureSuccessStatusCode();

            var json = await r.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ODataResp>(json);
        }

        async Task Procesar(Solicitud sol)
        {
            try
            {
                // llamada a F&O (simulada por ahora)
                var res = await EnviarAFO(sol);

                if (res.Ok)
                {
                    await Actualizar(sol.Id, sol.ETag, 2, res.Factura, null);
                }
                else
                {
                    await Actualizar(sol.Id, sol.ETag, 3, null, res.Error);
                }
            }
            catch (Exception ex)
            {
                await Actualizar(sol.Id, sol.ETag, 3, null, ex.Message);
            }
        }

        async Task Actualizar(Guid id, string etag, int estado,
            string factura, string error)
        {
            var data = new { new_estadocobro = estado,
                new_numerofactura = factura, new_mensajeerror = error };

            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var req = new HttpRequestMessage(new HttpMethod("PATCH"),
                $"{_url}/api/data/v9.2/new_solicitudcobros({id})");
            req.Content = content;

            // ETag para concurrencia
            if (!string.IsNullOrEmpty(etag))
                req.Headers.Add("If-Match", etag);

            var r = await ConReintentos(() => _http.SendAsync(req));

            if (r.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                Console.WriteLine($"Concurrencia en {id}");
                // en prod: volver a leer y reintentar
            }
        }

        async Task<HttpResponseMessage> ConReintentos(Func<Task<HttpResponseMessage>> fn)
        {
            int intentos = 0;

            while (true)
            {
                await Autenticar();
                var r = await fn();

                // rate limit
                if ((int)r.StatusCode == 429)
                {
                    if (intentos >= MaxRetries)
                        throw new Exception("Demasiados reintentos");

                    int wait = 5;
                    if (r.Headers.TryGetValues("Retry-After", out var v))
                        int.TryParse(string.Join("", v), out wait);

                    await Task.Delay(wait * 1000);
                    intentos++;
                    continue;
                }

                // errores de servidor
                if ((int)r.StatusCode >= 500 && intentos < MaxRetries)
                {
                    await Task.Delay(2000 * (intentos + 1));
                    intentos++;
                    continue;
                }

                return r;
            }
        }

        async Task Autenticar()
        {
            if (!string.IsNullOrEmpty(_token) && DateTime.UtcNow < _tokenExp)
                return;

            var r = await _auth.AcquireTokenForClient(new[] { $"{_url}/.default" })
                .ExecuteAsync();

            _token = r.AccessToken;
            _tokenExp = r.ExpiresOn.UtcDateTime.AddMinutes(-5);

            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _token);
        }

        Task<ResultadoFO> EnviarAFO(Solicitud sol)
        {
            // TODO: implementar llamada real
            return Task.FromResult(new ResultadoFO
            {
                Ok = true,
                Factura = $"INV-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}"
            });
        }

        public void Dispose() => _http?.Dispose();
    }

    // DTOs
    public class ODataResp
    {
        public Solicitud[] Value { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("@odata.nextLink")]
        public string NextLink { get; set; }
    }

    public class Solicitud
    {
        [System.Text.Json.Serialization.JsonPropertyName("new_solicitudcobroid")]
        public Guid Id { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("@odata.etag")]
        public string ETag { get; set; }
    }

    public class ResultadoFO
    {
        public bool Ok { get; set; }
        public string Factura { get; set; }
        public string Error { get; set; }
    }
}
