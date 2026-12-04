using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using System;

namespace DataversePluginPractice
{
    /// <summary>
    /// Goal: stop anyone from deleting an Opportunity that already has a Business Central order.
    /// Delete is permanent, and the BC order would be left pointing at nothing. The user should cancel the
    /// order in Business Central first, or close/deactivate the Opportunity instead.
    ///
    /// How it will be registered (the "ticket"):
    ///   Message: Delete   Table: opportunity   Stage: PreValidation (10)   Mode: Synchronous
    ///   (No filtering attributes: they only exist for Update.)
    ///   Pre-image named "PreImage" with new_bcorderid and name
    ///
    /// Facts you'll need:
    ///   BC order column:  new_bcorderid  (text; the integration writes the BC order number back here)
    ///   Name column:      name
    ///   On Delete, "Target" is an EntityReference (table + ID only, no column values).
    ///   To block the operation: throw InvalidPluginExecutionException with a message the USER will read.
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
            
            // TODO 1: Get "Target" as an EntityReference. Stop (trace + return) if it isn't one.
            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is EntityReference))
            {
                localPluginContext.Trace($"No target EntityReference found in the input parameters. Message Name: {context.MessageName}");
                return;
            }

            var target = (EntityReference)context.InputParameters["Target"];

            // TODO 2: Stop unless the reference points at the opportunity table.
            if (target.LogicalName != "opportunity")
            {
                localPluginContext.Trace("Target EntityReference is not an opportunity.");
                return;
            }

            // TODO 3: Get the pre-image. DECISION: if it's missing, do you allow the delete or block it? Explain why.
            // Answer: Block the delete if the pre-image is missing, because we cannot determine if the Opportunity has an associated Business Central order. This is a safety measure to prevent accidental deletion of Opportunities that may have linked orders. If the pre-image is not available, we cannot verify the state of the Opportunity before deletion, so we throw an exception to prevent potential data integrity issues.
            string bcOrderId = null;
            string name = null;
            if (context.PreEntityImages.TryGetValue("PreImage", out Entity preImage))
            {
                // Retrieve attribute values safely
                bcOrderId = preImage.GetAttributeValue<string>("new_bcorderid");
                name = preImage.GetAttributeValue<string>("name");
            }
            else
            {
                localPluginContext.Trace("PreImage 'PreImage' not registered on the Delete step for BlockDeleteWithBcOrder");
                throw new InvalidPluginExecutionException("This opportunity can't be deleted right now because a system check isn't set up correctly. Contact your Dynamics administrator.");
            }

            // TODO 4: Read new_bcorderid from the pre-image. If it's blank, there's no BC order: trace and allow the delete.
            if (string.IsNullOrWhiteSpace(bcOrderId))
            {
                localPluginContext.Trace("No BC order found in pre-image. Allowing deletion.");
                return;
            }

            // TODO 5: Block the delete by throwing InvalidPluginExecutionException. Write the message for the user:
            //         what's wrong, and what to do instead. Include the BC order number and the opportunity name.
            throw new InvalidPluginExecutionException($"Cannot delete Opportunity '{name ?? "Unknown"}' because it has an associated Business Central order '{bcOrderId}'. Please cancel the order in Business Central first, or close/deactivate the Opportunity instead.");
        }
    }
}
