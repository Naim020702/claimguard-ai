# Runbook Operativo: Control de Duplicidad y Prevención de Fraude (ERR_DUPLICATE_CLAIM)

Código de Referencia: `RB-FRD-003`
Código de Error Asociado: `ERR_DUPLICATE_CLAIM`
Área Responsable: Prevención de Fraude (SIU) y Soporte Técnico Nivel 2

## Regla de Ventana de Control de 30 Días (ERR_DUPLICATE_CLAIM)

El motor de reglas dispara `ERR_DUPLICATE_CLAIM` cuando se intenta registrar un reclamo sobre un mismo `ReportedImei` o `PolicyNumber` que ya registra otro expediente activo, aprobado (`Approved`), pendiente (`Pending`) o rechazado (`Rejected`) dentro de una **ventana móvil de 30 días corridos**. El analista de Nivel 2 debe clasificar el origen de la colisión:

1. **Colisión técnica por reintento web o API B2B (Idempotencia)**: Ocurre cuando el portal de autogestión o un gateway B2B corporativo envía dos tickets con minutos u horas de diferencia para exactamente el mismo incidente físico.
2. **Reingreso posterior a un rechazo previo**: Ocurre cuando existe un reclamo `Rejected` reciente (por ejemplo, por daño estético o exclusión) y se abre un nuevo ticket alterando la descripción del síntoma dentro de los 30 días.
3. **Segundo siniestro real independiente**: Ocurre cuando un equipo reparado y entregado satisfactoriamente sufre un nuevo daño fortuito distinto dentro de los 30 días posteriores al siniestro anterior.

## Detección de Fraude e Indicadores de Alerta Roja

Antes de ejecutar cualquier desbloqueo sobre un caso `ERR_DUPLICATE_CLAIM`, Soporte Nivel 2 debe auditar las señales de riesgo antifraude:

1. **Cambio contradictorio en la declaración del incidente**: Si existe un expediente previo rechazado (`Rejected`) en los últimos 30 días sobre el mismo IMEI y el nuevo reclamo modifica sustancialmente la mecánica del daño para forzar encuadre de cobertura, **prohibido desbloquear en Nivel 2**.
2. **Múltiples aperturas multicanal**: Tres o más intentos de apertura combinando canal web, telefónico y API B2B en menos de 72 horas sobre la misma póliza corporativa o individual.
3. **Escalamiento obligatorio a Nivel 3 / Unidad Antifraude (SIU)**: Ante cualquiera de las alertas anteriores, derivar inmediatamente a **Nivel 3 - Unidad Especial de Investigación de Fraude (SIU)** congelando el expediente con nota de auditoría.

## Procedimiento de Desbloqueo Manual o Anulación de Duplicado

Según la clasificación verificada, Soporte Nivel 2 aplicará estrictamente uno de los dos flujos operativos autorizados:

1. **Cierre administrativo por duplicado técnico (Reintento Web / B2B)**: Si se comprueba que ambos reclamos refieren al mismo evento físico, mantener activo únicamente el reclamo original, anular el expediente duplicado como **Duplicado Técnico sin Penalidad** e informar al cliente o integrador B2B el número de reclamo primario válido.
2. **Flujo de desbloqueo manual por nuevo siniestro legítimo**: Solo podrá desbloquearse un reclamo dentro de la ventana de 30 días si: (a) el reclamo anterior figura cerrado con orden de reparación finalizada, (b) el centro técnico autorizado emite **Informe de Ingreso Físico** certificando un daño nuevo y distinto al anterior, y (c) se cuenta con firma digital de **Supervisor Nivel 2 o Especialista Nivel 3** registrada en `AuditLogs`.
