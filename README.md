# Prueba Tecnica - Dynamics CRM y F&O

**Candidato:** Gabriel Pichardo
**Fecha:** Noviembre 2026

## Estructura

```
├── Parte1_Teorica/
│   └── Respuestas.md          # Preguntas P1-P10
│
├── Parte2_FO_XPlusPlus/
│   ├── 01_ListaObjetos.md     # Inventario AOT
│   ├── 02_ValidacionCoC.xpp   # Chain of Command
│   ├── 03_BatchSysOperation.xpp
│   ├── 04_PruebasUnitarias.xpp
│   └── 05_DataEntity_Seguridad.md
│
└── Parte3_CRM_CSharp/
    ├── ExpedienteReglasCierrePlugin.cs
    ├── ExpedienteSolicitudCobroPlugin.cs
    ├── SolicitudCobroClient.cs
    └── Seguridad_Registro.md
```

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
