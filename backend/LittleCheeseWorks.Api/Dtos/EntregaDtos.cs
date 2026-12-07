using System.ComponentModel.DataAnnotations;

namespace LittleCheeseWorks.Api.Dtos;

// ---------- Entregas (semana 4) ----------
// Las coordenadas del destino se miden desde la esquina del cuarto, igual que los puntos.
public class EntregaCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Hay que indicar el cuarto.")]
    public int CuartoId { get; set; }

    /// <summary>Robot que hace la entrega. Si no se manda se usa el robot 1.</summary>
    public int? RobotId { get; set; }

    /// <summary>Punto guardado al que va, si el destino es uno de ellos.</summary>
    public int? PuntoId { get; set; }

    [Range(0, 999.99)] public decimal DestinoX { get; set; }
    [Range(0, 999.99)] public decimal DestinoY { get; set; }
}

public class EntregaEstadoDto
{
    [Required(ErrorMessage = "El estado es obligatorio.")]
    public string Estado { get; set; } = "";
}

public class ObjetoCrearDto
{
    [Range(-999.99, 999.99)] public decimal X { get; set; }
    [Range(-999.99, 999.99)] public decimal Y { get; set; }
    [Range(0.01, 99.99)] public decimal Ancho { get; set; } = 0.3m;
    [Range(0.01, 99.99)] public decimal Alto { get; set; } = 0.3m;
}

public record ObjetoDto(int Id, decimal X, decimal Y, decimal Ancho, decimal Alto, DateTime FechaDeteccion);

/// <summary>Una fila del historial.</summary>
public record EntregaDto(int Id, int RobotId, string Robot, int? PuntoId, string? Punto,
    decimal DestinoX, decimal DestinoY, string Estado, DateTime FechaInicio, DateTime? FechaFin,
    int? DuracionSegundos, int TotalObjetos, int TotalAlertas);

/// <summary>Detalle de una entrega con lo que pasó en el camino.</summary>
public record EntregaDetalleDto(EntregaDto Entrega, List<ObjetoDto> Objetos, List<AlertaDto> Alertas);

/// <summary>Resumen para la parte de arriba del historial.</summary>
public record ResumenEntregasDto(int Total, int Entregadas, int Canceladas, int Fallidas, int EnRuta,
    double? PromedioSegundos);

// ---------- Alertas (semana 4) ----------
public class AlertaCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "La alerta tiene que pertenecer a una entrega.")]
    public int EntregaId { get; set; }

    [Required(ErrorMessage = "El código de la alerta es obligatorio.")]
    [StringLength(40)]
    public string Codigo { get; set; } = "";

    [StringLength(200)]
    public string? Descripcion { get; set; }
}

public record AlertaDto(int Id, int RobotId, int? EntregaId, string Codigo, string Descripcion,
    DateTime Fecha, bool Atendida);
