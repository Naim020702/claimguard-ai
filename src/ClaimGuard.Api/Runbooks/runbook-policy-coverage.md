# Runbook Operativo: Vigencia de Póliza y Cobertura (ERR_POLICY_EXPIRED)

Código de Referencia: `RB-POL-002`
Códigos de Error Asociados: `ERR_POLICY_EXPIRED`, `ERR_COVERAGE_EXCLUDED`
Área Responsable: Operaciones de Garantías y Conciliación de Cobranzas

## Evaluación del Período de Gracia de 15 Días (ERR_POLICY_EXPIRED)

El error `ERR_POLICY_EXPIRED` indica que la póliza asociada se encuentra inactiva (`IsActive = false`) o que la fecha de apertura del reclamo (`CreatedAtUtc`) es posterior a la fecha de vencimiento (`ExpirationDateUtc`). El procedimiento obligatorio de Soporte Nivel 2 exige calcular la diferencia exacta en días corridos:

1. **Dentro del período de gracia comercial (1 a 15 días corridos post-vencimiento)**: Si entre `ExpirationDateUtc` y `CreatedAtUtc` transcurrieron **15 días corridos o menos**, el reclamo califica para revisión de continuidad bajo la cláusula de **Período de Gracia de Renovación**. No debe rechazarse sin antes verificar la pasarela de pagos.
2. **Fuera del período de gracia (más de 15 días corridos post-vencimiento)**: Si la diferencia entre `ExpirationDateUtc` y `CreatedAtUtc` supera los **15 días corridos**, el período de gracia está vencido de pleno derecho y no admite reactivación retroactiva desde Soporte Nivel 2.

## Validación de Pagos Pendientes en Pasarela de Cobranzas

Cuando el siniestro se encuentre dentro de la ventana de gracia de 15 días (o exista reclamo comercial del cliente alegando débito efectuado), el analista de Nivel 2 debe ejecutar este protocolo:

1. **Consulta en Pasarela de Pagos (Billing Gateway)**: Verificar transacciones asociadas al `PolicyNumber` en los últimos 20 días buscando estados `PENDING_SETTLEMENT`, `RETRYING_DEBIT` o `AUTHORIZED_UNAPPLIED` (pagos cobrados por tarjeta/débito directo aún no conciliados por el lote nocturno).
2. **Conciliación y reactivación asistida**: Si existe pago exitoso o retenido con fecha anterior al siniestro, o el titular regulariza la cuota pendiente dentro de los **15 días de gracia**, solicitar a Operaciones de Cobranzas la aplicación del lote, confirmar el paso de `IsActive = true` con nueva `ExpirationDateUtc` y rehabilitar la evaluación técnica del reclamo.
3. **Escalamiento por falla de lote bancario**: Si la pasarela reporta error de integración bancaria imputable a la compañía pese a fondos disponibles, escalar a **Nivel 3 - Integraciones Financieras y Facturación** adjuntando el identificador de transacción.

## Rechazo Automático Fuera de Plazo y Exclusiones de Cobertura

Cuando no aplique el período de gracia o el incidente corresponda a una exclusión contractual (`ERR_COVERAGE_EXCLUDED`), se procede del siguiente modo:

1. **Confirmación de rechazo automático por póliza vencida (`ERR_POLICY_EXPIRED`)**: Si transcurrieron **más de 15 días corridos** desde `ExpirationDateUtc` y no existe renovación vigente previa a la fecha del incidente, **Nivel 2 cierra el caso directamente con rechazo definitivo** (sin escalamiento a Nivel 3), notificando al titular la fecha exacta de expiración de su cobertura.
2. **Exclusión por daño estético sin falla funcional (`ERR_COVERAGE_EXCLUDED`)**: Conforme a la **Cláusula 4.2**, rayones superficiales, desgaste de pintura o abolladuras cosméticas de carcasa que no comprometan el funcionamiento electrónico ni la integridad de pantalla/sensores quedan excluidos de garantía. El rechazo se mantiene firme en **Nivel 2**, salvo que el cliente aporte informe de centro técnico oficial demostrando falla funcional interna derivada del mismo impacto.
