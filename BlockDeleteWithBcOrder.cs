using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using System;

namespace DataversePluginPractice
{
    /// <summary>
    /// Blocks deleting an Opportunity that already has a Business Central order.
    /// Delete is permanent, and the BC order would be left pointing at nothing. The user should cancel the
    /// order in Business Central first, or close/deactivate the Opportunity instead.
    ///
    /// Registration:
    ///   Message: Delete   Table: opportunity   Stage: PreValidation (10)   Mode: Synchronous
    ///   (No filtering attributes: they only exist for Update.)
    ///   Pre-image named "PreImage" with new_bcorderid and name
    ///
    /// Columns: new_bcorderid (text; the BC integration writes the order number back here), name.
    /// On Delete, "Target" is an EntityReference (table + ID only), so column values come from the pre-image.
    /// </summary>
    public class BlockDeleteWithBcOrder : PluginBase
    {
        public BlockDeleteWithBcOrder(string unsecureConfiguration, string secureConfiguration)
            : base(typeof(BlockDeleteWithBcOrder))
        {
        }

        protected override void ExecuteDataversePlugin(ILocalPluginContext localPluginContext)
        {
            if (localPluginContext == null)
            {
                throw new ArgumentNullException(nameof(localPluginContext));
            }

            var context = localPluginContext.PluginExecutionContext;
            
            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is EntityReference))
            {
                localPluginContext.Trace($"No target EntityReference found in the input parameters. Message Name: {context.MessageName}");
                return;
            }

            var target = (EntityReference)context.InputParameters["Target"];

            if (target.LogicalName != "opportunity")
            {
                localPluginContext.Trace("Target EntityReference is not an opportunity.");
                return;
            }

            // No pre-image means we can't tell whether a BC order exists, so fail closed and block the delete:
            // a wrongly blocked delete can be retried, a wrong delete is permanent.
            string bcOrderId = null;
            string name = null;
            if (context.PreEntityImages.TryGetValue("PreImage", out Entity preImage))
            {
                bcOrderId = preImage.GetAttributeValue<string>("new_bcorderid");
                name = preImage.GetAttributeValue<string>("name");
            }
            else
            {
                localPluginContext.Trace("PreImage 'PreImage' not registered on the Delete step for BlockDeleteWithBcOrder");
                throw new InvalidPluginExecutionException("This opportunity can't be deleted right now because a system check isn't set up correctly. Contact your Dynamics administrator.");
            }

            if (string.IsNullOrWhiteSpace(bcOrderId))
            {
                localPluginContext.Trace("No BC order found in pre-image. Allowing deletion.");
                return;
            }

            // The exception message is shown to the user: say what's wrong and what to do instead.
            throw new InvalidPluginExecutionException($"Cannot delete Opportunity '{name ?? "Unknown"}' because it has an associated Business Central order '{bcOrderId}'. Please cancel the order in Business Central first, or close/deactivate the Opportunity instead.");
        }
    }
}
