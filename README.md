# Prueba Tecnica - Dynamics CRM y F&O

**Candidato:** Gabriel Pichardo
**Fecha:** Noviembre 2026

---

## Estructura

```
├── Parte1_Teorica/
│   └── Respuestas.md
│
├── Parte2_FO_XPlusPlus/
│   ├── 01_ListaObjetos.md
│   ├── 02_ValidacionCoC.xpp
│   ├── 03_BatchSysOperation.xpp
│   ├── 04_PruebasUnitarias.xpp
│   └── 05_DataEntity_Seguridad.md
│
└── Parte3_CRM_CSharp/
    ├── Plugins/
    │   ├── ExpedienteReglasCierrePlugin.cs
    │   ├── ExpedienteSolicitudCobroPlugin.cs
    │   └── XYZ.Expedientes.Plugins.csproj
    ├── Integration/
    │   ├── SolicitudCobroClient.cs
    │   ├── Program.cs
    │   └── XYZ.Expedientes.Integration.csproj
    ├── Tests/
    │   ├── PruebaEscritorio.cs
    │   ├── ExpedienteReglasCierreTests.cs
    │   ├── ExpedienteSolicitudCobroTests.cs
    │   ├── XYZ.Expedientes.PruebaEscritorio.csproj
    │   └── XYZ.Expedientes.Tests.csproj
    └── Seguridad_Registro.md
```

---

## Como compilar

### CRM Plugins (C#)

```bash
cd Parte3_CRM_CSharp/Plugins
dotnet restore
dotnet build
```

**Requisitos:**
- .NET Framework 4.6.2
- Visual Studio 2019+ o dotnet CLI

**Dependencias NuGet:**
- Microsoft.CrmSdk.CoreAssemblies 9.0.2.49

> Para produccion: generar Key.snk y descomentar SignAssembly en el .csproj

### Cliente Web API (C#)

```bash
cd Parte3_CRM_CSharp/Integration
dotnet restore
dotnet build

# Ejecutar
dotnet run -- https://tuorg.crm.dynamics.com client-id client-secret tenant-id
```

**Requisitos:**
- .NET 6.0+

**Dependencias NuGet:**
- Microsoft.Identity.Client
- System.Text.Json

### F&O X++

Los archivos `.xpp` se importan en Visual Studio con la extension de Dynamics 365 F&O:

1. Crear modelo nuevo en AOT
2. Importar los archivos como clases
3. Crear los objetos de metadata (EDT, Enum, extensiones de tabla) segun `01_ListaObjetos.md`
4. Compilar y sincronizar base de datos

**Requisitos:**
- Visual Studio 2019 con extension D365 F&O
- Ambiente de desarrollo Tier 1

---

## Contenido

### Parte 1 - Teorica (40 pts)
10 preguntas sobre extensibilidad, plugins, seguridad, SQL Server y ALM.

### Parte 2 - F&O X++ (30 pts)
Control de revision reforzada para ordenes de compra de alto monto:
- Validacion con Chain of Command
- Proceso batch con SysOperation
- Data Entity para OData
- Seguridad con segregacion de funciones
- Pruebas unitarias SysTest

### Parte 3 - CRM C# (30 pts)
Sistema de expedientes de supervision con multas:
- Plugin de reglas de cierre
- Plugin de solicitud de cobro (idempotente)
- Cliente Web API con paginacion, ETag y retry
- Diseno de seguridad por unidades de negocio

---

## Pruebas

### Prueba de Escritorio (Simulacion)

```bash
cd Parte3_CRM_CSharp/Tests
dotnet run --project XYZ.Expedientes.PruebaEscritorio.csproj
```

Ejecuta una simulacion del flujo de los plugins con 8 casos de prueba:
- 4 escenarios para ExpedienteReglasCierrePlugin
- 4 escenarios para ExpedienteSolicitudCobroPlugin

### Unit Tests (MSTest + Moq)

```bash
cd Parte3_CRM_CSharp/Tests
dotnet test XYZ.Expedientes.Tests.csproj
```

> Nota: Los unit tests requieren las referencias del SDK de CRM.
> Si no compila por temas del SDK, usar la prueba de escritorio.
