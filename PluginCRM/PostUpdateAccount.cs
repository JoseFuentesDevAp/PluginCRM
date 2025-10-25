using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace PluginCRM
{
    public class PostUpdateAccount : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (!context.InputParameters.Contains("Target"))
                return;

            if (!(context.InputParameters["Target"] is Entity))
                return;

            Entity target = (Entity)context.InputParameters["Target"];

            if (!target.Contains("address1_shippingmethodcode"))
                return;

            if (!context.PreEntityImages.Contains("PreAccountImage"))
            {
                tracingService.Trace("PreAccountImage no encontrada");
                return;
            }

            Entity preImage = context.PreEntityImages["PreAccountImage"];

            object preValue = preImage.Contains("address1_shippingmethodcode") ? preImage["address1_shippingmethodcode"] : null;
            object newValue = target["address1_shippingmethodcode"];

            // Verificar si el valor cambió
            if (ValuesAreEqual(preValue, newValue))
                return;

            Guid accountId = target.Id;
            OptionSetValue newShippingMethod = (OptionSetValue)newValue;

            QueryExpression query = new QueryExpression("salesorder")
            {
                ColumnSet = new ColumnSet("salesorderid"),
                Criteria = new FilterExpression
                {
                    Conditions =
                    {
                        new ConditionExpression("customerid", ConditionOperator.Equal, accountId)
                    }
                }
            };

            EntityCollection salesOrders = service.RetrieveMultiple(query);

            foreach (Entity salesOrder in salesOrders.Entities)
            {
                Entity updateSalesOrder = new Entity("salesorder")
                {
                    Id = salesOrder.Id
                };
                updateSalesOrder["shippingmethodcode"] = newShippingMethod;

                service.Update(updateSalesOrder);
            }

            tracingService.Trace($"Actualizados {salesOrders.Entities.Count} pedidos de venta");
        }

        private bool ValuesAreEqual(object value1, object value2)
        {
            if (value1 == null && value2 == null)
                return true;

            if (value1 == null || value2 == null)
                return false;

            if (value1 is OptionSetValue osv1 && value2 is OptionSetValue osv2)
                return osv1.Value == osv2.Value;

            return value1.Equals(value2);
        }
    }
}
