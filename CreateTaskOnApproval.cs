using Microsoft.Xrm.Sdk;
using System;

namespace DataversePluginPractice
{
    /// <summary>
    /// When a Field Request's status changes to Approved, creates a follow-up Task regarding it.
    ///
    /// Registration:
    ///   Message: Update   Table: new_fieldrequest   Stage: PostOperation   Mode: Synchronous
    ///   Filtering attributes: new_status
    ///   Pre-image named "PreImage" with new_status and new_name
    ///
    /// Columns: new_status (choice; Approved = 100000001), new_name.
    /// The Task is created as the plugin user (least-privilege app user), not the calling user.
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

            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity))
            {
                localPluginContext.Trace($"No target entity found in the input parameters. Message Name: {context.MessageName}");
                return;
            }

            var target = (Entity)context.InputParameters["Target"];

            if (target.LogicalName != "new_fieldrequest" || !target.Contains("new_status"))
            {
                localPluginContext.Trace("Target entity is not a new_fieldrequest or does not contain new_status.");
                return;
            }

            if (target.GetAttributeValue<OptionSetValue>("new_status")?.Value != StatusApproved)
            {
                localPluginContext.Trace($"New status is not Approved. New Status: {target.GetAttributeValue<OptionSetValue>("new_status")?.Value}");
                return;
            }

            // The pre-image says whether the record was already Approved (no second task), and supplies the
            // name when this update didn't change it. Without it on Update, the step is misregistered: fail closed.
            var name = target.GetAttributeValue<string>("new_name");
            if (context.PreEntityImages.TryGetValue("PreImage", out Entity preImage))
            {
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

            var task = new Entity("task");
            string subjectName = $"Follow up on {(string.IsNullOrWhiteSpace(name) ? "Unnamed Request" : name)}";
            task["subject"] = subjectName;
            task["description"] = $"Field request approved on {DateTime.UtcNow:yyyy-MM-dd}. Schedule the field visit.";
            task["regardingobjectid"] = target.ToEntityReference();

            localPluginContext.Trace("Creating follow-up task.");
            var createdTaskGuid = localPluginContext.PluginUserService.Create(task);
            localPluginContext.Trace($"Follow-up task created with subject: {subjectName} and id <{createdTaskGuid}>");
        }
    }
}
