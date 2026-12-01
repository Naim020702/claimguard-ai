using ClaimGuard.Domain.Constants;
using ClaimGuard.Domain.Entities;
using ClaimGuard.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimGuard.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        ClaimGuardDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        bool hasExistingClaims = await dbContext.Claims.AnyAsync(cancellationToken);
        if (hasExistingClaims)
        {
            return;
        }

        List<Policy> policies = BuildPolicies();
        List<Claim> claims = BuildClaims();
        List<AuditLog> auditLogs = BuildInitialAuditLogs();

        await dbContext.Policies.AddRangeAsync(policies, cancellationToken);
        await dbContext.Claims.AddRangeAsync(claims, cancellationToken);
        await dbContext.AuditLogs.AddRangeAsync(auditLogs, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static List<Policy> BuildPolicies()
    {
        return new List<Policy>
        {
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                PolicyNumber = "POL-2026-1001",
                CustomerName = "Martín Gómez",
                DeviceModel = "Samsung Galaxy S25 Ultra 256GB",
                RegisteredImei = "351092837465001",
                StartDateUtc = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                PolicyNumber = "POL-2026-1002",
                CustomerName = "Lucía Fernández",
                DeviceModel = "Apple iPhone 16 Pro 128GB",
                RegisteredImei = "358901234567891",
                StartDateUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                PolicyNumber = "POL-2026-1003",
                CustomerName = "TecnoSur S.A.",
                DeviceModel = "Motorola Edge 50 Pro",
                RegisteredImei = "354412908765432",
                StartDateUtc = new DateTime(2025, 8, 15, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc),
                IsActive = false
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                PolicyNumber = "POL-2026-1004",
                CustomerName = "Diego Pereyra",
                DeviceModel = "Google Pixel 9 Pro 256GB",
                RegisteredImei = "357761098234510",
                StartDateUtc = new DateTime(2026, 3, 12, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 3, 12, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                PolicyNumber = "POL-2026-1005",
                CustomerName = "Valentina Rojas",
                DeviceModel = "Xiaomi 14T Pro 512GB",
                RegisteredImei = "864209112233445",
                StartDateUtc = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                IsActive = false
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                PolicyNumber = "POL-2026-1006",
                CustomerName = "Andrés Villalba",
                DeviceModel = "Apple iPhone 15 Plus 256GB",
                RegisteredImei = "359988776655443",
                StartDateUtc = new DateTime(2026, 4, 20, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 4, 20, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111107"),
                PolicyNumber = "POL-2026-1007",
                CustomerName = "Sofía Méndez",
                DeviceModel = "Samsung Galaxy Z Flip 6",
                RegisteredImei = "352233445566778",
                StartDateUtc = new DateTime(2026, 5, 5, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 5, 5, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            },
            new Policy
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111108"),
                PolicyNumber = "POL-2026-1008",
                CustomerName = "Grupo Logístico Austral",
                DeviceModel = "Zebra TC58 Enterprise Mobile",
                RegisteredImei = "356677889900112",
                StartDateUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                ExpirationDateUtc = new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                IsActive = true
            }
        };
    }

    private static List<Claim> BuildClaims()
    {
        return new List<Claim>
        {
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                ClaimNumber = "CLM-2026-0001",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                ReportedImei = "351092837465001",
                IncidentDescription = "Rotura de módulo OLED frontal por caída accidental verificada en centro técnico.",
                Status = ClaimStatus.Approved,
                ErrorCode = null,
                ErrorDetail = null,
                CreatedAtUtc = new DateTime(2026, 11, 18, 10, 15, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 11, 19, 14, 30, 0, DateTimeKind.Utc)
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                ClaimNumber = "CLM-2026-0002",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                ReportedImei = "358901234567999",
                IncidentDescription = "Equipo no enciende tras actualización de firmware y recalentamiento de placa.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.ImeiMismatch,
                ErrorDetail = "El IMEI reportado (358901234567999) no coincide con el IMEI asegurado en la póliza POL-2026-1002 (358901234567891).",
                CreatedAtUtc = new DateTime(2026, 11, 20, 9, 40, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                ClaimNumber = "CLM-2026-0003",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                ReportedImei = "354412908765432",
                IncidentDescription = "Falla súbita del puerto de carga USB-C y circuito PMIC.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.PolicyExpired,
                ErrorDetail = "La póliza POL-2026-1003 expiró el 2026-08-15T00:00:00Z antes de la fecha de apertura del reclamo.",
                CreatedAtUtc = new DateTime(2026, 11, 21, 11, 20, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
                ClaimNumber = "CLM-2026-0004",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                ReportedImei = "351092837465001",
                IncidentDescription = "Reingreso web de siniestro por rotura de pantalla ya gestionado en orden previa.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.DuplicateClaim,
                ErrorDetail = "Existe un reclamo activo/aprobado (CLM-2026-0001) para el mismo IMEI dentro de la ventana de control de 30 días.",
                CreatedAtUtc = new DateTime(2026, 11, 22, 16, 5, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222205"),
                ClaimNumber = "CLM-2026-0005",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                ReportedImei = "359988776655443",
                IncidentDescription = "Degradación prematura de batería bajo el 72% de capacidad nominal dentro de garantía.",
                Status = ClaimStatus.Approved,
                ErrorCode = null,
                ErrorDetail = null,
                CreatedAtUtc = new DateTime(2026, 11, 23, 8, 50, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc)
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222206"),
                ClaimNumber = "CLM-2026-0006",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111107"),
                ReportedImei = "352233445566778",
                IncidentDescription = "Línea de píxeles muertos en bisagra plegable pendiente de peritaje físico.",
                Status = ClaimStatus.Pending,
                ErrorCode = null,
                ErrorDetail = null,
                CreatedAtUtc = new DateTime(2026, 11, 24, 15, 10, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222207"),
                ClaimNumber = "CLM-2026-0007",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                ReportedImei = "357761098000000",
                IncidentDescription = "Fallo de cámara teleobjetivo tras impacto lateral.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.ImeiMismatch,
                ErrorDetail = "Discrepancia en validación de serie/IMEI: recibido 357761098000000, esperado 357761098234510 en POL-2026-1004.",
                CreatedAtUtc = new DateTime(2026, 11, 25, 13, 25, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222208"),
                ClaimNumber = "CLM-2026-0008",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111108"),
                ReportedImei = "356677889900112",
                IncidentDescription = "Rayones superficiales en carcasa trasera sin daño operativo del lector láser.",
                Status = ClaimStatus.Rejected,
                ErrorCode = ClaimErrorCodes.CoverageExcluded,
                ErrorDetail = "Rechazado por cláusula 4.2: daños estéticos sin afectación funcional del terminal.",
                CreatedAtUtc = new DateTime(2026, 11, 26, 10, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 11, 26, 17, 45, 0, DateTimeKind.Utc)
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222209"),
                ClaimNumber = "CLM-2026-0009",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                ReportedImei = "864209112233445",
                IncidentDescription = "Cortocircuito en módulo Wi-Fi/Bluetooth tras baja de tensión.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.PolicyExpired,
                ErrorDetail = "Cobertura inactiva: la póliza POL-2026-1005 finalizó vigencia el 2026-09-01T00:00:00Z.",
                CreatedAtUtc = new DateTime(2026, 11, 27, 18, 30, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            },
            new Claim
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222210"),
                ClaimNumber = "CLM-2026-0010",
                PolicyId = Guid.Parse("11111111-1111-1111-1111-111111111108"),
                ReportedImei = "356677889900112",
                IncidentDescription = "Segundo ticket enviado por API B2B para el mismo incidente del colector Zebra TC58.",
                Status = ClaimStatus.ErrorValidation,
                ErrorCode = ClaimErrorCodes.DuplicateClaim,
                ErrorDetail = "Colisión de idempotencia B2B: reclamo duplicado respecto a CLM-2026-0008 para póliza POL-2026-1008.",
                CreatedAtUtc = new DateTime(2026, 11, 28, 9, 15, 0, DateTimeKind.Utc),
                UpdatedAtUtc = null
            }
        };
    }

    private static List<AuditLog> BuildInitialAuditLogs()
    {
        return new List<AuditLog>
        {
            new AuditLog
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
                ClaimId = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                Action = "CLAIM_INGESTION_VALIDATION_FAILED",
                PerformedBy = "ingestion-worker",
                Details = "Automated validation flagged ERR_IMEI_MISMATCH on CLM-2026-0002.",
                TimestampUtc = new DateTime(2026, 11, 20, 9, 40, 5, DateTimeKind.Utc)
            },
            new AuditLog
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333302"),
                ClaimId = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                Action = "CLAIM_INGESTION_VALIDATION_FAILED",
                PerformedBy = "ingestion-worker",
                Details = "Automated validation flagged ERR_POLICY_EXPIRED on CLM-2026-0003.",
                TimestampUtc = new DateTime(2026, 11, 21, 11, 20, 4, DateTimeKind.Utc)
            },
            new AuditLog
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333303"),
                ClaimId = Guid.Parse("22222222-2222-2222-2222-222222222210"),
                Action = "CLAIM_INGESTION_VALIDATION_FAILED",
                PerformedBy = "b2b-gateway",
                Details = "Automated validation flagged ERR_DUPLICATE_CLAIM on CLM-2026-0010.",
                TimestampUtc = new DateTime(2026, 11, 28, 9, 15, 2, DateTimeKind.Utc)
            }
        };
    }
}
