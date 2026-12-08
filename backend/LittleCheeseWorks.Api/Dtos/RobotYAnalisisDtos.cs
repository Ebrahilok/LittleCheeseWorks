using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace LittleCheeseWorks.Api.Dtos;

// ---------- Robots (RF-13: el administrador registra y edita robots) ----------
public class RobotGuardarDto
{
    [Required(ErrorMessage = "El nombre del robot es obligatorio.")]
    [StringLength(80, MinimumLength = 2)]
    public string Nombre { get; set; } = "";

    [StringLength(20)] public string? Version { get; set; }
    [StringLength(45)] public string? DireccionIp { get; set; }
    public bool Activo { get; set; } = true;
}

/// <summary>Un robot con su última lectura. EnLinea es true si mandó algo en los últimos 10 segundos.</summary>
public record RobotDto(int Id, string Nombre, string? Version, string? DireccionIp, bool Activo,
    bool TieneClave, string? ClavePista, bool EnLinea, DateTime? UltimaConexion, TelemetriaDto? Ultima);

/// <summary>La clave completa solo se ve en esta respuesta; la API guarda únicamente su hash.</summary>
public record RobotClaveDto(int RobotId, string Clave, string Aviso);

// ---------- Lo que manda el robot (encabezado X-Robot-Key) ----------
public class TelemetriaEntradaDto
{
    /// <summary>Mismo nombre de estado que usa el protocolo con la app (LISTO, EN_RUTA, PARO...).</summary>
    [Required, StringLength(20)] public string Estado { get; set; } = "";
    [Range(-100.0, 100.0)] public double X { get; set; }
    [Range(-100.0, 100.0)] public double Y { get; set; }
    [Range(-10.0, 10.0)] public double Rumbo { get; set; }
    /// <summary>0 a 100. Sin divisor de voltaje el robot no la manda.</summary>
    [Range(0, 100)] public int? Bateria { get; set; }
    [Range(-1.0, 500.0)] public double? DistanciaCm { get; set; }
    public bool ConCarga { get; set; }
    public bool Obstaculo { get; set; }
    [StringLength(20)] public string? Version { get; set; }
}

public record TelemetriaDto(int RobotId, DateTime Fecha, string Estado, double X, double Y, double Rumbo,
    int? Bateria, double? DistanciaCm, bool ConCarga, bool Obstaculo);

public class EventoRobotDto
{
    [Required(ErrorMessage = "El código del evento es obligatorio.")]
    [StringLength(40)] public string Codigo { get; set; } = "";
    [StringLength(200)] public string? Descripcion { get; set; }
}

/// <summary>Respuesta al robot: si la alerta se guardó y en qué entrega.</summary>
public record EventoRobotRespuestaDto(bool Guardada, int? AlertaId, int? EntregaId, string Motivo);

// ---------- Administración de usuarios (RF-13) ----------
public record UsuarioAdminDto(int Id, string Nombre, string Email, string Rol, bool Activo,
    DateTime FechaCreacion, int TotalEntregas);

public class CambiarRolDto
{
    [Required] public string Rol { get; set; } = "";
}

public class CambiarActivoDto
{
    public bool Activo { get; set; }
}

// ---------- Métricas (lo que se calcula sin IA) ----------
public record MetricasDto(
    PeriodoDto Periodo,
    TotalesDto Totales,
    DuracionDto? Duracion,
    List<ConteoHoraDto> PorHora,
    List<ConteoDiaSemanaDto> PorDiaSemana,
    List<ConteoFechaDto> PorFecha,
    List<DestinoMetricaDto> Destinos,
    List<AlertaMetricaDto> Alertas,
    List<ZonaProblemaDto> ZonasProblema,
    TelemetriaMetricaDto? Telemetria);

public record PeriodoDto(DateTime Desde, DateTime Hasta, int Dias, bool Global, bool IncluyeDemo);

/// <summary>TasaExito = entregadas / (entregadas + canceladas + fallidas), de 0 a 1.</summary>
public record TotalesDto(int Total, int Entregadas, int Canceladas, int Fallidas, int EnRuta,
    double? TasaExito, int Demo, int ObjetosDetectados);

public record DuracionDto(double PromedioSeg, double MedianaSeg, double P90Seg, double MinSeg, double MaxSeg);

public record ConteoHoraDto(int Hora, int Total, int Entregadas, int Fallidas);
public record ConteoDiaSemanaDto(int Dia, string Nombre, int Total, int Entregadas);
public record ConteoFechaDto(DateOnly Fecha, int Total, int Entregadas, int Canceladas, int Fallidas);

public record DestinoMetricaDto(string Nombre, decimal X, decimal Y, int Total, int Entregadas,
    double? TasaExito, double? PromedioSeg);

public record AlertaMetricaDto(string Codigo, int Total, int Pendientes);

/// <summary>Celda de 0.5 x 0.5 m donde terminaron mal varias entregas.</summary>
public record ZonaProblemaDto(decimal X, decimal Y, int Total, int Problemas, double TasaProblema);

public record TelemetriaMetricaDto(int Muestras, double DistanciaRecorridaM, double MinutosEnMovimiento,
    int VecesConObstaculo, int? BateriaMin, int? BateriaMax, Dictionary<string, int> MuestrasPorEstado);

// ---------- Análisis con IA ----------
public record AnalisisIADto(int Id, DateTime Fecha, string Modelo, int Dias, bool Global,
    JsonElement Resultado, MetricasDto? Metricas, int TokensEntrada, int TokensSalida);

public record DatosDemoDto(int EntregasCreadas, int AlertasCreadas, int ObjetosCreados, string Aviso);
