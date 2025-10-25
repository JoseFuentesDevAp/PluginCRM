using Microsoft.Xrm.Sdk;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PluginCRM
{
    public class PostCreateAccount : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            IPluginExecutionContext context = (IPluginExecutionContext)
                serviceProvider.GetService(typeof(IPluginExecutionContext));

            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)
                serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            ITracingService tracingService = (ITracingService)
                serviceProvider.GetService(typeof(ITracingService));

            try
            {
                tracingService.Trace("Iniciando plugin PostCreateAccount");

                if (context.MessageName.ToLower() != "create")
                {
                    tracingService.Trace("El mensaje no es Create. Saliendo del plugin.");
                    return;
                }

                if (context.PrimaryEntityName.ToLower() != "account")
                {
                    tracingService.Trace("La entidad no es Account. Saliendo del plugin.");
                    return;
                }

                if (context.InputParameters.Contains("Target") &&
                    context.InputParameters["Target"] is Entity)
                {
                    Entity account = (Entity)context.InputParameters["Target"];
                    Guid accountId = account.Id;

                    tracingService.Trace($"Cuenta creada con ID: {accountId}");

                    string accountName = account.Contains("name")
                        ? account["name"].ToString()
                        : "Nueva cuenta";

                    tracingService.Trace($"Nombre de la cuenta: {accountName}");

                    Entity task = new Entity("task");
                    task["subject"] = $"Seguimiento: {accountName}";
                    task["description"] = $"Tarea de seguimiento automática generada para la cuenta: {accountName}";
                    task["regardingobjectid"] = new EntityReference("account", accountId);
                    task["scheduledend"] = DateTime.Now.AddDays(7);
                    task["prioritycode"] = new OptionSetValue(2);
                    task["statecode"] = new OptionSetValue(0);
                    task["statuscode"] = new OptionSetValue(2);
                    task["ownerid"] = new EntityReference("systemuser", context.InitiatingUserId);

                    Guid taskId = service.Create(task);

                    tracingService.Trace($"Tarea creada exitosamente con ID: {taskId}");
                }
                else
                {
                    tracingService.Trace("No se encontró la entidad Target en InputParameters");
                }
            }
            catch (Exception ex)
            {
                tracingService.Trace($"Error en PostCreateAccount: {ex.Message}");
                throw new InvalidPluginExecutionException(
                    $"Error al crear la tarea de seguimiento: {ex.Message}", ex);
            }
        }
    }
}
