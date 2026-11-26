using System;
using System.Threading.Tasks;

namespace XYZ.Expedientes.Integration
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Configurar estas variables con los datos de tu ambiente
            string crmUrl = args.Length > 0 ? args[0] : "https://tuorg.crm.dynamics.com";
            string clientId = args.Length > 1 ? args[1] : "tu-client-id";
            string clientSecret = args.Length > 2 ? args[2] : "tu-client-secret";
            string tenantId = args.Length > 3 ? args[3] : "tu-tenant-id";

            Console.WriteLine("=== Cliente de Solicitudes de Cobro ===");
            Console.WriteLine($"CRM URL: {crmUrl}");

            using var client = new SolicitudCobroClient(crmUrl, clientId, clientSecret, tenantId);

            try
            {
                await client.ProcesarPendientesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }
}
