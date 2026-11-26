# Seguridad CRM

## Unidades de negocio
```
Raiz
  +-- Supervision
  +-- Legal
  +-- Finanzas
```

## Matriz de privilegios

### Analista Supervision
| Entidad | Crear | Leer | Escribir | Eliminar | Asignar | Compartir |
|---------|-------|------|----------|----------|---------|-----------|
| new_expediente | BU | BU | BU | - | BU | BU |
| new_solicitudcobro | - | User | - | - | - | - |
| task | BU | BU | BU | BU | BU | BU |

### Analista Legal
| Entidad | Crear | Leer | Escribir | Eliminar | Asignar | Compartir |
|---------|-------|------|----------|----------|---------|-----------|
| new_expediente | - | Org | BU | - | - | - |
| new_solicitudcobro | - | Org | - | - | - | - |
| task | BU | Org | BU | BU | BU | BU |

### Analista Finanzas
Todo solo lectura a nivel Org, no edita nada.

## Seguridad de campo (new_montomulta)
- Habilitar seguridad de campo
- Perfil "Modificar Multa" con permisos completos
- Solo asignar a usuarios de Legal

## Equipos
Usar equipos de acceso para compartir expedientes temporalmente entre unidades. Propietarios no aplica bien porque la colaboracion es puntual.

---

# Registro de Plugins

## ExpedienteReglasCierrePlugin
| Paso | Mensaje | Entidad | Etapa | Modo | Filtro |
|------|---------|---------|-------|------|--------|
| ReglasCierre_C | Create | new_expediente | PreOperation | Sync | new_estado |
| ReglasCierre_U | Update | new_expediente | PreOperation | Sync | new_estado, new_montomulta |

**PreImage (Update):** new_estado, new_montomulta

## ExpedienteSolicitudCobroPlugin
| Paso | Mensaje | Entidad | Etapa | Modo | Filtro |
|------|---------|---------|-------|------|--------|
| SolicitudCobro | Update | new_expediente | PostOperation | Sync | new_estado |

**PreImage:** new_estado, new_montomulta

---

# Despliegue

1. **DEV:** registrar plugins, agregar a solucion no gestionada
2. **Exportar** como gestionada
3. **TEST:** importar, pruebas
4. **UAT:** importar, aprobacion
5. **PROD:** ventana de mantenimiento, backup, importar

**Reversa:** tener la version anterior lista para reimportar.
