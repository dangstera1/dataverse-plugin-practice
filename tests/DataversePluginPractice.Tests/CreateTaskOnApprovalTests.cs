using System;
using System.Linq;
using FakeXrmEasy;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace DataversePluginPractice.Tests
{
    public class CreateTaskOnApprovalTests
    {
        private const int StatusApproved = 100000001;
        private const int StatusSubmitted = 100000000;

        // xUnit makes a NEW instance of this class for every test, so each test gets a fresh, empty fake Dataverse.
        private readonly XrmFakedContext _context = new XrmFakedContext();

        private XrmFakedPluginExecutionContext UpdateContext(Entity target, Entity preImage = null)
        {
            var pluginContext = _context.GetDefaultPluginContext();
            pluginContext.MessageName = "Update";
            pluginContext.Stage = 40; // PostOperation
            pluginContext.InputParameters = new ParameterCollection { { "Target", target } };
            if (preImage != null)
            {
                pluginContext.PreEntityImages.Add("PreImage", preImage);
            }
            return pluginContext;
        }

        // Smoke test: proves the harness works. Write your own tests below, following this Arrange / Act / Assert shape.
        [Fact]
        public void Update_on_another_table_creates_no_task()
        {
            // Arrange: a pipeline context that looks like an Update of an account (not our table).
            var target = new Entity("account", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);
            var pluginContext = UpdateContext(target); // no PreImage needed for this test

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: no task rows exist in the fake database.
            Assert.Empty(_context.CreateQuery("task").ToList());
        }

        // TODO (you): approved → task created (check subject and regardingobjectid)
        [Fact]
        public void Update_to_approved_creates_task()
        {
            // Arrange: a pipeline context that looks like an Update of a new_fieldrequest to Approved.
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);
            target["new_name"] = "Test Field Request";

            var preImage = new Entity("new_fieldrequest", target.Id);
            preImage["new_status"] = new OptionSetValue(StatusSubmitted); // was Submitted before

            var pluginContext = UpdateContext(target, preImage);

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: one task row exists in the fake database, with the correct subject and regardingobjectid.
            var tasks = _context.CreateQuery("task").ToList();
            Assert.Single(tasks);

            var task = tasks.First();
            Assert.Equal("Follow up on Test Field Request", task.GetAttributeValue<string>("subject"));
            Assert.Equal(target.Id, task.GetAttributeValue<EntityReference>("regardingobjectid")?.Id);
        }

        // TODO (you): already approved in the PreImage → no task
        [Fact]
        public void Update_to_approved_when_already_approved_creates_no_task()
        {
            // Arrange: a pipeline context that looks like an Update of a new_fieldrequest to Approved.
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);
            target["new_name"] = "Test Field Request";

            var preImage = new Entity("new_fieldrequest", target.Id);
            preImage["new_status"] = new OptionSetValue(StatusApproved); // was Approved before

            var pluginContext = UpdateContext(target, preImage);

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: Already Approved in PreImage -> no task
            Assert.Empty(_context.CreateQuery("task").ToList());
        }

        // TODO (you): other status → no task
        [Fact]
        public void Update_to_other_status_creates_no_task()
        {
            // Arrange: a pipeline context that looks like an Update of a new_fieldrequest to Submitted (not Approved).
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusSubmitted);
            target["new_name"] = "Test Field Request";

            var preImage = new Entity("new_fieldrequest", target.Id);
            preImage["new_status"] = new OptionSetValue(StatusSubmitted); // was Submitted before

            var pluginContext = UpdateContext(target, preImage);

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: no task rows exist in the fake database.
            Assert.Empty(_context.CreateQuery("task").ToList());
        }


        // TODO (you): no "Target" in InputParameters → no exception, no task
        [Fact]
        public void Update_with_no_target_creates_no_task()
        {
            // Arrange: a pipeline context that looks like an Update of a new_fieldrequest to Approved, but with no "Target" in InputParameters.
            var pluginContext = _context.GetDefaultPluginContext();
            pluginContext.MessageName = "Update";
            pluginContext.Stage = 40; // PostOperation

            // No "Target" in InputParameters

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));
            
            // Assert: no task rows exist in the fake database.
            Assert.Empty(_context.CreateQuery("task").ToList());
        }

        // TODO (you): no PreImage registered → no task
        [Fact]
        public void Update_with_no_preimage_creates_no_task()
        {
            // Arrange: a pipeline context that looks like an Update of a new_fieldrequest to Approved, but with no PreImage registered.
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);
            target["new_name"] = "Test Field Request";
            var pluginContext = UpdateContext(target); // no PreImage

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: no task rows exist in the fake database.
            Assert.Empty(_context.CreateQuery("task").ToList());
        }

        [Fact]
        public void Update_to_approved_with_name_only_in_preimage_uses_preimage_name()
        {
            // Arrange: target has ONLY new_status (Approved). No new_name. That's the change slip.
            //          preImage has new_status (Submitted) AND new_name. That's the "before" snapshot.
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);

            var preImage = new Entity("new_fieldrequest", target.Id);
            preImage["new_status"] = new OptionSetValue(StatusSubmitted); // was Submitted before
            preImage["new_name"] = "Test Field Request"; // name is only in preImage

            var pluginContext = UpdateContext(target, preImage);

            // Act: same as your other tests.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: exactly one task, and its subject is built from the PreImage's name.
            var tasks = _context.CreateQuery("task").ToList();
            Assert.Single(tasks);

            var task = tasks.First();
            Assert.Equal("Follow up on Test Field Request", task.GetAttributeValue<string>("subject"));
            Assert.Equal(target.Id, task.GetAttributeValue<EntityReference>("regardingobjectid")?.Id);
        }

        [Fact]
        public void Update_to_approved_with_no_name_anywhere_uses_unnamed_request()
        {
            // Arrange: target has only new_status (Approved).
            //          preImage has only new_status (Submitted). No name in either.
            var target = new Entity("new_fieldrequest", Guid.NewGuid());
            target["new_status"] = new OptionSetValue(StatusApproved);

            var preImage = new Entity("new_fieldrequest", target.Id);
            preImage["new_status"] = new OptionSetValue(StatusSubmitted); // was Submitted before

            var pluginContext = UpdateContext(target, preImage); // no PreImage

            // Act: same as before.
            PluginTestHarness.Execute(_context, pluginContext, new CreateTaskOnApproval(null, null));

            // Assert: one task, subject "Follow up on Unnamed Request".
            var tasks = _context.CreateQuery("task").ToList();
            Assert.Single(tasks);

            var task = tasks.First();
            Assert.Equal("Follow up on Unnamed Request", task.GetAttributeValue<string>("subject"));
            Assert.Equal(target.Id, task.GetAttributeValue<EntityReference>("regardingobjectid")?.Id);
        }
    }
}