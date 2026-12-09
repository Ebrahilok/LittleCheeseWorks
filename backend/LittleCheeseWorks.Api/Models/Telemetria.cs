namespace LittleCheeseWorks.Api.Models;

// Tablas nuevas del robot conectado y del análisis con IA.

/// <summary>Una lectura que el robot manda a la API cada uno o dos segundos.</summary>
public class Telemetria
{
    public long Id { get; set; }
    public int RobotId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string Estado { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    /// <summary>Hacia dónde apunta el robot, en radianes.</summary>
    public double Rumbo { get; set; }
    /// <summary>Obsoleta: el robot ya no mide batería. La columna queda por compatibilidad (se puede borrar con una migración).</summary>
    public int? Bateria { get; set; }
    public double? DistanciaCm { get; set; }
    public bool ConCarga { get; set; }
    public bool Obstaculo { get; set; }

    public Robot? Robot { get; set; }
}

/// <summary>Un reporte que generó la IA a partir de las métricas de un usuario.</summary>
public class AnalisisIA
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string Modelo { get; set; } = "";
    public int Dias { get; set; }
    public bool Global { get; set; }
    public string MetricasJson { get; set; } = "{}";
    public string ResultadoJson { get; set; } = "{}";
    public int TokensEntrada { get; set; }
    public int TokensSalida { get; set; }

    public Usuario? Usuario { get; set; }
}
