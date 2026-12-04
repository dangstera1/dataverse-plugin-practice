using Microsoft.Xrm.Sdk;
using System;

namespace DataversePluginPractice
{
    /// <summary>
    /// Goal: when a Field Request's status changes to Approved, create a follow-up Task linked to it.
    ///
    /// How it will be registered (the "ticket" you're building against):
    ///   Message: Update   Table: new_fieldrequest   Stage: PostOperation   Mode: Synchronous
    ///   Filtering attributes: new_status
    ///   Pre-image named "PreImage" with new_status and new_name
    ///
    /// Facts you'll need:
    ///   Status column:  new_status  (a choice column; Approved = 100000001)
    ///   Name column:    new_name
    ///   Task table:     task  (columns: subject, description, regardingobjectid)
    /// </summary>
    public class CreateTaskOnApproval : PluginBase
    {
        public CreateTaskOnApproval(string unsecureConfiguration, string secureConfiguration)
            : base(typeof(CreateTaskOnApproval))
        {
        }
        private const int StatusApproved = 100000001;

        protected override void ExecuteDataversePlugin(ILocalPluginContext localPluginContext)
        {
            if (localPluginContext == null)
            {
                throw new ArgumentNullException(nameof(localPluginContext));
            }

            var context = localPluginContext.PluginExecutionContext;

            // TODO 1: Get the record that changed ("Target") from the context. Stop if it isn't there.
            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity))
            {
                localPluginContext.Trace($"No target entity found in the input parameters. Message Name: {context.MessageName}");
                return;
            }

            var target = (Entity)context.InputParameters["Target"];

            // TODO 2: Stop unless it's a new_fieldrequest and the update includes new_status.
            if (target.LogicalName != "new_fieldrequest" || !target.Contains("new_status"))
            {
                localPluginContext.Trace("Target entity is not a new_fieldrequest or does not contain new_status.");
                return;
            }

            // TODO 3: Stop unless the new status is Approved.
            if (target.GetAttributeValue<OptionSetValue>("new_status")?.Value != StatusApproved)
            {
                localPluginContext.Trace($"New status is not Approved. New Status: {target.GetAttributeValue<OptionSetValue>("new_status")?.Value}");
                return;
            }

            // TODO 4: Use the pre-image to stop if the status was ALREADY Approved before this save.
            var name = target.GetAttributeValue<string>("new_name");
            if (context.PreEntityImages.TryGetValue("PreImage", out Entity preImage))
            {
                // Retrieve attribute values safely
                var previousStatus = preImage.GetAttributeValue<OptionSetValue>("new_status")?.Value;
                if (previousStatus == StatusApproved)
                {
                    localPluginContext.Trace($"Status was already Approved. Target Id: {target.Id}");
                    return;
                }

                if (string.IsNullOrWhiteSpace(name))
                    name = preImage.GetAttributeValue<string>("new_name");
            } else
            {
                localPluginContext.Trace("Pre-image not found. Cannot determine previous status.");
                return;
            }

            // TODO 5: Build a Task: subject with the request's name, a description, and "regarding" the request.
            var task = new Entity("task");
            string subjectName = $"Follow up on {(string.IsNullOrWhiteSpace(name) ? "Unnamed Request" : name)}";
            task["subject"] = subjectName;
            task["description"] = $"Field request approved on {DateTime.UtcNow:yyyy-MM-dd}. Schedule the field visit.";
            task["regardingobjectid"] = target.ToEntityReference();

            // TODO 6: Create the Task, and write a trace message saying what you did.
            localPluginContext.Trace("Creating follow-up task.");
            var createdTaskGuid = localPluginContext.PluginUserService.Create(task);
            localPluginContext.Trace($"Follow-up task created with subject: {subjectName} and id <{createdTaskGuid}>");
        }
    }
}
