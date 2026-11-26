using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;

namespace XYZ.Expedientes.Tests
{
    [TestClass]
    public class ExpedienteReglasCierreTests
    {
        private Mock<IServiceProvider> _serviceProvider;
        private Mock<IPluginExecutionContext> _context;
        private Mock<IOrganizationServiceFactory> _factory;
        private Mock<IOrganizationService> _service;
        private Mock<ITracingService> _tracing;

        [TestInitialize]
        public void Setup()
        {
            _serviceProvider = new Mock<IServiceProvider>();
            _context = new Mock<IPluginExecutionContext>();
            _factory = new Mock<IOrganizationServiceFactory>();
            _service = new Mock<IOrganizationService>();
            _tracing = new Mock<ITracingService>();

            _serviceProvider.Setup(x => x.GetService(typeof(IPluginExecutionContext)))
                .Returns(_context.Object);
            _serviceProvider.Setup(x => x.GetService(typeof(IOrganizationServiceFactory)))
                .Returns(_factory.Object);
            _serviceProvider.Setup(x => x.GetService(typeof(ITracingService)))
                .Returns(_tracing.Object);
            _factory.Setup(x => x.CreateOrganizationService(It.IsAny<Guid?>()))
                .Returns(_service.Object);
        }

        [TestMethod]
        [Description("No debe cerrar expediente si tiene tareas abiertas")]
        public void NoCerrar_SiHayTareasAbiertas()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(4) // Cerrado
            };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(new EntityImageCollection());

            // Simular que hay una tarea abierta
            var tareaAbierta = new Entity("task", Guid.NewGuid());
            var tareasCollection = new EntityCollection(new[] { tareaAbierta });

            _service.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(tareasCollection);

            // Act & Assert
            var plugin = new Plugins.ExpedienteReglasCierrePlugin();

            var ex = Assert.ThrowsException<InvalidPluginExecutionException>(
                () => plugin.Execute(_serviceProvider.Object));

            Assert.IsTrue(ex.Message.Contains("tareas pendientes"));
            Console.WriteLine("PASS: Se bloqueo el cierre porque hay tareas abiertas");
        }

        [TestMethod]
        [Description("Debe permitir cerrar si no hay tareas abiertas")]
        public void PermitirCerrar_SinTareasAbiertas()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(4) // Cerrado
            };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(new EntityImageCollection());

            // Sin tareas
            _service.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(new EntityCollection());

            // Act
            var plugin = new Plugins.ExpedienteReglasCierrePlugin();
            plugin.Execute(_serviceProvider.Object);

            // Assert - debe haber asignado fecha de cierre
            Assert.IsTrue(target.Contains("new_fechacierre"));
            Console.WriteLine($"PASS: Fecha de cierre asignada: {target["new_fechacierre"]}");
        }

        [TestMethod]
        [Description("No debe permitir modificar multa en Resolucion Firme")]
        public void NoModificarMulta_EnResolucionFirme()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_montomulta"] = new Money(5000m) // Nuevo monto
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3), // Resolucion Firme
                ["new_montomulta"] = new Money(1000m)   // Monto anterior
            };

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            // Act & Assert
            var plugin = new Plugins.ExpedienteReglasCierrePlugin();

            var ex = Assert.ThrowsException<InvalidPluginExecutionException>(
                () => plugin.Execute(_serviceProvider.Object));

            Assert.IsTrue(ex.Message.Contains("multa"));
            Console.WriteLine("PASS: Se bloqueo el cambio de multa en Resolucion Firme");
        }

        [TestMethod]
        [Description("Debe permitir otros cambios en Resolucion Firme si no es la multa")]
        public void PermitirOtrosCambios_EnResolucionFirme()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_otrocampo"] = "valor nuevo" // Cambio que no es multa
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3), // Resolucion Firme
                ["new_montomulta"] = new Money(1000m)
            };

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            // Act - no debe lanzar excepcion
            var plugin = new Plugins.ExpedienteReglasCierrePlugin();
            plugin.Execute(_serviceProvider.Object);

            Console.WriteLine("PASS: Se permitio cambio de otro campo en Resolucion Firme");
        }
    }
}
