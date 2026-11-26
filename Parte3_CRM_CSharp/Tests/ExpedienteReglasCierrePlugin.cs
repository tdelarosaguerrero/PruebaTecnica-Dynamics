using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace XYZ.Expedientes.Plugins
{
    // Registrar en Create y Update de new_expediente, PreOperation, Sincrono
    public class ExpedienteReglasCierrePlugin : IPlugin
    {
        const int EstadoResolucionFirme = 3;
        const int EstadoCerrado = 4;

        public void Execute(IServiceProvider serviceProvider)
        {
            var context = (IPluginExecutionContext)serviceProvider.GetService(
                typeof(IPluginExecutionContext));
            var tracingService = (ITracingService)serviceProvider.GetService(
                typeof(ITracingService));
            var factory = (IOrganizationServiceFactory)serviceProvider.GetService(
                typeof(IOrganizationServiceFactory));
            var service = factory.CreateOrganizationService(context.UserId);

            try
            {
                if (!(context.InputParameters["Target"] is Entity target))
                    return;

                Entity preImage = null;
                int? estadoAnterior = null;

                if (context.MessageName == "Update" &&
                    context.PreEntityImages.Contains("PreImage"))
                {
                    preImage = context.PreEntityImages["PreImage"];
                    estadoAnterior = preImage.GetAttributeValue<OptionSetValue>(
                        "new_estado")?.Value;
                }

                int? nuevoEstado = target.GetAttributeValue<OptionSetValue>(
                    "new_estado")?.Value;

                // si no cambia estado, solo checar la multa
                if (nuevoEstado == null && context.MessageName == "Update")
                {
                    ValidarMulta(target, preImage, tracingService);
                    return;
                }

                // no cerrar si hay tareas abiertas
                if (nuevoEstado == EstadoCerrado && target.Id != Guid.Empty)
                {
                    if (TieneTareasAbiertas(service, target.Id))
                    {
                        throw new InvalidPluginExecutionException(
                            "No se puede cerrar, hay tareas pendientes.");
                    }
                    target["new_fechacierre"] = DateTime.UtcNow;
                }

                // no tocar multa si ya esta en resolucion firme
                if (context.MessageName == "Update" &&
                    estadoAnterior == EstadoResolucionFirme)
                {
                    ValidarMulta(target, preImage, tracingService);
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracingService.Trace("Error: {0}", ex.Message);
                throw new InvalidPluginExecutionException(
                    "Error procesando expediente.", ex);
            }
        }

        bool TieneTareasAbiertas(IOrganizationService svc, Guid expedienteId)
        {
            var qry = new QueryExpression("task")
            {
                ColumnSet = new ColumnSet("activityid"),
                TopCount = 1,
                Criteria = new FilterExpression
                {
                    Conditions =
                    {
                        new ConditionExpression("regardingobjectid",
                            ConditionOperator.Equal, expedienteId),
                        new ConditionExpression("statecode",
                            ConditionOperator.Equal, 0)
                    }
                }
            };
            return svc.RetrieveMultiple(qry).Entities.Count > 0;
        }

        void ValidarMulta(Entity target, Entity pre, ITracingService trace)
        {
            if (!target.Contains("new_montomulta") || pre == null)
                return;

            var antes = pre.GetAttributeValue<Money>("new_montomulta")?.Value ?? 0;
            var ahora = target.GetAttributeValue<Money>("new_montomulta")?.Value ?? 0;

            if (antes != ahora)
            {
                trace.Trace("Bloqueando cambio de multa");
                throw new InvalidPluginExecutionException(
                    "No se puede cambiar la multa en Resolucion Firme.");
            }
        }
    }
}
