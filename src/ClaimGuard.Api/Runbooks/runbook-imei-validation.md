# Runbook Operativo: Validación de Identidad de Equipo (ERR_IMEI_MISMATCH)

Código de Referencia: `RB-IMEI-001`
Código de Error Asociado: `ERR_IMEI_MISMATCH`
Área Responsable: Ingeniería de Soporte Técnico Nivel 2 - Garantías y Dispositivos

## Diagnóstico Técnico de Discrepancia IMEI (ERR_IMEI_MISMATCH)

El código `ERR_IMEI_MISMATCH` se dispara automáticamente durante la ingesta cuando el identificador `ReportedImei` declarado en el reclamo difiere del `RegisteredImei` almacenado en la póliza activa. Antes de rechazar el caso, el analista de Nivel 2 debe ejecutar las siguientes validaciones técnicas:

1. **Validación de formato de 15 dígitos y dígito verificador Luhn**: Confirmar que tanto el IMEI reportado como el registrado posean exactamente **15 dígitos numéricos** estándar GSMA y superen el cálculo de suma de verificación Luhn. Si el IMEI ingresado tiene 14 o 16 caracteres, o letras intercaladas, solicitar al cliente captura de pantalla marcando `*#06#` en el equipo o foto legible de la bandeja SIM / grabado láser del chasis.
2. **Verificación de terminales Dual-SIM / eSIM**: En dispositivos de gama alta (Apple iPhone, Samsung Galaxy S/Z, Google Pixel), comprobar si el `ReportedImei` corresponde al **IMEI2 (eSIM secundario)** del mismo equipo asegurado cuyo **IMEI1** figura como `RegisteredImei`. Si ambos IMEIs pertenecen a la misma placa base según la etiqueta original de fábrica, la discrepancia se clasifica como **falso positivo Dual-SIM**.
3. **Comparación del código TAC (primeros 8 dígitos)**: Los primeros 8 dígitos del IMEI identifican fabricante y modelo exacto. Si el TAC del `ReportedImei` corresponde a un modelo o marca distinta al asegurado en la póliza, se bloquea cualquier excepción automática.

## Verificación de Factura de Compra y Reemplazos Previos

Para autorizar la continuidad de un reclamo bloqueado por `ERR_IMEI_MISMATCH`, el especialista debe exigir y auditar la documentación probatoria oficial:

1. **Factura fiscal original de compra**: Solicitar comprobante fiscal emitido por comercializador autorizado donde figuren explícitamente razón social o nombre del titular, fecha de adquisición previa o coincidente con el alta de póliza, modelo del equipo y número de serie/IMEI de 15 dígitos.
2. **Acta de cambio por garantía oficial (RMA previo)**: Si el titular recibió una unidad de reemplazo en un servicio técnico oficial del fabricante (Apple Care, Samsung Service, Motorola) con posterioridad a la emisión de la póliza y omitió declarar el nuevo IMEI, debe adjuntar la **Orden de Trabajo / Acta de Sustitución Oficial** donde consten el IMEI saliente (`RegisteredImei`) y el IMEI entrante (`ReportedImei`).
3. **Endoso correctivo en Nivel 2**: Solo cuando exista error tipográfico de un único dígito respaldado por factura fiscal original, o comprobante oficial de RMA, Soporte Nivel 2 está facultado para emitir endoso de actualización de IMEI en póliza y reprocesar el reclamo.

## Escalamiento a Nivel 3 y Prevención de Sustitución Indebida

El caso NO debe ser resuelto en Nivel 2 y requiere derivación obligatoria cuando se cumpla cualquiera de estas condiciones:

1. **Escalamiento a Soporte Nivel 3 (Ingeniería de Registro y Riesgo Técnico)**: Escalar a **Nivel 3** cuando el cliente presente acta de reemplazo de operador extranjero, discrepancia de TAC con cambio de variante de hardware, o bloqueo en base GSMA / lista negativa de portabilidad.
2. **Rechazo o derivación antifraude**: Si el titular no presenta factura fiscal válida en un plazo de **5 días hábiles** o el IMEI reportado pertenece a otro dispositivo sin vínculo documental con la póliza asegurada, mantener el reclamo bloqueado y cerrar por **Incumplimiento de Identidad de Riesgo Asegurado**, dejando constancia detallada en `AuditLogs`.
