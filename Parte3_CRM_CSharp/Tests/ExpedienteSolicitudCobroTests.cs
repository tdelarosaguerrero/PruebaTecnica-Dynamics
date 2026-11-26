using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;

namespace XYZ.Expedientes.Tests
{
    [TestClass]
    public class ExpedienteSolicitudCobroTests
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

            _context.Setup(x => x.Depth).Returns(1);
        }

        [TestMethod]
        [Description("Debe crear solicitud de cobro al pasar a Resolucion Firme con multa > 0")]
        public void CrearSolicitud_AlPasarAResolucionFirme()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3) // Resolucion Firme
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(2) // En Analisis (estado anterior)
            };

            var expedienteCompleto = new Entity("new_expediente", expedienteId)
            {
                ["new_montomulta"] = new Money(5000m)
            };

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            // Retrieve del expediente para obtener monto
            _service.Setup(x => x.Retrieve("new_expediente", expedienteId, It.IsAny<ColumnSet>()))
                .Returns(expedienteCompleto);

            // No existe solicitud previa
            _service.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(new EntityCollection());

            // Capturar la solicitud creada
            Entity solicitudCreada = null;
            _service.Setup(x => x.Create(It.IsAny<Entity>()))
                .Callback<Entity>(e => solicitudCreada = e)
                .Returns(Guid.NewGuid());

            // Act
            var plugin = new Plugins.ExpedienteSolicitudCobroPlugin();
            plugin.Execute(_serviceProvider.Object);

            // Assert
            Assert.IsNotNull(solicitudCreada);
            Assert.AreEqual("new_solicitudcobro", solicitudCreada.LogicalName);
            Assert.AreEqual(5000m, ((Money)solicitudCreada["new_monto"]).Value);
            Assert.AreEqual(1, ((OptionSetValue)solicitudCreada["new_estadocobro"]).Value); // Pendiente

            Console.WriteLine("PASS: Solicitud de cobro creada correctamente");
            Console.WriteLine($"  - Monto: {((Money)solicitudCreada["new_monto"]).Value}");
            Console.WriteLine($"  - Estado: Pendiente");
        }

        [TestMethod]
        [Description("No debe crear solicitud si multa es 0")]
        public void NoCrearSolicitud_SiMultaEsCero()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3)
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(2)
            };

            var expedienteCompleto = new Entity("new_expediente", expedienteId)
            {
                ["new_montomulta"] = new Money(0m) // Sin multa
            };

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            _service.Setup(x => x.Retrieve("new_expediente", expedienteId, It.IsAny<ColumnSet>()))
                .Returns(expedienteCompleto);

            // Act
            var plugin = new Plugins.ExpedienteSolicitudCobroPlugin();
            plugin.Execute(_serviceProvider.Object);

            // Assert - no debe llamar Create
            _service.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
            Console.WriteLine("PASS: No se creo solicitud porque multa es 0");
        }

        [TestMethod]
        [Description("No debe duplicar solicitud si ya existe una")]
        public void NoCrearSolicitud_SiYaExiste()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3)
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(2)
            };

            var expedienteCompleto = new Entity("new_expediente", expedienteId)
            {
                ["new_montomulta"] = new Money(5000m)
            };

            // Ya existe una solicitud
            var solicitudExistente = new Entity("new_solicitudcobro", Guid.NewGuid());
            var solicitudesExistentes = new EntityCollection(new[] { solicitudExistente });

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            _service.Setup(x => x.Retrieve("new_expediente", expedienteId, It.IsAny<ColumnSet>()))
                .Returns(expedienteCompleto);

            _service.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(solicitudesExistentes);

            // Act
            var plugin = new Plugins.ExpedienteSolicitudCobroPlugin();
            plugin.Execute(_serviceProvider.Object);

            // Assert - no debe llamar Create
            _service.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
            Console.WriteLine("PASS: No se duplico solicitud (idempotencia)");
        }

        [TestMethod]
        [Description("No debe procesar si ya estaba en Resolucion Firme")]
        public void NoProcesar_SiYaEstabaEnResolucionFirme()
        {
            // Arrange
            var expedienteId = Guid.NewGuid();
            var target = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3)
            };

            var preImage = new Entity("new_expediente", expedienteId)
            {
                ["new_estado"] = new OptionSetValue(3) // Ya estaba en Resolucion Firme
            };

            var images = new EntityImageCollection { { "PreImage", preImage } };

            _context.Setup(x => x.InputParameters).Returns(new ParameterCollection { { "Target", target } });
            _context.Setup(x => x.MessageName).Returns("Update");
            _context.Setup(x => x.PreEntityImages).Returns(images);

            // Act
            var plugin = new Plugins.ExpedienteSolicitudCobroPlugin();
            plugin.Execute(_serviceProvider.Object);

            // Assert - no debe llamar Retrieve ni Create
            _service.Verify(x => x.Retrieve(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<ColumnSet>()), Times.Never);
            _service.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
            Console.WriteLine("PASS: No proceso porque ya estaba en Resolucion Firme");
        }
    }
}
