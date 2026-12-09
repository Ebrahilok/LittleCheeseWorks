using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;

namespace LittleCheeseWorks.Api.Services;

public interface IAlertaService
{
    Task<List<AlertaDto>> ListarAsync(int usuarioId, bool soloPendientes, int limite);
    Task<AlertaDto> CrearAsync(AlertaCrearDto dto, int usuarioId);
    Task<AlertaDto> AtenderAsync(int id, int usuarioId);
    Task<int> AtenderTodasAsync(int usuarioId);
}

public class AlertaService(IAlertaRepository alertas, IEntregaRepository entregas) : IAlertaService
{
    // Texto que se guarda si el robot solo manda el código
    private static readonly Dictionary<string, string> Descripciones = new()
    {
        ["LOCALIZATION_LOST"] = "El robot perdió su ubicación.",
        ["LOW_BATTERY"] = "Batería baja.",
        ["OBSTACLE_TIMEOUT"] = "Obstáculo en el camino por más de 30 segundos.",
        ["CONNECTION_LOST"] = "Se perdió la conexión con el robot.",
        ["OBJECT_DETECTED"] = "Objeto detectado en el camino.",
    };

    public static string DescripcionDe(string codigo) =>
        Descripciones.GetValueOrDefault(codigo, $"Falla reportada por el robot: {codigo}.");

    public async Task<List<AlertaDto>> ListarAsync(int usuarioId, bool soloPendientes, int limite) =>
        (await alertas.ListarAsync(usuarioId, soloPendientes, Math.Clamp(limite, 1, 200))).Select(ADto).ToList();

    public async Task<AlertaDto> CrearAsync(AlertaCrearDto dto, int usuarioId)
    {
        var entrega = await entregas.ObtenerAsync(dto.EntregaId, usuarioId)
                      ?? throw ReglaNegocioException.NoEncontrado("La entrega");
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        var descripcion = string.IsNullOrWhiteSpace(dto.Descripcion)
            ? DescripcionDe(codigo)
            : dto.Descripcion.Trim();

        var alerta = new Alerta
        {
            RobotId = entrega.RobotId,
            EntregaId = entrega.Id,
            Codigo = codigo,
            Descripcion = descripcion,
            Fecha = DateTime.UtcNow,
        };
        await alertas.AgregarAsync(alerta);
        return ADto(alerta);
    }

    public async Task<AlertaDto> AtenderAsync(int id, int usuarioId)
    {
        var alerta = await alertas.ObtenerAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("La alerta");
        alerta.Atendida = true;
        await alertas.GuardarCambiosAsync();
        return ADto(alerta);
    }

    public async Task<int> AtenderTodasAsync(int usuarioId)
    {
        var pendientes = await alertas.PendientesAsync(usuarioId);
        pendientes.ForEach(a => a.Atendida = true);
        await alertas.GuardarCambiosAsync();
        return pendientes.Count;
    }

    public static AlertaDto ADto(Alerta a) => new(a.Id, a.RobotId, a.EntregaId, a.Codigo, a.Descripcion, a.Fecha, a.Atendida);
}
