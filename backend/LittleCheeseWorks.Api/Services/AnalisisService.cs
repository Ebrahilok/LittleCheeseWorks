using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;

namespace LittleCheeseWorks.Api.Services;

public interface IAnalisisService
{
    Task<MetricasDto> MetricasAsync(int usuarioId, int dias, bool global, bool incluirDemo);
    Task<AnalisisIADto> GenerarIAAsync(int usuarioId, int dias, bool global, bool incluirDemo);
    Task<AnalisisIADto?> UltimoAsync(int usuarioId);
    Task<List<AnalisisIADto>> HistorialAsync(int usuarioId, int limite);
    Task<DatosDemoDto> CrearDemoAsync(int usuarioId, int dias, int? semilla);
    Task<int> BorrarDemoAsync(int usuarioId);
}

/// <summary>Cliente de Claude ya configurado. Es null si no hay clave (la API sigue funcionando sin IA).</summary>
public record ClienteIA(AnthropicClient? Cliente, string Modelo);

public class AnalisisService(IAnalisisRepository repo, IRobotRepository robots, ClienteIA ia,
    ILogger<AnalisisService> logger) : IAnalisisService
{
    // Culiacán: las horas del día se agrupan en hora local, no en UTC
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mazatlan");
    private static readonly string[] NombresDia = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];
    private const decimal Celda = 0.5m;          // tamaño de cada zona del mapa de problemas (m)
    private const int MinimoEntregasIA = 3;

    // ─────────────────────────── Métricas ───────────────────────────
    public async Task<MetricasDto> MetricasAsync(int usuarioId, int dias, bool global, bool incluirDemo)
    {
        dias = Math.Clamp(dias, 1, 365);
        var hasta = DateTime.UtcNow;
        var desde = hasta.AddDays(-dias);
        int? filtro = global ? null : usuarioId;

        var entregas = await repo.EntregasAsync(filtro, desde, incluirDemo);
        var alertas = await repo.AlertasAsync(filtro, desde, incluirDemo);

        var cerradas = entregas.Where(e => e.Estado is EstadosEntrega.Entregada or EstadosEntrega.Cancelada or EstadosEntrega.Fallida).ToList();
        int entregadas = entregas.Count(e => e.Estado == EstadosEntrega.Entregada);
        var totales = new TotalesDto(
            entregas.Count, entregadas,
            entregas.Count(e => e.Estado == EstadosEntrega.Cancelada),
            entregas.Count(e => e.Estado == EstadosEntrega.Fallida),
            entregas.Count(e => e.Estado is EstadosEntrega.EnRuta or EstadosEntrega.Pendiente),
            cerradas.Count == 0 ? null : Math.Round((double)entregadas / cerradas.Count, 3),
            entregas.Count(e => e.EsDemo),
            entregas.Sum(e => e.Objetos.Count));

        var duraciones = entregas.Where(e => e.Estado == EstadosEntrega.Entregada && e.FechaFin != null)
            .Select(Segundos).OrderBy(s => s).ToList();
        DuracionDto? duracion = duraciones.Count == 0 ? null : new DuracionDto(
            Math.Round(duraciones.Average(), 1), Percentil(duraciones, 0.5), Percentil(duraciones, 0.9),
            duraciones[0], duraciones[^1]);

        var porHora = Enumerable.Range(0, 24).Select(h =>
        {
            var g = entregas.Where(e => Local(e.FechaInicio).Hour == h).ToList();
            return new ConteoHoraDto(h, g.Count, g.Count(e => e.Estado == EstadosEntrega.Entregada),
                g.Count(e => e.Estado == EstadosEntrega.Fallida));
        }).ToList();

        var porDia = Enumerable.Range(0, 7).Select(d =>
        {
            var g = entregas.Where(e => (int)Local(e.FechaInicio).DayOfWeek == d).ToList();
            return new ConteoDiaSemanaDto(d, NombresDia[d], g.Count, g.Count(e => e.Estado == EstadosEntrega.Entregada));
        }).ToList();

        var porFecha = entregas.GroupBy(e => DateOnly.FromDateTime(Local(e.FechaInicio)))
            .OrderBy(g => g.Key)
            .Select(g => new ConteoFechaDto(g.Key, g.Count(),
                g.Count(e => e.Estado == EstadosEntrega.Entregada),
                g.Count(e => e.Estado == EstadosEntrega.Cancelada),
                g.Count(e => e.Estado == EstadosEntrega.Fallida)))
            .ToList();

        // Destinos: por punto guardado o, si no tiene, por la coordenada redondeada a 10 cm
        var destinos = entregas
            .GroupBy(e => e.Punto?.Nombre ?? $"({Math.Round(e.DestinoX, 1)}, {Math.Round(e.DestinoY, 1)})")
            .Select(g =>
            {
                var c = g.Where(e => e.Estado != EstadosEntrega.EnRuta && e.Estado != EstadosEntrega.Pendiente).ToList();
                int ok = g.Count(e => e.Estado == EstadosEntrega.Entregada);
                var dur = g.Where(e => e.Estado == EstadosEntrega.Entregada && e.FechaFin != null).Select(Segundos).ToList();
                return new DestinoMetricaDto(g.Key, Math.Round(g.Average(e => e.DestinoX), 2), Math.Round(g.Average(e => e.DestinoY), 2),
                    g.Count(), ok, c.Count == 0 ? null : Math.Round((double)ok / c.Count, 3),
                    dur.Count == 0 ? null : Math.Round(dur.Average(), 1));
            })
            .OrderByDescending(d => d.Total).Take(12).ToList();

        var porCodigo = alertas.GroupBy(a => a.Codigo)
            .Select(g => new AlertaMetricaDto(g.Key, g.Count(), g.Count(a => !a.Atendida)))
            .OrderByDescending(a => a.Total).ToList();

        // Zonas del cuarto donde más entregas terminan mal (fallidas, canceladas o con alertas)
        var conAlerta = alertas.Where(a => a.EntregaId != null).Select(a => a.EntregaId!.Value).ToHashSet();
        var zonas = cerradas
            .GroupBy(e => (X: Math.Floor(e.DestinoX / Celda) * Celda, Y: Math.Floor(e.DestinoY / Celda) * Celda))
            .Select(g =>
            {
                int malas = g.Count(e => e.Estado != EstadosEntrega.Entregada || conAlerta.Contains(e.Id));
                return new ZonaProblemaDto(g.Key.X + Celda / 2, g.Key.Y + Celda / 2, g.Count(), malas,
                    Math.Round((double)malas / g.Count(), 3));
            })
            .Where(z => z.Problemas > 0)
            .OrderByDescending(z => z.Problemas).ThenByDescending(z => z.TasaProblema)
            .Take(8).ToList();

        var telemetria = await MetricasTelemetriaAsync(entregas, global, desde);

        return new MetricasDto(new PeriodoDto(desde, hasta, dias, global, incluirDemo), totales, duracion,
            porHora, porDia, porFecha, destinos, porCodigo, zonas, telemetria);
    }

    // De la telemetría real del robot: distancia recorrida, tiempo en movimiento, obstáculos y batería
    private async Task<TelemetriaMetricaDto?> MetricasTelemetriaAsync(List<Entrega> entregas, bool global, DateTime desde)
    {
        // Los robots se comparten: si el usuario no ha hecho entregas reales, se usan los robots con clave
        var ids = global ? [] : entregas.Where(e => !e.EsDemo).Select(e => e.RobotId).Distinct().ToList();
        if (ids.Count == 0)
            ids = (await robots.ListarAsync(false)).Where(r => global || r.ClaveHash != null).Select(r => r.Id).ToList();
        if (ids.Count == 0) return null;
        var lecturas = await robots.TelemetriaDeRobotsAsync(ids, desde);
        if (lecturas.Count == 0) return null;

        double distancia = 0, segMovimiento = 0;
        int obstaculos = 0;
        foreach (var grupo in lecturas.GroupBy(t => t.RobotId))
        {
            Telemetria? antes = null;
            foreach (var t in grupo)
            {
                if (antes != null)
                {
                    var dt = (t.Fecha - antes.Fecha).TotalSeconds;
                    var paso = Math.Sqrt(Math.Pow(t.X - antes.X, 2) + Math.Pow(t.Y - antes.Y, 2));
                    // Saltos grandes = el robot se recalibró o se reinició, no cuentan como recorrido
                    if (dt is > 0 and < 10 && paso < 1.0) distancia += paso;
                    if (dt is > 0 and < 10 && (antes.Estado is "EN_RUTA" or "REGRESANDO")) segMovimiento += dt;
                    if (t.Obstaculo && !antes.Obstaculo) obstaculos++;
                }
                antes = t;
            }
        }
        var baterias = lecturas.Where(t => t.Bateria != null).Select(t => t.Bateria!.Value).ToList();
        return new TelemetriaMetricaDto(lecturas.Count, Math.Round(distancia, 2), Math.Round(segMovimiento / 60, 1),
            obstaculos, baterias.Count == 0 ? null : baterias.Min(), baterias.Count == 0 ? null : baterias.Max(),
            lecturas.GroupBy(t => t.Estado).ToDictionary(g => g.Key, g => g.Count()));
    }

    // ─────────────────────────── Análisis con IA ───────────────────────────
    private const string Instrucciones = """
        Eres el analista de datos de "El Pequeño Queso Trabaja", un robot pequeño que lleva objetos
        ligeros desde una base hasta un punto de un cuarto (proyecto escolar de la Universidad
        Autónoma de Occidente, en Culiacán). Recibes métricas en JSON calculadas por la API a partir
        del historial de entregas, las alertas del robot y su telemetría.

        Escribe en español neutro y claro, para el público de una feria escolar: frases cortas,
        sin modismos y explicando con palabras sencillas cualquier término técnico. Usa solo los
        números del JSON; no inventes datos. Cuando cites un número, di de dónde sale
        (por ejemplo: "12 de 15 entregas al punto Cocina terminaron bien").

        Busca patrones que sirvan para mejorar el robot o su uso: horas o destinos con más fallas,
        zonas del cuarto problemáticas, alertas que se repiten, tiempos de viaje que cambian mucho,
        uso de batería. Las recomendaciones deben ser acciones concretas que el equipo pueda hacer
        (mover un punto, calibrar el giro, cambiar las pilas, etc.).

        Si "Totales.Demo" es mayor que 0, parte de los datos son de demostración (generados para
        probar el sistema) y debes decirlo en "calidadDatos". Si hay pocos datos, dilo también y
        baja la seguridad de tus conclusiones.
        """;

    // Forma exacta de la respuesta (salida estructurada): la app y el tablero la leen directo
    private static readonly Dictionary<string, JsonElement> Esquema = Json(new
    {
        type = "object",
        additionalProperties = false,
        required = new[] { "titular", "resumen", "hallazgos", "recomendaciones", "alertasClave", "calidadDatos", "datoCurioso" },
        properties = new
        {
            titular = new { type = "string", description = "Una línea llamativa para la pantalla de la feria (máximo 90 caracteres)." },
            resumen = new { type = "string", description = "Dos a cuatro oraciones con lo más importante." },
            hallazgos = new
            {
                type = "array",
                description = "Tres a cinco patrones encontrados en los datos.",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    required = new[] { "titulo", "detalle", "evidencia", "tipo" },
                    properties = new
                    {
                        titulo = new { type = "string" },
                        detalle = new { type = "string" },
                        evidencia = new { type = "string", description = "Los números del JSON que lo respaldan." },
                        tipo = new { type = "string", @enum = new[] { "positivo", "problema", "neutral" } },
                    },
                },
            },
            recomendaciones = new
            {
                type = "array",
                description = "Dos a cuatro acciones concretas, de la más a la menos importante.",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    required = new[] { "accion", "motivo", "prioridad" },
                    properties = new
                    {
                        accion = new { type = "string" },
                        motivo = new { type = "string" },
                        prioridad = new { type = "string", @enum = new[] { "alta", "media", "baja" } },
                    },
                },
            },
            alertasClave = new { type = "array", items = new { type = "string" }, description = "Problemas que conviene revisar pronto; vacío si no hay." },
            calidadDatos = new { type = "string", description = "Cuántos datos hubo, si son reales o de demostración y qué tan confiables son las conclusiones." },
            datoCurioso = new { type = "string", description = "Un dato interesante para contarle al público de la feria." },
        },
    });

    public async Task<AnalisisIADto> GenerarIAAsync(int usuarioId, int dias, bool global, bool incluirDemo)
    {
        if (ia.Cliente is null)
            throw new ReglaNegocioException(503,
                "El análisis con IA no está configurado. En la computadora de la API ejecuta: " +
                "dotnet user-secrets set \"Anthropic:ApiKey\" \"<tu clave>\" y reinicia la API.");

        var metricas = await MetricasAsync(usuarioId, dias, global, incluirDemo);
        if (metricas.Totales.Total < MinimoEntregasIA)
            throw ReglaNegocioException.Invalido(
                $"Se necesitan por lo menos {MinimoEntregasIA} entregas en el periodo para analizar (hay {metricas.Totales.Total}).");

        var metricasJson = JsonSerializer.Serialize(metricas, JsonSerializerOptions.Web);
        BetaMessage respuesta;
        try
        {
            respuesta = await ia.Cliente.Beta.Messages.Create(new MessageCreateParams
            {
                Model = ia.Modelo,
                MaxTokens = 16000,
                System = Instrucciones,
                Messages = [new BetaUserMessageParam { Content = $"Métricas de los últimos {metricas.Periodo.Dias} días:\n{metricasJson}" }],
                OutputConfig = new BetaOutputConfig
                {
                    Effort = Effort.Medium,
                    Format = new BetaJsonOutputFormat { Schema = Esquema },
                },
                // Si un filtro de seguridad rechaza la petición, la API la reintenta con otro modelo
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
            });
        }
        catch (AnthropicApiException ex)
        {
            logger.LogError(ex, "Falló la llamada a Claude");
            throw new ReglaNegocioException(502, "El servicio de IA no respondió bien. Intenta otra vez en un momento.");
        }

        if (respuesta.StopReason == BetaStopReason.Refusal)
            throw new ReglaNegocioException(502, "La IA no quiso generar este análisis. Intenta con otro periodo.");
        if (respuesta.StopReason == BetaStopReason.MaxTokens)
            throw new ReglaNegocioException(502, "La respuesta de la IA quedó incompleta. Intenta otra vez.");

        var texto = string.Concat(respuesta.Content.Select(b => b.Value).OfType<BetaTextBlock>().Select(t => t.Text));
        JsonElement resultado;
        try { resultado = JsonDocument.Parse(texto).RootElement.Clone(); }
        catch (JsonException)
        {
            logger.LogError("La IA regresó algo que no es JSON: {Texto}", texto);
            throw new ReglaNegocioException(502, "La IA regresó una respuesta con formato incorrecto.");
        }

        var guardado = new AnalisisIA
        {
            UsuarioId = usuarioId,
            Fecha = DateTime.UtcNow,
            Modelo = NombreModelo(respuesta.Model.Raw()) ?? ia.Modelo,
            Dias = metricas.Periodo.Dias,
            Global = global,
            MetricasJson = metricasJson,
            ResultadoJson = resultado.GetRawText(),
            TokensEntrada = (int)respuesta.Usage.InputTokens,
            TokensSalida = (int)respuesta.Usage.OutputTokens,
        };
        await repo.AgregarAnalisisAsync(guardado);
        return ADto(guardado, metricas);
    }

    public async Task<AnalisisIADto?> UltimoAsync(int usuarioId)
    {
        var a = await repo.UltimoAnalisisAsync(usuarioId);
        return a is null ? null : ADto(a, JsonSerializer.Deserialize<MetricasDto>(a.MetricasJson, JsonSerializerOptions.Web));
    }

    public async Task<List<AnalisisIADto>> HistorialAsync(int usuarioId, int limite) =>
        (await repo.AnalisisAsync(usuarioId, Math.Clamp(limite, 1, 50))).Select(a => ADto(a, null)).ToList();

    // ─────────────────────────── Datos de demostración ───────────────────────────
    // Para la feria: genera viajes con patrones parecidos a los reales (más uso a media mañana
    // y en la tarde, una zona con obstáculos, pilas que se gastan al final del día) para que el
    // análisis tenga algo que encontrar. Todo queda marcado con EsDemo y se borra con un botón.
    public async Task<DatosDemoDto> CrearDemoAsync(int usuarioId, int dias, int? semilla)
    {
        dias = Math.Clamp(dias, 1, 60);
        var cuarto = await repo.PrimerCuartoAsync(usuarioId)
                     ?? throw ReglaNegocioException.Invalido("Primero crea un cuarto: los datos de demostración usan sus medidas y sus puntos.");
        var puntos = await repo.PuntosAsync(cuarto.Id);
        var rnd = semilla is int s ? new Random(s) : new Random();
        decimal ancho = cuarto.AnchoM, largo = cuarto.LargoM;

        // Destinos: los puntos guardados o, si no hay, cuatro lugares inventados dentro del cuarto
        var destinos = puntos.Count > 0
            ? puntos.Select(p => (Id: (int?)p.Id, p.X, p.Y)).ToList()
            : [(null, ancho * 0.8m, largo * 0.8m), (null, ancho * 0.2m, largo * 0.85m),
               (null, ancho * 0.85m, largo * 0.25m), (null, ancho * 0.5m, largo * 0.5m)];
        // La zona difícil (obstáculos) es el destino más lejano de la base
        var dificil = destinos.OrderByDescending(d => Dist(d.X, d.Y, cuarto.BaseX, cuarto.BaseY)).First();

        var entregas = new List<Entrega>();
        var alertas = new List<Alerta>();
        int[] horasPico = [9, 10, 11, 12, 13, 16, 17, 18, 19];
        var hoyLocal = Local(DateTime.UtcNow).Date;

        for (int d = dias; d >= 1; d--)
        {
            var dia = hoyLocal.AddDays(-d);
            int viajes = dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? rnd.Next(1, 5) : rnd.Next(4, 11);
            for (int v = 0; v < viajes; v++)
            {
                int hora = rnd.NextDouble() < 0.8 ? horasPico[rnd.Next(horasPico.Length)] : rnd.Next(8, 22);
                var inicioLocal = dia.AddHours(hora).AddMinutes(rnd.Next(60)).AddSeconds(rnd.Next(60));
                var inicio = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(inicioLocal, DateTimeKind.Unspecified), Zona);
                var destino = destinos[rnd.Next(destinos.Count)];
                bool esDificil = destino == dificil;
                bool tarde = hora >= 18;          // al final del día las pilas ya van bajas

                double pFalla = esDificil ? 0.22 : 0.05, pCancel = 0.06 + (tarde ? 0.04 : 0);
                double r = rnd.NextDouble();
                string estado = r < pFalla ? EstadosEntrega.Fallida
                    : r < pFalla + pCancel ? EstadosEntrega.Cancelada
                    : EstadosEntrega.Entregada;

                // A ~0.15 m/s más tiempo de giro; en la zona difícil tarda más por los obstáculos
                double metros = (double)Dist(destino.X, destino.Y, cuarto.BaseX, cuarto.BaseY);
                double seg = metros / 0.15 + 4 + rnd.NextDouble() * 4 + (esDificil ? 6 + rnd.NextDouble() * 10 : 0);
                if (estado != EstadosEntrega.Entregada) seg *= 0.4 + rnd.NextDouble() * 0.5;

                var e = new Entrega
                {
                    UsuarioId = usuarioId, RobotId = 1, PuntoId = destino.Id,
                    DestinoX = destino.X, DestinoY = destino.Y, Estado = estado,
                    FechaInicio = inicio, FechaFin = inicio.AddSeconds(seg), EsDemo = true,
                };
                if (esDificil && rnd.NextDouble() < 0.5)
                    e.Objetos.Add(new ObjetoDetectado
                    {
                        X = Math.Round(destino.X * 0.7m, 2), Y = Math.Round(destino.Y * 0.7m, 2),
                        Ancho = 0.3m, Alto = 0.3m, FechaDeteccion = inicio.AddSeconds(seg * 0.6),
                    });
                entregas.Add(e);

                void Alerta(string codigo, double cuando) => alertas.Add(new Alerta
                {
                    RobotId = 1, Entrega = e, Codigo = codigo, Descripcion = AlertaService.DescripcionDe(codigo),
                    Fecha = inicio.AddSeconds(seg * cuando), Atendida = d > 2,
                });
                if (estado == EstadosEntrega.Fallida) Alerta(esDificil ? "OBSTACLE_TIMEOUT" : "LOCALIZATION_LOST", 0.9);
                else if (e.Objetos.Count > 0) Alerta("OBJECT_DETECTED", 0.6);
                if (tarde && rnd.NextDouble() < 0.25) Alerta("LOW_BATTERY", 0.5);
            }
        }

        await repo.AgregarDemoAsync(entregas, alertas);
        return new DatosDemoDto(entregas.Count, alertas.Count, entregas.Sum(e => e.Objetos.Count),
            "Son datos de demostración (EsDemo = true). Se borran con DELETE /api/analisis/datos-demo.");
    }

    public Task<int> BorrarDemoAsync(int usuarioId) => repo.BorrarDemoAsync(usuarioId);

    // ─────────────────────────── Ayudas ───────────────────────────
    private static double Segundos(Entrega e) => Math.Round((e.FechaFin!.Value - e.FechaInicio).TotalSeconds, 1);
    private static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);
    private static decimal Dist(decimal x1, decimal y1, decimal x2, decimal y2) =>
        (decimal)Math.Sqrt((double)((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2)));

    private static double Percentil(List<double> ordenados, double p)
    {
        var pos = (ordenados.Count - 1) * p;
        int i = (int)Math.Floor(pos);
        return i + 1 < ordenados.Count
            ? Math.Round(ordenados[i] + (ordenados[i + 1] - ordenados[i]) * (pos - i), 1)
            : ordenados[i];
    }

    // El modelo que respondió (puede ser otro si hubo respaldo por rechazo)
    private static string? NombreModelo(object? crudo) => crudo switch
    {
        JsonElement { ValueKind: JsonValueKind.String } j => j.GetString(),
        string s => s,
        _ => null,
    };

    private static Dictionary<string, JsonElement> Json(object o) =>
        JsonSerializer.SerializeToElement(o).EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());

    private static AnalisisIADto ADto(AnalisisIA a, MetricasDto? m) => new(a.Id, a.Fecha, a.Modelo, a.Dias, a.Global,
        JsonDocument.Parse(a.ResultadoJson).RootElement.Clone(), m, a.TokensEntrada, a.TokensSalida);
}
