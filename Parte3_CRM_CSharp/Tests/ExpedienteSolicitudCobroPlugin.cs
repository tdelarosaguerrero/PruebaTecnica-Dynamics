using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace XYZ.Expedientes.Plugins
{
    // Update de new_expediente, PostOperation, Sincrono
    // PostOperation porque el expediente ya debe existir para la relacion
    // Sincrono para que si falla se revierta todo
    public class ExpedienteSolicitudCobroPlugin : IPlugin
    {
        const int EstadoResolucionFirme = 3;

        public void Execute(IServiceProvider serviceProvider)
        {
            var context = (IPluginExecutionContext)serviceProvider.GetService(
                typeof(IPluginExecutionContext));
            var trace = (ITracingService)serviceProvider.GetService(
                typeof(ITracingService));
            var factory = (IOrganizationServiceFactory)serviceProvider.GetService(
                typeof(IOrganizationServiceFactory));
            var svc = factory.CreateOrganizationService(context.UserId);

            try
            {
                // evitar loops
                if (context.Depth > 2)
                    return;

                var target = (Entity)context.InputParameters["Target"];

                if (!target.Contains("new_estado"))
                    return;

                int estado = target.GetAttributeValue<OptionSetValue>("new_estado").Value;
                if (estado != EstadoResolucionFirme)
                    return;

                // ver si ya estaba en ese estado
                if (context.PreEntityImages.Contains("PreImage"))
                {
                    var pre = context.PreEntityImages["PreImage"];
                    int? anterior = pre.GetAttributeValue<OptionSetValue>("new_estado")?.Value;
                    if (anterior == EstadoResolucionFirme)
                        return;
                }

                // obtener monto
                var exp = svc.Retrieve("new_expediente", target.Id,
                    new ColumnSet("new_montomulta"));
                decimal monto = exp.GetAttributeValue<Money>("new_montomulta")?.Value ?? 0;

                if (monto <= 0)
                    return;

                // idempotencia: no duplicar
                if (YaExisteSolicitud(svc, target.Id))
                    return;

                // crear solicitud
                var sol = new Entity("new_solicitudcobro")
                {
                    ["new_expedienteid"] = new EntityReference("new_expediente", target.Id),
                    ["new_monto"] = new Money(monto),
                    ["new_estadocobro"] = new OptionSetValue(1) // Pendiente
                };
                svc.Create(sol);
                trace.Trace("Solicitud creada");
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                trace.Trace("Error: {0}", ex.Message);
                throw new InvalidPluginExecutionException(
                    "No se pudo crear la solicitud.", ex);
            }
        }

        bool YaExisteSolicitud(IOrganizationService svc, Guid expId)
        {
            var qry = new QueryExpression("new_solicitudcobro")
            {
                ColumnSet = new ColumnSet("new_solicitudcobroid"),
                TopCount = 1,
                Criteria = new FilterExpression
                {
                    Conditions =
                    {
                        new ConditionExpression("new_expedienteid",
                            ConditionOperator.Equal, expId)
                    }
                }
            };
            return svc.RetrieveMultiple(qry).Entities.Count > 0;
        }
    }
}
