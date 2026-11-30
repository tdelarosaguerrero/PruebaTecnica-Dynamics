# Explicacion Tecnica - Prueba Dynamics CRM y F&O

**Candidato:** Gabriel Pichardo
**Fecha:** Noviembre 2026

---

## INDICE

1. [Parte 1 - Respuestas Teoricas](#parte-1---respuestas-teoricas)
2. [Parte 2 - Desarrollo X++ para F&O](#parte-2---desarrollo-x-para-fo)
3. [Parte 3 - Desarrollo C# para CRM](#parte-3---desarrollo-c-para-crm)
4. [Como Ejecutar las Pruebas](#como-ejecutar-las-pruebas)

---

## PARTE 1 - RESPUESTAS TEORICAS

### P1: Extensibilidad en F&O vs Overlayering

**Concepto:** En versiones anteriores de AX se usaba "overlayering" (modificar codigo base directamente). Ahora en F&O se usa extensibilidad.

**Mecanismos disponibles:**
- **Chain of Command (CoC):** Permite "envolver" metodos existentes con next
- **Extensiones de tabla:** Agregar campos sin tocar la tabla original
- **Event handlers:** Suscribirse a eventos pre/post de metodos
- **Delegates:** Puntos de extension definidos por Microsoft

**Ventaja principal:** Las actualizaciones de Microsoft no rompen el codigo personalizado.

---

### P2: Tipos de Plugins en CRM

| Tipo | Momento | Uso |
|------|---------|-----|
| PreValidation | Antes de validar | Validaciones tempranas |
| PreOperation | Antes de guardar en BD | Modificar datos antes de guardar |
| PostOperation Sync | Despues de guardar | Logica que necesita el ID creado |
| PostOperation Async | En cola asincrona | Integraciones, emails |

**Criterio de eleccion:** Si necesito modificar datos antes de guardar uso PreOperation. Si necesito el registro ya creado uso PostOperation.

---

### P3: Seguridad en F&O

**Jerarquia:**
```
Rol de Seguridad
  └── Duty (conjunto de privilegios)
       └── Privilege (permiso especifico)
            └── Entry Point (menu, tabla, etc.)
```

**Segregacion de funciones (SOD):** Se configura en Administracion del sistema > Seguridad > Segregacion de funciones. Define que dos duties no pueden estar en el mismo usuario.

---

### P4: Indices en SQL Server

**Clustered:** Ordena fisicamente los datos en disco. Solo puede haber uno por tabla. Ideal para rangos de fechas o busquedas frecuentes.

**Non-clustered:** Estructura separada con punteros a los datos. Puede haber varios. Ideal para columnas de filtrado.

**Covering index:** Incluye todas las columnas de la consulta, evitando ir a la tabla.

---

### P5: Bloqueos y Deadlocks

**Estrategias:**
- Usar `NOLOCK` o `READ UNCOMMITTED` para reportes (cuidado con dirty reads)
- Mantener transacciones cortas
- Acceder tablas en el mismo orden en todos los procesos
- Usar indices adecuados para reducir tiempo de bloqueo

---

### P6: Pruebas Unitarias en F&O

**Framework:** SysTest (similar a MSTest)

```xpp
[SysTestMethodAttribute]
public void testValidacion()
{
    // Arrange - preparar datos
    // Act - ejecutar logica
    // Assert - verificar resultado
    this.assertEquals(esperado, actual);
}
```

**Atributos:** `SysTestMethodAttribute`, `SysTestCheckInTest`, `SysTestGranularityAttribute`

---

### P7: DevOps y ALM

**Flujo tipico:**
1. Desarrollador hace commit en rama feature
2. Build pipeline compila el modelo
3. Se genera deployable package
4. Release pipeline despliega a ambiente de pruebas
5. Aprobacion manual para produccion
6. Despliegue via LCS

**Herramientas:** Azure DevOps, LCS, Power Platform Build Tools

---

### P8: ETag en Web API

**Concepto:** ETag es un hash del estado del registro. Se usa para:
- **Concurrencia optimista:** Si el ETag cambio, alguien mas modifico el registro
- **Cache:** Si el ETag es igual, usar version en cache

**Implementacion:**
```csharp
request.Headers.Add("If-Match", etag); // Falla si cambio
request.Headers.Add("If-None-Match", etag); // Retorna 304 si no cambio
```

---

### P9: Batch Jobs en F&O

**SysOperation Framework:**
- **Controller:** Orquesta la ejecucion
- **Service:** Contiene la logica de negocio
- **Contract:** Define los parametros (DataContract)
- **UIBuilder:** Personaliza el dialogo (opcional)

**Recurrence:** Se configura via `BatchHeader` con patrones como "cada lunes a las 6am".

---

### P10: Row-Level Security en CRM

**Opciones:**
- **Business Units:** Segmenta por unidad organizacional
- **Teams:** Grupos que comparten acceso
- **Access Teams:** Equipos dinamicos por registro
- **Field-Level Security:** Oculta campos especificos

**Ejemplo practico:** Un vendedor solo ve sus propias oportunidades (Owner = yo), pero un gerente ve las de su equipo (Business Unit).

---

## PARTE 2 - DESARROLLO X++ PARA F&O

### Escenario
Control de revision reforzada para ordenes de compra mayores a $100,000 USD.

### 2.1 Objetos Creados

| Tipo | Nombre | Descripcion |
|------|--------|-------------|
| EDT | XYZPurchAmountThreshold | Umbral de monto (Real) |
| Enum | XYZPurchReviewStatus | Estados: Pendiente, Aprobado, Rechazado |
| Extension Tabla | PurchTable.XYZ | Campos new_ReviewStatus, new_ReviewedBy, new_ReviewDate |
| Clase | XYZPurchTable_Extension | Validacion CoC |
| Clase | XYZPurchReviewBatchService | Logica del batch |
| Clase | XYZPurchReviewBatchController | Controlador SysOperation |
| Data Entity | XYZPurchTableReviewEntity | Exposicion OData |

### 2.2 Validacion con Chain of Command

**Archivo:** `02_ValidacionCoC.xpp`

```xpp
[ExtensionOf(tableStr(PurchTable))]
public final class XYZPurchTable_Extension
{
    public boolean validateWrite()
    {
        boolean isValid = next validateWrite(); // Llama al metodo original

        if (isValid)
        {
            isValid = this.xyzValidateReviewStatus();
        }
        return isValid;
    }

    private boolean xyzValidateReviewStatus()
    {
        boolean isValid = true;

        // Si el monto supera el umbral
        if (this.PurchTotalAmount > XYZPurchParameters::find().AmountThreshold)
        {
            // Y no esta aprobado, bloquear
            if (this.XYZReviewStatus != XYZPurchReviewStatus::Aprobado)
            {
                isValid = checkFailed("Orden requiere revision reforzada");
            }
        }
        return isValid;
    }
}
```

**Explicacion paso a paso:**
1. `[ExtensionOf(...)]` indica que extendemos la tabla PurchTable
2. `next validateWrite()` ejecuta la validacion original de Microsoft
3. Solo si pasa la validacion original, ejecutamos la nuestra
4. Verificamos si el monto supera el umbral configurado
5. Si supera y no esta aprobada, bloqueamos con `checkFailed()`

### 2.3 Proceso Batch con SysOperation

**Archivo:** `03_BatchSysOperation.xpp`

**Contract (parametros):**
```xpp
[DataContractAttribute]
public class XYZPurchReviewBatchContract
{
    PurchId purchIdFrom;
    PurchId purchIdTo;

    [DataMemberAttribute("Desde PurchId")]
    public PurchId parmPurchIdFrom(PurchId _value = purchIdFrom)
    {
        purchIdFrom = _value;
        return purchIdFrom;
    }
}
```

**Service (logica):**
```xpp
public class XYZPurchReviewBatchService extends SysOperationServiceBase
{
    public void processRecords(XYZPurchReviewBatchContract _contract)
    {
        PurchTable purchTable;

        while select forupdate purchTable
            where purchTable.PurchId >= _contract.parmPurchIdFrom()
               && purchTable.PurchId <= _contract.parmPurchIdTo()
               && purchTable.PurchTotalAmount > this.getThreshold()
               && purchTable.XYZReviewStatus == XYZPurchReviewStatus::Pendiente
        {
            ttsbegin;
            purchTable.XYZReviewStatus = XYZPurchReviewStatus::EnRevision;
            purchTable.update();
            this.enviarNotificacion(purchTable);
            ttscommit;
        }
    }
}
```

**Explicacion:**
1. El Contract define que parametros pide el batch (rango de ordenes)
2. El Service contiene la logica: busca ordenes pendientes sobre el umbral
3. Para cada una, cambia el estado a "En Revision" y notifica
4. `ttsbegin/ttscommit` asegura transaccionalidad

### 2.4 Pruebas Unitarias

**Archivo:** `04_PruebasUnitarias.xpp`

```xpp
[SysTestMethodAttribute]
public void testOrdenSobreUmbralRequiereRevision()
{
    // Arrange
    PurchTable purchTable;
    purchTable.PurchId = "PO-TEST-001";
    purchTable.PurchTotalAmount = 150000; // Sobre umbral
    purchTable.XYZReviewStatus = XYZPurchReviewStatus::Pendiente;

    // Act
    boolean resultado = purchTable.validateWrite();

    // Assert
    this.assertFalse(resultado, "Debe fallar sin revision");
}

[SysTestMethodAttribute]
public void testOrdenAprobadaPuedeGuardar()
{
    // Arrange
    PurchTable purchTable;
    purchTable.PurchTotalAmount = 150000;
    purchTable.XYZReviewStatus = XYZPurchReviewStatus::Aprobado; // Ya aprobada

    // Act
    boolean resultado = purchTable.validateWrite();

    // Assert
    this.assertTrue(resultado, "Debe permitir guardar");
}
```

### 2.5 Data Entity para OData

**Proposito:** Exponer datos para integraciones externas via API REST.

```xpp
[DataEntityPublicView]
public class XYZPurchTableReviewEntity extends common
{
    // Campos expuestos
    PurchId         PurchId;
    PurchTotalAmount TotalAmount;
    XYZReviewStatus ReviewStatus;

    // Mapeo a tabla base
    public static void mapFields(DataEntityTableMapping _mapping)
    {
        _mapping.addTableMapping(tableNum(PurchTable), "PurchTable");
        _mapping.addFieldMapping("PurchId", fieldNum(PurchTable, PurchId));
        // ...
    }
}
```

**Acceso OData:**
```
GET /data/XYZPurchTableReviewEntities?$filter=ReviewStatus eq 'Pendiente'
```

---

## PARTE 3 - DESARROLLO C# PARA CRM

### Escenario
Sistema de expedientes de supervision con multas. Dos plugins y un cliente de integracion.

### 3.1 Plugin: Reglas de Cierre

**Archivo:** `Plugins/ExpedienteReglasCierrePlugin.cs`

**Registro:**
- Entidad: `new_expediente`
- Mensaje: `Update`
- Etapa: `PreOperation`
- Modo: `Synchronous`

**Logica:**

```csharp
public void Execute(IServiceProvider serviceProvider)
{
    var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
    var target = (Entity)context.InputParameters["Target"];

    // Regla 1: No cerrar si hay tareas abiertas
    if (target.Contains("new_estado"))
    {
        var nuevoEstado = ((OptionSetValue)target["new_estado"]).Value;
        if (nuevoEstado == 4) // Cerrado
        {
            var tareas = BuscarTareasAbiertas(expedienteId);
            if (tareas.Entities.Count > 0)
            {
                throw new InvalidPluginExecutionException(
                    "No se puede cerrar, hay tareas pendientes.");
            }
            // Si pasa, asignar fecha de cierre
            target["new_fechacierre"] = DateTime.UtcNow;
        }
    }

    // Regla 2: No modificar multa en Resolucion Firme
    if (target.Contains("new_montomulta"))
    {
        var preImage = context.PreEntityImages["PreImage"];
        var estadoActual = ((OptionSetValue)preImage["new_estado"]).Value;

        if (estadoActual == 3) // Resolucion Firme
        {
            throw new InvalidPluginExecutionException(
                "No se puede cambiar la multa en Resolucion Firme.");
        }
    }
}
```

**Explicacion paso a paso:**

1. **Obtenemos el contexto:** El `IServiceProvider` nos da acceso al contexto de ejecucion
2. **Extraemos el Target:** Es la entidad que se esta actualizando con los campos modificados
3. **Regla de cierre:**
   - Verificamos si estan cambiando el estado a "Cerrado" (valor 4)
   - Consultamos si hay tareas relacionadas con `statecode = 0` (abiertas)
   - Si hay tareas, lanzamos excepcion que cancela la operacion
   - Si no hay, asignamos automaticamente la fecha de cierre
4. **Regla de multa:**
   - Usamos el PreImage para ver el estado ANTES del cambio
   - Si esta en "Resolucion Firme" y tratan de cambiar la multa, bloqueamos

### 3.2 Plugin: Solicitud de Cobro

**Archivo:** `Plugins/ExpedienteSolicitudCobroPlugin.cs`

**Registro:**
- Entidad: `new_expediente`
- Mensaje: `Update`
- Etapa: `PostOperation`
- Modo: `Asynchronous`

**Logica:**

```csharp
public void Execute(IServiceProvider serviceProvider)
{
    // Verificar profundidad para evitar loops
    if (context.Depth > 1) return;

    var target = (Entity)context.InputParameters["Target"];
    var preImage = context.PreEntityImages["PreImage"];

    // Solo procesar si CAMBIO a Resolucion Firme
    if (!target.Contains("new_estado")) return;

    var nuevoEstado = ((OptionSetValue)target["new_estado"]).Value;
    var estadoAnterior = ((OptionSetValue)preImage["new_estado"]).Value;

    // Si ya estaba en Resolucion Firme, no hacer nada
    if (nuevoEstado != 3 || estadoAnterior == 3) return;

    // Obtener monto de multa
    var expediente = service.Retrieve("new_expediente", expedienteId,
        new ColumnSet("new_montomulta"));
    var monto = ((Money)expediente["new_montomulta"]).Value;

    // Si no hay multa, no crear solicitud
    if (monto <= 0) return;

    // Verificar idempotencia - no duplicar
    var existentes = BuscarSolicitudesExistentes(expedienteId);
    if (existentes.Entities.Count > 0) return;

    // Crear solicitud de cobro
    var solicitud = new Entity("new_solicitudcobro")
    {
        ["new_expedienteid"] = new EntityReference("new_expediente", expedienteId),
        ["new_monto"] = new Money(monto),
        ["new_estadocobro"] = new OptionSetValue(1) // Pendiente
    };
    service.Create(solicitud);
}
```

**Explicacion paso a paso:**

1. **Control de profundidad:** `context.Depth > 1` evita que el plugin se dispare recursivamente
2. **Verificar cambio de estado:** Solo actuamos si el estado CAMBIO a Resolucion Firme, no si ya estaba
3. **Validar monto:** Si la multa es 0, no tiene sentido crear solicitud de cobro
4. **Idempotencia:** Antes de crear, verificamos que no exista ya una solicitud para este expediente
5. **Crear solicitud:** Solo si pasa todas las validaciones, creamos el registro

**Por que PostOperation Async?**
- No necesitamos modificar el expediente
- La creacion de la solicitud puede tomar tiempo
- Si falla, no debe bloquear la actualizacion del expediente

### 3.3 Cliente Web API

**Archivo:** `Integration/SolicitudCobroClient.cs`

**Caracteristicas implementadas:**
- Autenticacion con MSAL (OAuth 2.0)
- Paginacion con `@odata.nextLink`
- Manejo de ETag para concurrencia
- Retry automatico para errores 429 y 5xx

```csharp
public class SolicitudCobroClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly IConfidentialClientApplication _auth;

    // Autenticacion
    private async Task<string> GetTokenAsync()
    {
        var result = await _auth.AcquireTokenForClient(
            new[] { $"{_crmUrl}/.default" }).ExecuteAsync();
        return result.AccessToken;
    }

    // Consulta con paginacion
    public async IAsyncEnumerable<Entity> GetPendientesAsync()
    {
        string url = $"{_crmUrl}/api/data/v9.2/new_solicitudcobros" +
                     "?$filter=new_estadocobro eq 1"; // Pendientes

        while (!string.IsNullOrEmpty(url))
        {
            var response = await GetWithRetryAsync(url);
            var data = JsonSerializer.Deserialize<ODataResponse>(response);

            foreach (var entity in data.Value)
                yield return entity;

            url = data.NextLink; // Siguiente pagina
        }
    }

    // Actualizacion con ETag
    public async Task<bool> MarcarProcesadaAsync(Guid id, string etag)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch,
            $"{_crmUrl}/api/data/v9.2/new_solicitudcobros({id})");

        request.Headers.Add("If-Match", etag); // Concurrencia optimista
        request.Content = JsonContent.Create(new { new_estadocobro = 2 });

        var response = await _http.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.PreconditionFailed)
            return false; // Alguien mas lo modifico

        return response.IsSuccessStatusCode;
    }

    // Retry para errores transitorios
    private async Task<string> GetWithRetryAsync(string url, int maxRetries = 3)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            var response = await _http.GetAsync(url);

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadAsStringAsync();

            if (response.StatusCode == (HttpStatusCode)429 ||
                (int)response.StatusCode >= 500)
            {
                // Esperar antes de reintentar
                var delay = response.Headers.RetryAfter?.Delta ??
                            TimeSpan.FromSeconds(Math.Pow(2, i));
                await Task.Delay(delay);
                continue;
            }

            response.EnsureSuccessStatusCode(); // Lanza excepcion
        }
        throw new Exception("Max retries exceeded");
    }
}
```

**Explicacion:**

1. **MSAL:** Usamos `ConfidentialClientApplication` para autenticacion de servidor a servidor
2. **Paginacion:** Dataverse retorna maximo 5000 registros. Si hay mas, incluye `@odata.nextLink`
3. **ETag:** Antes de actualizar, enviamos `If-Match` con el ETag. Si cambio, retorna 412
4. **Retry:** Para errores 429 (rate limit) y 5xx (servidor), esperamos y reintentamos

### 3.4 Diseno de Seguridad

**Archivo:** `Seguridad_Registro.md`

**Modelo propuesto:**

```
Unidad de Negocio: Superintendencia
├── BU Region Norte
│   └── Equipo Supervision Norte
├── BU Region Sur
│   └── Equipo Supervision Sur
└── BU Cobranzas (centralizado)
```

**Roles:**
| Rol | Acceso Expediente | Acceso Solicitud |
|-----|-------------------|------------------|
| Supervisor Regional | CRUD propio + BU | Solo lectura |
| Jefe Regional | CRUD BU completa | Solo lectura |
| Analista Cobranzas | Solo lectura | CRUD asignadas |
| Administrador | Organizacion completa | Organizacion completa |

**Field-Level Security:**
- Campo `new_montomulta`: Solo visible para roles Jefe y Administrador
- Perfil: "Acceso Montos Confidenciales"

---

## COMO EJECUTAR LAS PRUEBAS

### Prueba de Escritorio (Simulacion)

```bash
cd Parte3_CRM_CSharp/Tests
dotnet run --project XYZ.Expedientes.PruebaEscritorio.csproj
```

**Salida esperada:**
```
==============================================
  PRUEBA DE ESCRITORIO - PLUGINS CRM
==============================================

TEST 1: Intentar cerrar expediente con tareas abiertas
  Resultado: PASS - Cierre bloqueado correctamente

TEST 2: Cerrar expediente sin tareas abiertas
  Resultado: PASS - Expediente cerrado con fecha

... (8 tests en total)

==============================================
  FIN DE PRUEBA DE ESCRITORIO
==============================================
```

### Compilar Plugins

```bash
cd Parte3_CRM_CSharp/Plugins
dotnet build
```

Genera: `bin/Debug/net462/XYZ.Expedientes.Plugins.dll`

### Compilar Cliente Integracion

```bash
cd Parte3_CRM_CSharp/Integration
dotnet build
dotnet run -- https://tuorg.crm.dynamics.com client-id secret tenant-id
```

---

## RESUMEN DE DECISIONES TECNICAS

| Componente | Decision | Justificacion |
|------------|----------|---------------|
| Plugin Cierre | PreOperation Sync | Necesita modificar Target antes de guardar |
| Plugin Cobro | PostOperation Async | No bloquea al usuario, tolerante a fallos |
| Validacion CoC | next primero | Respeta validaciones de Microsoft |
| Batch | SysOperation | Estandar moderno, mejor que RunBaseBatch |
| Web API | MSAL + Retry | Patron recomendado por Microsoft |
| Seguridad | Business Units | Escala bien para organizaciones grandes |

---

*Documento generado para explicacion tecnica de la prueba.*
