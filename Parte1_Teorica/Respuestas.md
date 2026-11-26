# Parte 1 - Preguntas Teoricas

## P1. Extensibilidad en F&O - Chain of Command
**Respuesta: C**

La C es correcta. Con CoC se usa `[ExtensionOf(tableStr(PurchTable))]` en una clase final y se llama `next validateWrite()` para no romper la cadena. La A no sirve porque ya no se usa herencia para esto, la B (overlayering) ya esta deprecado desde hace rato, y la D con metodos estaticos no tiene sentido para CoC.

---

## P2. Plug-ins en CRM - Asignacion de campos
**Respuesta: B**

PreOperation sincrono es el unico que permite modificar el Target antes de que se guarde. Si usas PostOperation ya es muy tarde, el registro ya se guardo. Asincrono tampoco sirve porque no hay garantia de cuando se ejecuta.

---

## P3. Seguridad en CRM - Nivel de acceso
**Respuesta: D**

Clasico problema de niveles de acceso. Si tiene Leer a nivel Usuario solo ve lo suyo. Para ver los de su unidad de negocio tiene que ser Business Unit. Las otras opciones no tienen nada que ver con el problema real.

---

## P4. Seguridad en F&O - Formulario nuevo
**Respuesta: A**

El patron es: privilegio -> deber -> rol. Crear un privilegio con el menu item como punto de entrada, meterlo en un duty y agregar el duty al rol. Las otras son malas practicas o no aplican (XDS es para filtrar datos, no acceso).

---

## P5. Integraciones en F&O - Importacion masiva
**Respuesta: B**

500k lineas mensuales = DMF sin duda. OData linea por linea tardaria una eternidad, Power Automate no esta hecho para ese volumen. DMF procesa por conjuntos y corre en batch, es lo que toca usar.

---

## P6. SQL Server - Indices y funciones
**Respuesta: C**

CONVERT sobre la columna mata el indice (no es SARGable). La forma correcta:

```sql
WHERE FechaCreacion >= '2026-11-01' AND FechaCreacion < '2026-11-02'
```

Asi si usa el indice. Las otras opciones siguen teniendo el mismo problema o son parches que no resuelven nada.

---

## P7. SQL Server - Bloqueos en actualizaciones masivas
**Respuesta: D**

5 millones de filas en una transaccion = bloqueos garantizados y escalado a nivel tabla. Hay que partir en lotes (5000 mas o menos) con commits entre cada uno. NOLOCK es peligroso, timeout no resuelve nada.

---

## P8. SQL Server - Log de transacciones
**Respuesta: A**

LOG_BACKUP en log_reuse_wait_desc = no hay backups de log. En FULL el log crece hasta que lo respaldas. Programar backups cada 15-30 min y listo. SHRINKFILE sin backup no hace nada, cambiar a SIMPLE te rompe el recovery.

---

## P9. ALM y Despliegues

### F&O:
- Ramas: main (prod), develop, feature/*
- Pipeline en DevOps genera el deployable package, se sube a LCS
- DEV -> TEST (Tier 1) -> UAT (Tier 2) -> PROD con aprobaciones en cada paso
- Para reversa: mantener el package anterior en LCS listo para aplicar

### CRM:
- Solucion no gestionada en DEV, SolutionPackager para versionar en Git
- Exportar como gestionada para los otros ambientes
- Se puede usar Package Deployer si hay datos de config que mover
- Reversa: tener la version anterior de la solucion gestionada lista

Aprobaciones: PR para merges, gate manual antes de PROD.

---

## P10. Incidente Critico

### (a) Prioridad de acciones:
1. **Backup de log de CRM** - 31 horas sin backup y 380GB de log es critico, se puede llenar el disco en cualquier momento
2. **Revisar jobs failed** - para entender que esta pasando
3. **Batch de F&O** - puede esperar un poco si no esta bloqueando otras cosas

### (b) Soluciones:

**Temporal:** backup de log ya, cancelar los jobs problematicos, reiniciar el Async Service si hace falta. En F&O ver si el batch avanza o esta trabado.

**Causa probable:** algun plugin o workflow haciendo operaciones masivas sin paginar, genera timeouts, los reintentos acumulan mas jobs.

**Definitiva:** revisar el codigo, optimizar consultas, poner backups de log automaticos cada 15 min, monitorear el tamano del log.

### (c) Informe:
- Resumen ejecutivo
- Timeline del incidente
- Impacto
- Que se hizo
- Causa raiz
- Acciones correctivas
- Acciones preventivas
- Lecciones aprendidas

### (d) Para el junior:
Sentarse con el a revisar como se diagnostico: que significa LOG_BACKUP en el wait desc, como filtrar System Jobs por Failed, como saber si un batch esta trabado vs procesando lento. Que el practique con un escenario simulado.

### (e) A Microsoft:
> We are experiencing critical performance issues in our CRM on-premises environment with 18,000 system jobs stuck in Waiting status and multiple SQL timeout errors. The transaction log has grown to 380GB with no backup in 31 hours. We need urgent assistance to stabilize the system and identify the root cause of the timeout errors.
