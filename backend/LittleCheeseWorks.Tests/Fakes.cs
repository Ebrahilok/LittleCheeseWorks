using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;
using LittleCheeseWorks.Api.Services;

namespace LittleCheeseWorks.Tests;

// Repositorios falsos en memoria: las pruebas de los services no necesitan PostgreSQL.
// Igual que los reales, solo regresan lo que es del usuario que pregunta.

public class FakeCuartos : ICuartoRepository
{
    public List<Cuarto> Datos = [];
    public Task<List<Cuarto>> ListarPorUsuarioAsync(int usuarioId) =>
        Task.FromResult(Datos.Where(c => c.UsuarioId == usuarioId).ToList());
    public Task<Cuarto?> ObtenerAsync(int id, int usuarioId) =>
        Task.FromResult(Datos.FirstOrDefault(c => c.Id == id && c.UsuarioId == usuarioId));
    public Task AgregarAsync(Cuarto cuarto) { cuarto.Id = Datos.Count + 1; Datos.Add(cuarto); return Task.CompletedTask; }
    public Task GuardarCambiosAsync() => Task.CompletedTask;
    public Task EliminarAsync(Cuarto cuarto) { Datos.Remove(cuarto); return Task.CompletedTask; }
}

public class FakePuntos : IPuntoRepository
{
    public List<PuntoGuardado> Datos = [];
    private readonly FakeCuartos _cuartos;
    public FakePuntos(FakeCuartos cuartos) => _cuartos = cuartos;

    public Task<List<PuntoGuardado>> ListarAsync(int usuarioId, int? cuartoId) =>
        Task.FromResult(Datos.Where(p => (cuartoId == null || p.CuartoId == cuartoId)
            && _cuartos.Datos.Any(c => c.Id == p.CuartoId && c.UsuarioId == usuarioId)).ToList());
    public Task<PuntoGuardado?> ObtenerAsync(int id, int usuarioId) =>
        Task.FromResult(Datos.FirstOrDefault(p => p.Id == id
            && _cuartos.Datos.Any(c => c.Id == p.CuartoId && c.UsuarioId == usuarioId)));
    public Task<bool> ExisteNombreAsync(int cuartoId, string nombre, int? excluirId = null) =>
        Task.FromResult(Datos.Any(p => p.CuartoId == cuartoId && p.Id != excluirId
            && string.Equals(p.Nombre, nombre, StringComparison.OrdinalIgnoreCase)));
    public Task AgregarAsync(PuntoGuardado punto) { punto.Id = Datos.Count + 1; Datos.Add(punto); return Task.CompletedTask; }
    public Task GuardarCambiosAsync() => Task.CompletedTask;
    public Task EliminarAsync(PuntoGuardado punto) { Datos.Remove(punto); return Task.CompletedTask; }
}

public class FakeEntregas : IEntregaRepository
{
    public List<Entrega> Datos = [];
    public List<ObjetoDetectado> Objetos = [];
    public bool RobotExiste = true;

    public Task<List<Entrega>> ListarAsync(int usuarioId, string? estado, DateTime? desde, int limite) =>
        Task.FromResult(Datos.Where(e => e.UsuarioId == usuarioId && (estado == null || e.Estado == estado)
            && (desde == null || e.FechaInicio >= desde)).OrderByDescending(e => e.FechaInicio).Take(limite).ToList());
    public Task<Entrega?> ObtenerAsync(int id, int usuarioId) =>
        Task.FromResult(Datos.FirstOrDefault(e => e.Id == id && e.UsuarioId == usuarioId));
    public Task<Entrega?> ObtenerDetalleAsync(int id, int usuarioId) => ObtenerAsync(id, usuarioId);
    public Task<List<Entrega>> ActivasAsync(int usuarioId) =>
        Task.FromResult(Datos.Where(e => e.UsuarioId == usuarioId
            && (e.Estado == EstadosEntrega.EnRuta || e.Estado == EstadosEntrega.Pendiente)).ToList());
    public Task<List<Entrega>> TodasAsync(int usuarioId) =>
        Task.FromResult(Datos.Where(e => e.UsuarioId == usuarioId).ToList());
    public Task<bool> ExisteRobotAsync(int robotId) => Task.FromResult(RobotExiste);
    public Task AgregarAsync(Entrega entrega) { entrega.Id = Datos.Count + 1; Datos.Add(entrega); return Task.CompletedTask; }
    public Task AgregarObjetoAsync(ObjetoDetectado objeto)
    {
        objeto.Id = Objetos.Count + 1;
        Objetos.Add(objeto);
        Datos.First(e => e.Id == objeto.EntregaId).Objetos.Add(objeto);
        return Task.CompletedTask;
    }
    public Task GuardarCambiosAsync() => Task.CompletedTask;
}

public class FakeAlertas : IAlertaRepository
{
    public List<Alerta> Datos = [];
    private readonly FakeEntregas _entregas;
    public FakeAlertas(FakeEntregas entregas) => _entregas = entregas;

    private bool EsDe(Alerta a, int usuarioId) =>
        _entregas.Datos.Any(e => e.Id == a.EntregaId && e.UsuarioId == usuarioId);

    public Task<List<Alerta>> ListarAsync(int usuarioId, bool soloPendientes, int limite) =>
        Task.FromResult(Datos.Where(a => EsDe(a, usuarioId) && (!soloPendientes || !a.Atendida)).Take(limite).ToList());
    public Task<Alerta?> ObtenerAsync(int id, int usuarioId) =>
        Task.FromResult(Datos.FirstOrDefault(a => a.Id == id && EsDe(a, usuarioId)));
    public Task<List<Alerta>> PendientesAsync(int usuarioId) =>
        Task.FromResult(Datos.Where(a => EsDe(a, usuarioId) && !a.Atendida).ToList());
    public Task<Dictionary<int, int>> ContarPorEntregaAsync(IEnumerable<int> entregaIds) =>
        Task.FromResult(Datos.Where(a => a.EntregaId is int id && entregaIds.Contains(id))
            .GroupBy(a => a.EntregaId!.Value).ToDictionary(g => g.Key, g => g.Count()));
    public Task<List<Alerta>> ListarPorEntregaAsync(int entregaId) =>
        Task.FromResult(Datos.Where(a => a.EntregaId == entregaId).ToList());
    public Task AgregarAsync(Alerta alerta) { alerta.Id = Datos.Count + 1; Datos.Add(alerta); return Task.CompletedTask; }
    public Task GuardarCambiosAsync() => Task.CompletedTask;
}

public class FakeUsuarios : IUsuarioRepository
{
    public List<Usuario> Datos = [];
    public Task<Usuario?> ObtenerPorEmailAsync(string email) => Task.FromResult(Datos.FirstOrDefault(u => u.Email == email));
    public Task<Usuario?> ObtenerPorIdAsync(int id) => Task.FromResult(Datos.FirstOrDefault(u => u.Id == id));
    public Task<bool> ExisteEmailAsync(string email) => Task.FromResult(Datos.Any(u => u.Email == email));
    public Task AgregarAsync(Usuario usuario) { usuario.Id = Datos.Count + 1; Datos.Add(usuario); return Task.CompletedTask; }
}

public class FakeTokens : ITokenService
{
    public (string token, DateTime expira) GenerarToken(Usuario usuario) =>
        ($"token-{usuario.Id}", DateTime.UtcNow.AddMinutes(60));
}
