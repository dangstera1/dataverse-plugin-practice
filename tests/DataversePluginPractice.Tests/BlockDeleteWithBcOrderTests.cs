using System;
using FakeXrmEasy;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace DataversePluginPractice.Tests
{
    public class BlockDeleteWithBcOrderTests
    {
        // xUnit makes a NEW instance of this class for every test, so each test gets a fresh, empty fake Dataverse.
        private readonly XrmFakedContext _context = new XrmFakedContext();

        private XrmFakedPluginExecutionContext DeleteContext(EntityReference target, Entity preImage = null)
        {
            var pluginContext = _context.GetDefaultPluginContext();
            pluginContext.MessageName = "Delete";
            pluginContext.Stage = 10;
            pluginContext.InputParameters = new ParameterCollection { { "Target", target } };
            if (preImage != null)
            {
                pluginContext.PreEntityImages.Add("PreImage", preImage);
            }
            return pluginContext;
        }

        // Test: Delete on another table is allowed (not blocked)
        [Fact]
        public void Delete_on_another_table_is_allowed()
        {
            // Arrange: a pipeline context that looks like an Update of an account (not our table).
            var target = new EntityReference("account", Guid.NewGuid());
            var pluginContext = DeleteContext(target); // no PreImage needed for this test

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            var ex = Record.Exception(() => PluginTestHarness.Execute(_context, pluginContext, new BlockDeleteWithBcOrder(null, null)));

            // Assert: plugin did not block the delete
            Assert.Null(ex);
            var trace = _context.GetFakeTracingService().DumpTrace();   // one string, a line per Trace call
            Assert.Contains("Target EntityReference is not an opportunity.", trace);
        }

        // TODO: BC order present → blocked
        [Fact]
        public void Delete_with_bc_order_is_blocked()
        {
            // Arrange: a pipeline context that looks like a Delete of an opportunity with a BC order.
            var target = new EntityReference("opportunity", Guid.NewGuid());
            var preImage = new Entity("opportunity", target.Id);
            preImage["new_bcorderid"] = "BC12345"; // BC order is present
            preImage["name"] = "Test Opportunity";
            var pluginContext = DeleteContext(target, preImage);

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            var ex = Record.Exception(() => PluginTestHarness.Execute(_context, pluginContext, new BlockDeleteWithBcOrder(null, null)));
            
            // Assert: plugin blocked the delete
            Assert.NotNull(ex);
            Assert.IsType<InvalidPluginExecutionException>(ex);
            Assert.Contains("cannot delete", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("BC12345", ex.Message);
            Assert.Contains("Test Opportunity", ex.Message);
        }

        // TODO: No BC order → allowed
        [Fact]
        public void Delete_with_no_bc_order_is_allowed()
        {
            // Arrange: a pipeline context that looks like a Delete of an opportunity with a BC order.
            var target = new EntityReference("opportunity", Guid.NewGuid());
            var preImage = new Entity("opportunity", target.Id);
            preImage["name"] = "Test Opportunity";
            var pluginContext = DeleteContext(target, preImage);

            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            var ex = Record.Exception(() => PluginTestHarness.Execute(_context, pluginContext, new BlockDeleteWithBcOrder(null, null)));

            // Assert: plugin allowed the delete
            Assert.Null(ex);
            var trace = _context.GetFakeTracingService().DumpTrace();   // one string, a line per Trace call
            Assert.Contains("No BC order found in pre-image. Allowing deletion.", trace);
        }

        // TODO: No PreImage → blocked (fail closed)
        [Fact]
        public void Delete_with_no_preimage_is_blocked()
        {
            // Arrange: a pipeline context that looks like a Delete of an opportunity with no PreImage.
            var target = new EntityReference("opportunity", Guid.NewGuid());
            var pluginContext = DeleteContext(target); // no PreImage
            
            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            var ex = Record.Exception(() => PluginTestHarness.Execute(_context, pluginContext, new BlockDeleteWithBcOrder(null, null)));
            
            // Assert: plugin blocked the delete
            Assert.NotNull(ex);
            Assert.IsType<InvalidPluginExecutionException>(ex);
            Assert.Contains("system check", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        // TODO: Target is an Entity → allowed
        [Fact]
        public void Delete_with_target_as_entity_is_allowed()
        {
            // Arrange: a pipeline context that looks like a Delete of an opportunity with a BC order, but the Target is an Entity (not an EntityReference).
            var target = new Entity("opportunity", Guid.NewGuid()); // Target is an Entity
            var preImage = new Entity("opportunity", target.Id);
            preImage["new_bcorderid"] = "BC12345"; // BC order is present
            preImage["name"] = "Test Opportunity";

            var pluginContext = _context.GetDefaultPluginContext();
            pluginContext.MessageName = "Delete";
            pluginContext.Stage = 10;
            pluginContext.InputParameters = new ParameterCollection { { "Target", target } };
            if (preImage != null)
            {
                pluginContext.PreEntityImages.Add("PreImage", preImage);
            }
            
            // Act: run the plugin. Its constructor takes (unsecure, secure) config, so pass an instance.
            var ex = Record.Exception(() => PluginTestHarness.Execute(_context, pluginContext, new BlockDeleteWithBcOrder(null, null)));

            // Assert: plugin allowed the delete because it only checks for EntityReference in InputParameters
            Assert.Null(ex);
            var trace = _context.GetFakeTracingService().DumpTrace();   // one string, a line per Trace call
            Assert.Contains("No target EntityReference", trace);
        }
    }
}
